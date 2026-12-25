using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Godot;

namespace GameTemplate.Common;

/// <summary>槽位切换广播。</summary>
public static class SaveEvents
{
    public static event Action<int>? SlotChanged;

    public static void PublishSlotChanged(int slot) => SlotChanged?.Invoke(slot);

    public static void ResetForTests() => SlotChanged = null;
}

/// <summary>版本迁移信封：{"v":3,"d":"<json>"}。无信封的老格式直接按数据本身解析。</summary>
public sealed class SaveEnvelope
{
    [JsonPropertyName("v")]
    public int Version { get; set; }

    [JsonPropertyName("d")]
    public string Data { get; set; } = "";
}

/// <summary>
/// 加密存档系统（完整设计）：
/// - 多槽位：0 = 默认（save/ 根，老单档行为），1..99 = save/slot_N/；当前槽持久化在 save/_active_slot.txt
/// - 原子写 + .bak 备份：写坏自动恢复（AtomicFile）
/// - 版本迁移：SaveVersioned/LoadVersioned 逐级 migrate
/// - 可选加密：SetEncryptionKey(passphrase) → PBKDF2 派生 AES-256-CBC 密钥；
///   密文格式 = magic "GTS1"(4B) + IV(16B) + 密文；开启后只影响新写入，老明文仍可读、下次写入自动转密文。
///   密钥派生源在客户端里，定位是"只防随手改档"。
/// </summary>
public static class SaveSystem
{
    public const int MaxSlot = 99;
    public const string Magic = "GTS1";
    public const int Pbkdf2Iterations = 10000;
    public const string KeySalt = "GodotGameTemplate.Save";
    private const string ActiveSlotFile = "_active_slot";

    private static readonly object Lock = new();
    private static byte[]? _aesKey;
    private static int _activeSlot;

    // ---- 加密 ----

    /// <summary>设置加密口令（PBKDF2 派生 32 字节 AES-256 密钥）。传空串取消加密。</summary>
    public static void SetEncryptionKey(string passphrase)
    {
        if (string.IsNullOrEmpty(passphrase))
        {
            _aesKey = null;
            return;
        }
        _aesKey = Rfc2898DeriveBytes.Pbkdf2(
            passphrase, Encoding.UTF8.GetBytes(KeySalt), Pbkdf2Iterations, HashAlgorithmName.SHA256, 32);
    }

    /// <summary>当前是否启用加密（诊断台自检用）。</summary>
    public static bool EncryptionEnabled => _aesKey != null;

    // ---- 槽位 ----

    public static int ActiveSlot => _activeSlot;

    /// <summary>启动时从磁盘恢复上次选中的存档槽位。</summary>
    public static void LoadActiveSlot()
    {
        try
        {
            var path = Path.Combine(Paths.SaveDir, ActiveSlotFile);
            if (!File.Exists(path))
            {
                return;
            }
            var text = AtomicFile.ReadAllText(path).Trim();
            if (int.TryParse(text, out var slot) && slot >= 0 && slot <= MaxSlot)
            {
                _activeSlot = slot;
            }
        }
        catch (Exception e)
        {
            GD.PushWarning($"[SaveSystem] load active slot failed: {e.Message}");
        }
    }

    public static void SwitchSlot(int slot)
    {
        if (slot < 0 || slot > MaxSlot)
        {
            throw new ArgumentOutOfRangeException(nameof(slot), $"slot must be 0..{MaxSlot}");
        }
        if (slot == _activeSlot)
        {
            return;
        }
        _activeSlot = slot;
        try
        {
            AtomicFile.WriteAllText(Path.Combine(Paths.SaveDir, ActiveSlotFile), slot.ToString());
        }
        catch (Exception e)
        {
            GD.PushWarning($"[SaveSystem] persist active slot failed: {e.Message}");
        }
        SaveEvents.PublishSlotChanged(slot);
    }

    public static List<int> ListSlots()
    {
        var result = new List<int>();
        if (Directory.Exists(Paths.SaveDir))
        {
            foreach (var dir in Directory.GetDirectories(Paths.SaveDir, "slot_*"))
            {
                var name = Path.GetFileName(dir);
                if (int.TryParse(name.AsSpan("slot_".Length), out var slot))
                {
                    result.Add(slot);
                }
            }
        }
        result.Sort();
        return result;
    }

    public static bool SlotHasAny(int slot)
    {
        var dir = slot <= 0 ? Paths.SaveDir : Path.Combine(Paths.SaveDir, $"slot_{slot}");
        return Directory.Exists(dir) && Directory.EnumerateFiles(dir, "*.json").Any();
    }

    public static void DeleteSlot(int slot)
    {
        if (slot <= 0)
        {
            GD.PushWarning("[SaveSystem] refusing to delete default slot root");
            return;
        }
        var dir = Path.Combine(Paths.SaveDir, $"slot_{slot}");
        if (Directory.Exists(dir))
        {
            Directory.Delete(dir, recursive: true);
        }
        if (slot == _activeSlot)
        {
            SwitchSlot(0);
        }
    }

    // ---- 读写（当前槽） ----

    public static bool Has(string key) => Has(key, _activeSlot);

    public static T? Load<T>(string key) => Load<T>(key, _activeSlot);

    public static void Save<T>(string key, T data) => Save(key, data, _activeSlot);

    public static void Delete(string key) => Delete(key, _activeSlot);

    // ---- 读写（指定槽） ----

    public static bool Has(string key, int slot) => File.Exists(PathOf(slot, key));

    public static T? Load<T>(string key, int slot)
    {
        var path = PathOf(slot, key);
        try
        {
            var json = ReadJson(path);
            return Deserialize<T>(json);
        }
        catch (FileNotFoundException)
        {
            return default;
        }
        catch (Exception)
        {
            // 内容损坏：尝试 .bak 兜底，再失败才返回默认值
            if (AtomicFile.TryRecoverFromBackup(path, out var _))
            {
                try
                {
                    return Deserialize<T>(ReadJson(path));
                }
                catch (Exception)
                {
                    return default;
                }
            }
            return default;
        }
    }

    public static void Save<T>(string key, T data, int slot)
    {
        var json = Serialize(data);
        var path = PathOf(slot, key);
        var encrypted = EncryptToBytes(json);
        if (encrypted != null)
        {
            // 密文是二进制，必须走字节路径；经 string 中转会破坏字节流
            AtomicFile.WriteAllBytes(path, encrypted);
        }
        else
        {
            AtomicFile.WriteAllText(path, json);
        }
    }

    public static void Delete(string key, int slot)
    {
        AtomicFile.Delete(PathOf(slot, key));
    }

    // ---- 版本迁移 ----

    public static void SaveVersioned<T>(string key, T data, int version)
    {
        var envelope = new SaveEnvelope
        {
            Version = version,
            Data = Serialize(data),
        };
        Save(key, envelope, _activeSlot);
    }

    /// <summary>
    /// 读取版本信封并逐级迁移到 currentVersion。
    /// migrate(fromVersion, dataJson) 返回升级后的 dataJson；无信封的老格式直接解析；
    /// 迁移失败/无法到达目标版本返回 default。
    /// </summary>
    public static T? LoadVersioned<T>(string key, int currentVersion, Func<int, string, string?>? migrate)
    {
        var path = PathOf(_activeSlot, key);
        string raw;
        try
        {
            raw = ReadJson(path);
        }
        catch (FileNotFoundException)
        {
            return default;
        }
        catch (Exception)
        {
            return default;
        }

        string data;
        int version;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("v", out var vProp) &&
                doc.RootElement.TryGetProperty("d", out var dProp) &&
                vProp.TryGetInt32(out var v) &&
                dProp.ValueKind == JsonValueKind.String)
            {
                version = v;
                data = dProp.GetString() ?? "";
            }
            else
            {
                // 老格式（无信封）：直接按当前版本解析
                version = currentVersion;
                data = raw;
            }
        }
        catch (Exception)
        {
            return default;
        }

        while (version < currentVersion)
        {
            if (migrate == null)
            {
                return default;
            }
            var upgraded = migrate(version, data);
            if (upgraded == null)
            {
                return default;
            }
            data = upgraded;
            version++;
        }
        if (version > currentVersion)
        {
            GD.PushWarning($"[SaveSystem] save version {version} is newer than app {currentVersion}: {key}");
            return default;
        }

        try
        {
            return Deserialize<T>(data);
        }
        catch (Exception)
        {
            return default;
        }
    }

    // ---- 内部 ----

    private static string PathOf(int slot, string key) => Paths.SlotFile(slot, key);

    private static string Serialize<T>(T data)
    {
        var typeInfo = (JsonTypeInfo<T>)TemplateJsonContext.Default.Options.GetTypeInfo(typeof(T));
        return JsonSerializer.Serialize(data, typeInfo);
    }

    private static T? Deserialize<T>(string json)
    {
        var typeInfo = (JsonTypeInfo<T>)TemplateJsonContext.Default.Options.GetTypeInfo(typeof(T));
        return JsonSerializer.Deserialize(json, typeInfo);
    }

    /// <summary>读文件并解密（若为密文格式）；返回 JSON 字符串。</summary>
    private static string ReadJson(string path)
    {
        var bytes = AtomicFile.ReadAllBytes(path);
        if (bytes.Length >= Magic.Length && Encoding.ASCII.GetString(bytes, 0, Magic.Length) == Magic)
        {
            return Decrypt(bytes);
        }
        return Encoding.UTF8.GetString(bytes);
    }

    /// <summary>加密为 GTS1 密文字节流；未启用加密返回 null（调用方走明文 JSON 路径）。</summary>
    private static byte[]? EncryptToBytes(string json)
    {
        var key = _aesKey;
        if (key == null)
        {
            return null;
        }
        using var aes = Aes.Create();
        aes.Key = key;
        aes.GenerateIV();
        using var encryptor = aes.CreateEncryptor();
        var plain = Encoding.UTF8.GetBytes(json);
        var cipher = encryptor.TransformFinalBlock(plain, 0, plain.Length);

        var result = new byte[Magic.Length + aes.IV.Length + cipher.Length];
        Encoding.ASCII.GetBytes(Magic).CopyTo(result, 0);
        aes.IV.CopyTo(result, Magic.Length);
        cipher.CopyTo(result, Magic.Length + aes.IV.Length);
        return result;
    }

    private static string Decrypt(byte[] bytes)
    {
        var key = _aesKey ?? throw new InvalidOperationException("encrypted save but no key set");
        const int ivLen = 16;
        if (bytes.Length < Magic.Length + ivLen)
        {
            throw new InvalidDataException($"encrypted save too short: {bytes.Length} bytes");
        }
        var iv = bytes.AsSpan(Magic.Length, ivLen).ToArray();
        var cipher = bytes.AsSpan(Magic.Length + ivLen).ToArray();

        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        using var decryptor = aes.CreateDecryptor();
        var plain = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
        return Encoding.UTF8.GetString(plain);
    }

    /// <summary>恢复到冷启动状态（测试钩子）。不清理磁盘。</summary>
    public static void ResetForTests()
    {
        _aesKey = null;
        _activeSlot = 0;
    }
}
