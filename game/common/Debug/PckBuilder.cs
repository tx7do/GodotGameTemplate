using System.Security.Cryptography;
using Godot;
using FileAccess = Godot.FileAccess;

namespace GameTemplate.Common;

/// <summary>
/// 多游戏 PCK 批量构建器（开发工具，游戏模式下运行，绕开 headless 编辑器的上游 bug）：
///   godot-mono --headless --path <项目> -- --build-pcks
/// 按本地清单逐游戏把 res://game/games/<id>/ 打进 ServerOutput/pcks/<id>.pck，
/// 打印每个 PCK 的 md5/size（可直接回填 deploy 清单），完成退出码 0。
/// </summary>
public static class PckBuilder
{
    public const string ArgName = "--build-pcks";

    public static bool Requested =>
        OS.GetCmdlineUserArgs().Contains(ArgName, StringComparer.Ordinal);

    /// <summary>Bootstrap 启动时若检测到 --build-pcks 则调用；完成后 Quit(0/1)。</summary>
    public static async void BuildAndQuit()
    {
        var ok = await BuildAllAsync();
        ((SceneTree)Engine.GetMainLoop()).Quit(ok ? 0 : 1);
    }

    public const string EncryptionKeyFile = "res://game/configs/pck_encryption_key.txt";

    public static async Task<bool> BuildAllAsync()
    {
        var registry = LoadLocalRegistry();
        if (registry == null || registry.Games.Count == 0)
        {
            GD.PushError("[PckBuilder] 清单为空或不可解析：res://game/configs/games.json");
            return false;
        }

        // PCK 加密（可选）：密钥文件 game/configs/pck_encryption_key.txt（gitignore），
        // 与导出主包时固化的 encryption/encryption_key 必须一致——客户端才能解密热更 PCK
        var encryptionKey = ReadEncryptionKey();
        if (encryptionKey.Length > 0)
        {
            GD.Print($"[PckBuilder] PCK 加密：开启（密钥 {encryptionKey.Length} hex chars）");
        }

        var outDir = ProjectSettings.GlobalizePath("res://ServerOutput/pcks");
        Directory.CreateDirectory(outDir);

        foreach (var game in registry.Games)
        {
            var dir = $"res://game/games/{game.Id}";
            if (!DirAccess.DirExistsAbsolute(dir))
            {
                GD.PushError($"[PckBuilder] 游戏目录不存在，跳过：{dir}");
                continue;
            }

            var pckPath = Path.Combine(outDir, game.Id + ".pck");
            using var packer = new PckPacker();
            var startErr = packer.PckStart(pckPath, 32, encryptionKey.Length > 0 ? encryptionKey : "0000000000000000000000000000000000000000000000000000000000000000");
            if (startErr != Error.Ok)
            {
                GD.PushError($"[PckBuilder] PckStart 失败：{game.Id} ({startErr})");
                return false;
            }
            var count = 0;
            var encrypted = 0;
            foreach (var file in ListFilesRecursive(dir))
            {
                var addErr = packer.AddFile(file, file, encryptionKey.Length > 0);
                if (addErr != Error.Ok)
                {
                    GD.PushError($"[PckBuilder] AddFile 失败：{file} ({addErr})");
                    return false;
                }
                count++;
                encrypted += encryptionKey.Length > 0 ? 1 : 0;
            }
            var flushErr = packer.Flush();
            if (flushErr != Error.Ok)
            {
                GD.PushError($"[PckBuilder] Flush 失败：{game.Id} ({flushErr})");
                return false;
            }

            string md5;
            using (var fs = File.OpenRead(pckPath))
            {
                md5 = Convert.ToHexString(MD5.HashData(fs)).ToLowerInvariant();
            }
            var size = new FileInfo(pckPath).Length;
            GD.Print($"PCK_BUILT {game.Id} md5={md5} size={size} files={count} encrypted={encrypted}");
        }

        GD.Print("[PckBuilder] 全部完成 → tools/deploy.py --apply 生成服务器清单");
        await Task.CompletedTask;
        return true;
    }

    private static GameRegistry? LoadLocalRegistry()
    {
        using var file = FileAccess.Open("res://game/configs/games.json", FileAccess.ModeFlags.Read);
        return file == null ? null : GameRegistry.Parse(file.GetAsText());
    }

    /// <summary>读 PCK 加密密钥（64 位小写 hex；文件缺失/格式不符 = 不加密）。</summary>
    private static string ReadEncryptionKey()
    {
        using var file = FileAccess.Open(EncryptionKeyFile, FileAccess.ModeFlags.Read);
        var key = file?.GetAsText().Trim() ?? "";
        return key.Length == 64 && key.All(Uri.IsHexDigit) ? key.ToLowerInvariant() : "";
    }

    /// <summary>递归枚举目录下全部文件（res:// 路径）。</summary>
    private static IEnumerable<string> ListFilesRecursive(string resDir)
    {
        using var dir = DirAccess.Open(resDir);
        if (dir == null)
        {
            yield break;
        }
        dir.ListDirBegin();
        var name = dir.GetNext();
        while (name.Length > 0)
        {
            var child = $"{resDir}/{name}";
            if (dir.CurrentIsDir())
            {
                foreach (var f in ListFilesRecursive(child))
                {
                    yield return f;
                }
            }
            else if (!name.EndsWith(".uid") && !name.EndsWith(".import"))
            {
                yield return child;
            }
            name = dir.GetNext();
        }
        dir.ListDirEnd();
    }
}
