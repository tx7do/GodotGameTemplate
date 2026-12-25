namespace GameTemplate.Common;

/// <summary>缓存目录管理：负责清理 Paths.CacheDir（含下载暂存与本地补丁 PCK）；存档目录 Paths.SaveDir 不在清理范围内。</summary>
public static class CacheManager
{
    public static string GameDataDir => Paths.CacheDir;

    public static long CacheBytes()
    {
        var dir = new DirectoryInfo(GameDataDir);
        if (!dir.Exists)
        {
            return 0;
        }
        return DirBytes(dir);
    }

    /// <summary>清空缓存目录；失败（文件被占用等）返回 false，由调用方提示。</summary>
    public static bool TryClearAll()
    {
        try
        {
            var dir = new DirectoryInfo(GameDataDir);
            if (dir.Exists)
            {
                dir.Delete(recursive: true);
            }
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static long DirBytes(DirectoryInfo dir)
    {
        long total = 0;
        try
        {
            foreach (var f in dir.EnumerateFiles("*", SearchOption.AllDirectories))
            {
                try
                {
                    total += f.Length;
                }
                catch (Exception)
                {
                    // 文件可能被并发删除或占用
                }
            }
        }
        catch (Exception)
        {
            // 目录读取失败按 0 兜底
        }
        return total;
    }
}
