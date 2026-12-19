using System.Text.Json;
using Godot;

namespace GameTemplate.Common;

public sealed class PlayerSettingsData
{
    public bool Music { get; set; } = true;
    public bool Sfx { get; set; } = true;
    public bool Vibration { get; set; } = true;
    public int TargetFrameRate { get; set; } = 60;
    public string Language { get; set; } = Localization.DefaultLanguage;
}

/// <summary>
/// 全局玩家设置的单一数据源：启动期设置面板与游戏内读写同一份，避免"两份数据靠事件同步"的坑。
/// 存储 user://save/player_settings.json（AtomicFile 原子写，不随存档槽切换）。
/// </summary>
public static class PlayerSettings
{
    public static readonly int[] FrameRateChoices = [30, 60, 120];

    public readonly record struct SettingsChanged(string? Field);

    public static event Action<SettingsChanged>? Changed;

    private static PlayerSettingsData _data = new();
    private static bool _loaded;

    public static bool Music
    {
        get => _data.Music;
        set
        {
            if (_data.Music == value)
            {
                return;
            }
            _data.Music = value;
            SaveAndPublish(nameof(Music));
        }
    }

    public static bool Sfx
    {
        get => _data.Sfx;
        set
        {
            if (_data.Sfx == value)
            {
                return;
            }
            _data.Sfx = value;
            SaveAndPublish(nameof(Sfx));
        }
    }

    public static bool Vibration
    {
        get => _data.Vibration;
        set
        {
            if (_data.Vibration == value)
            {
                return;
            }
            _data.Vibration = value;
            SaveAndPublish(nameof(Vibration));
        }
    }

    public static int TargetFrameRate
    {
        get => _data.TargetFrameRate;
        set
        {
            var v = NormalizeFrameRate(value);
            if (_data.TargetFrameRate == v)
            {
                return;
            }
            _data.TargetFrameRate = v;
            ApplyFrameRate();
            SaveAndPublish(nameof(TargetFrameRate));
        }
    }

    public static string Language
    {
        get => _data.Language;
        set
        {
            if (_data.Language == value)
            {
                return;
            }
            _data.Language = value;
            SaveAndPublish(nameof(Language));
        }
    }

    /// <summary>一次性应用全部字段：只保存一次、只广播一次。</summary>
    public static void Apply(bool music, bool sfx, bool vibration, int frameRate, string? language = null)
    {
        _data.Music = music;
        _data.Sfx = sfx;
        _data.Vibration = vibration;
        _data.TargetFrameRate = NormalizeFrameRate(frameRate);
        if (language != null)
        {
            _data.Language = language;
        }
        ApplyFrameRate();
        SaveAndPublish(null);
    }

    public static void Load()
    {
        if (_loaded)
        {
            return;
        }
        var file = Paths.PlayerSettingsFile;
        try
        {
            var json = AtomicFile.ReadAllText(file);
            var data = JsonSerializer.Deserialize(json, TemplateJsonContext.Default.PlayerSettingsData);
            if (data != null)
            {
                _data = data;
            }
        }
        catch (Exception)
        {
            // 文件缺失或损坏：先用 .bak 兜底，再不行保持当前值（默认值）
            if (AtomicFile.TryRecoverFromBackup(file, out var json2))
            {
                try
                {
                    var data2 = JsonSerializer.Deserialize(json2, TemplateJsonContext.Default.PlayerSettingsData);
                    if (data2 != null)
                    {
                        _data = data2;
                    }
                }
                catch (Exception)
                {
                    // 备份也损坏：保持默认值
                }
            }
        }
        _loaded = true;
        ApplyFrameRate();
    }

    public static void Reload()
    {
        _loaded = false;
        Load();
        SaveAndPublish(null);
    }

    public static void ResetToDefaults()
    {
        _data = new PlayerSettingsData();
        ApplyFrameRate();
        SaveAndPublish(null);
    }

    public static int NormalizeFrameRate(int value) => value <= 30 ? 30 : value <= 60 ? 60 : 120;

    private static void ApplyFrameRate() => Engine.MaxFps = _data.TargetFrameRate;

    private static void SaveAndPublish(string? field)
    {
        Save();
        Changed?.Invoke(new SettingsChanged(field));
    }

    private static void Save()
    {
        try
        {
            AtomicFile.WriteAllText(
                Paths.PlayerSettingsFile,
                JsonSerializer.Serialize(_data, TemplateJsonContext.Default.PlayerSettingsData));
        }
        catch (Exception e)
        {
            GD.PushWarning($"[PlayerSettings] save failed: {e.Message}");
        }
    }

    public static void ResetForTests()
    {
        _data = new PlayerSettingsData();
        _loaded = false;
        Changed = null;
    }
}
