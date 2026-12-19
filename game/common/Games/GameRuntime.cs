namespace GameTemplate.Common;

/// <summary>
/// 契约桥：宿主（Bootstrap）注册回调，游戏侧反向调用。
/// 游戏退出/回大厅不直接依赖 Bootstrap，只调 RequestReturnToHall()；
/// 当前游戏信息（id/版本）由宿主写入，诊断与日志取用。
/// </summary>
public static class GameRuntime
{
    /// <summary>App 版本在 project.godot 里的设置键。</summary>
    public const string AppVersionKey = "application/config/version";

    public static Action? ReturnToHallHandler { get; set; }

    public static string? CurrentGameId { get; set; }
    public static string? CurrentGameVersion { get; set; }

    public static void RequestReturnToHall() => ReturnToHallHandler?.Invoke();

    public static void ResetForTests()
    {
        ReturnToHallHandler = null;
        CurrentGameId = null;
        CurrentGameVersion = null;
    }
}
