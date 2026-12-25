using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 空实现（默认）：所有能力 no-op + 日志，行为可预期、游戏可完整跑通。
/// 接真实 SDK 前的基线，也是诊断台确认"当前跑在哪个平台实现"的参照。
/// （非 sealed：Android/Steam 空实现继承它，仅覆写平台名，接真实 SDK 时再逐方法替换。）
/// </summary>
public class PlatformStub : IPlatform
{
    public static readonly PlatformStub Instance = new();

    public virtual string Name => "Stub";

    public Task<bool> InitAsync()
    {
        GD.Print("[Platform/Stub] init (no-op)");
        return Task.FromResult(true);
    }

    public Task<string?> LoginAsync()
    {
        // 空实现给一个本地匿名账号，游戏逻辑可以正常走"已登录"分支
        GD.Print("[Platform/Stub] login → anonymous");
        return Task.FromResult<string?>("anonymous");
    }

    public Task<bool> PayAsync(string orderId, string productId, int amountCents)
    {
        GD.Print($"[Platform/Stub] pay no-op: {orderId} {productId} {amountCents}");
        return Task.FromResult(false);
    }

    public void ReportEvent(string eventId, IReadOnlyDictionary<string, string>? props = null)
    {
        GD.Print($"[Platform/Stub] event: {eventId}{(props != null ? $" {string.Join(",", props.Select(p => $"{p.Key}={p.Value}"))}" : "")}");
        UbaAnalytics.Track(eventId, props);
    }
}

/// <summary>
/// Android 空实现：占位对接点。接真实 SDK 时（Java/Kotlin 插件或 GodotAndroidSingleton），
/// 把方法体替换成 Android 平台调用，接口不变。
/// </summary>
public sealed class PlatformAndroid : PlatformStub
{
    public static readonly new PlatformAndroid Instance = new();

    public override string Name => "Android";
}

/// <summary>
/// Steam 空实现：占位对接点。接 Steamworks.NET 等时替换方法体，接口不变。
/// </summary>
public sealed class PlatformSteam : PlatformStub
{
    public static readonly new PlatformSteam Instance = new();

    public override string Name => "Steam";
}
