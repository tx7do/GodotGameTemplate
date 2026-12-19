using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 暂停实现：引擎树 Paused + 主总线静音（对应 Unity 版 timeScale=0 + AudioListener.pause）。
/// 状态与事件是纯静态，引擎侧通过 Bind 注入 SceneTree（Bootstrap 启动时绑定）。
/// </summary>
public static class GamePause
{
    private static SceneTree? _tree;

    public static bool IsPaused { get; private set; }

    public static event Action? Paused;
    public static event Action? Resumed;

    public static void Bind(SceneTree tree) => _tree = tree;

    public static void Pause()
    {
        if (IsPaused)
        {
            return;
        }
        IsPaused = true;
        SetEnginePaused(true);
        Paused?.Invoke();
    }

    public static void Resume()
    {
        if (!IsPaused)
        {
            return;
        }
        IsPaused = false;
        SetEnginePaused(false);
        Resumed?.Invoke();
    }

    public static void Toggle()
    {
        if (IsPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    private static void SetEnginePaused(bool paused)
    {
        if (_tree != null && GodotObject.IsInstanceValid(_tree))
        {
            _tree.Paused = paused;
        }
        var master = AudioServer.GetBusIndex("Master");
        if (master >= 0)
        {
            AudioServer.SetBusMute(master, paused);
        }
    }

    public static void ResetForTests()
    {
        _tree = null;
        IsPaused = false;
        Paused = null;
        Resumed = null;
    }
}
