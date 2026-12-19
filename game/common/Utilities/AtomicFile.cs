using System.Text;

namespace GameTemplate.Common;

/// <summary>
/// 原子写文件：先写 .tmp 再替换目标；被替换的旧文件留作 .bak。
/// 读取时若目标缺失会自动从 .bak 恢复；内容损坏（反序列化失败）由调用方捕获后走 .bak 兜底。
/// </summary>
public static class AtomicFile
{
    public const string TempSuffix = ".tmp";
    public const string BackupSuffix = ".bak";

    public static void WriteAllText(string path, string content)
    {
        WriteAllBytes(path, Encoding.UTF8.GetBytes(content));
    }

    public static void WriteAllBytes(string path, byte[] content)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var tmp = path + TempSuffix;
        File.WriteAllBytes(tmp, content);
        if (File.Exists(path))
        {
            File.Copy(path, path + BackupSuffix, overwrite: true);
        }
        File.Move(tmp, path, overwrite: true);
    }

    /// <summary>读取；目标缺失时自动从 .bak 恢复并回写。两处都缺失则抛异常。</summary>
    public static string ReadAllText(string path)
    {
        if (!File.Exists(path))
        {
            var bak = path + BackupSuffix;
            if (File.Exists(bak))
            {
                File.Copy(bak, path);
                return File.ReadAllText(path);
            }
            throw new FileNotFoundException($"file not found: {path}");
        }
        return File.ReadAllText(path);
    }

    /// <summary>目标存在但内容损坏时调用：用 .bak 覆盖目标并返回其内容；无备份返回 false。</summary>
    public static bool TryRecoverFromBackup(string path, out string content)
    {
        content = string.Empty;
        var bak = path + BackupSuffix;
        if (!File.Exists(bak))
        {
            return false;
        }

        content = File.ReadAllText(bak);
        File.Copy(bak, path, overwrite: true);
        return true;
    }

    /// <summary>按字节读取；目标缺失时自动从 .bak 恢复并回写。两处都缺失则抛异常。</summary>
    public static byte[] ReadAllBytes(string path)
    {
        if (!File.Exists(path))
        {
            var bak = path + BackupSuffix;
            if (File.Exists(bak))
            {
                File.Copy(bak, path);
                return File.ReadAllBytes(path);
            }
            throw new FileNotFoundException($"file not found: {path}");
        }
        return File.ReadAllBytes(path);
    }

    public static bool Exists(string path) => File.Exists(path);

    /// <summary>删除目标及其 .tmp/.bak 残留，任一缺失都视为成功。</summary>
    public static void Delete(string path)
    {
        foreach (var p in new[] { path, path + TempSuffix, path + BackupSuffix })
        {
            if (File.Exists(p))
            {
                File.Delete(p);
            }
        }
    }
}
