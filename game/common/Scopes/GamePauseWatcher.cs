using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 切后台自动暂停：OnApplicationPause 等价物。
/// 切后台 Pause；回前台不自动恢复（由系统菜单弹出给「继续」按钮决定）。
/// </summary>
public sealed partial class GamePauseWatcher : Node
{
    public static GamePauseWatcher? Instance { get; private set; }

    public static GamePauseWatcher Ensure(Node parent)
    {
        if (Instance != null && GodotObject.IsInstanceValid(Instance))
        {
            return Instance;
        }
        var watcher = new GamePauseWatcher { Name = "GamePauseWatcher" };
        parent.AddChild(watcher);
        Instance = watcher;
        GameScope.Track(watcher);
        return watcher;
    }

    public override void _Ready()
    {
        // 暂停状态下也要继续接收暂停/恢复通知
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Notification(int what)
    {
        if (what == MainLoop.NotificationApplicationPaused)
        {
            GamePause.Pause();
        }
    }

    public override void _ExitTree()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public static void ResetForTests() => Instance = null;
}
