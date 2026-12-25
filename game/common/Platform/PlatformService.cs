using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 平台服务门面：启动时按运行环境选择实现，游戏代码一律走 PlatformService.Current。
/// 选择规则（按 feature 标签，自上而下命中即停）：
///   android → PlatformAndroid；steam → PlatformSteam；其余 → PlatformStub。
/// </summary>
public static class PlatformService
{
    public static IPlatform Current { get; private set; } = PlatformStub.Instance;

    /// <summary>Bootstrap 启动时调用一次。</summary>
    public static void Init()
    {
        UbaAnalytics.InitFromConfig();
        Current = Select();
        GD.Print($"[PlatformService] active: {Current.Name}");
        _ = Current.InitAsync();
    }

    private static IPlatform Select()
    {
        if (OS.HasFeature("android"))
        {
            return PlatformAndroid.Instance;
        }
        if (OS.HasFeature("steam"))
        {
            return PlatformSteam.Instance;
        }
        return PlatformStub.Instance;
    }

    // ---- 便捷转发 ----

    public static Task<string?> LoginAsync() => Current.LoginAsync();

    public static Task<bool> PayAsync(string orderId, string productId, int amountCents) =>
        Current.PayAsync(orderId, productId, amountCents);

    public static void ReportEvent(string eventId, IReadOnlyDictionary<string, string>? props = null) =>
        Current.ReportEvent(eventId, props);

    public static void ResetForTests() => Current = PlatformStub.Instance;
}
