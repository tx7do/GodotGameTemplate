namespace GameTemplate.Common;

/// <summary>
/// 平台能力抽象：登录 / 支付 / 埋点 / 初始化。
/// 约定：游戏代码只面向 IPlatform（经 PlatformService.Current 取用），不直接依赖具体平台 SDK。
/// 对接真实 SDK 时新增实现（如 PlatformSteam / PlatformWeixin），在 PlatformService.Select 里按 feature 选择。
/// </summary>
public interface IPlatform
{
    /// <summary>平台显示名（日志与诊断用）。</summary>
    string Name { get; }

    /// <summary>平台初始化（SDK 启动、防沉迷查询等）；失败不抛异常，返回 false 由调用方决定策略。</summary>
    Task<bool> InitAsync();

    /// <summary>登录；返回平台账号 id，null = 未登录/用户取消。</summary>
    Task<string?> LoginAsync();

    /// <summary>支付占位：orderId 业务单号、productId 商品 id、amountCents 金额（分）；true = 支付成功。</summary>
    Task<bool> PayAsync(string orderId, string productId, int amountCents);

    /// <summary>埋点：eventId 事件名，props 附加属性（可为 null）。</summary>
    void ReportEvent(string eventId, IReadOnlyDictionary<string, string>? props = null);
}
