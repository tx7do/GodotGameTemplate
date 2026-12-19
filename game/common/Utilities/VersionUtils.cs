namespace GameTemplate.Common;

/// <summary>
/// 轻量版本号比较：按 '.' 分段取整数比较，缺段当 0，非数字段当 0。
/// 供清单门禁（minAppVersion）与每游戏版本对比使用。
/// </summary>
public static class VersionUtils
{
    /// <summary>a &lt; b 返回负数；相等返回 0；a &gt; b 返回正数。</summary>
    public static int Compare(string? a, string? b)
    {
        var pa = ParseSegments(a);
        var pb = ParseSegments(b);
        int n = Math.Max(pa.Length, pb.Length);
        for (int i = 0; i < n; i++)
        {
            int ca = i < pa.Length ? pa[i] : 0;
            int cb = i < pb.Length ? pb[i] : 0;
            if (ca != cb)
            {
                return ca.CompareTo(cb);
            }
        }
        return 0;
    }

    /// <summary>当前版本是否低于最低要求版本。</summary>
    public static bool IsBelow(string current, string minimum) => Compare(current, minimum) < 0;

    private static int[] ParseSegments(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return Array.Empty<int>();
        }

        var parts = version.Trim().Split('.');
        var result = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            result[i] = int.TryParse(parts[i].Trim(), out var v) ? v : 0;
        }
        return result;
    }
}
