using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 关卡流程：Additive 换关（加载新关卡 → 卸载旧关卡）+ epoch 防竞态
/// （连续两次 LoadLevel，先发的后完成会被丢弃）。LoadingOverlay 自动进出。
/// 关卡节点登记进 GameScope，退出游戏统一清理。
/// 静态类无 Node 依赖：通过 Engine.GetMainLoop() 拿 SceneTree。
/// </summary>
public static class GameFlow
{
    private static int _epoch;
    private static Node? _currentLevel;

    /// <summary>关卡切换完成（path 为新关卡资源路径）。</summary>
    public static event Action<string>? LevelChanged;

    public static string? CurrentLevelPath { get; private set; }

    public static async Task LoadLevel(string levelPath, string? displayNameKey = null)
    {
        var tree = CurrentTree();
        if (tree == null)
        {
            GD.PushError("[GameFlow] no SceneTree available");
            return;
        }

        int epoch = ++_epoch;
        LoadingOverlay.Ensure(tree.Root).Show(displayNameKey ?? "ui.flow.loading");

        var packed = ResourceLoader.Load<PackedScene>(levelPath);
        if (packed == null)
        {
            GD.PushError($"[GameFlow] level not found: {levelPath}");
            LoadingOverlay.Instance?.Hide();
            return;
        }

        var newLevel = packed.Instantiate();
        tree.Root.AddChild(newLevel);

        // epoch 防竞态：期间又有新的切换请求，本次直接作废
        if (epoch != _epoch)
        {
            newLevel.QueueFree();
            return;
        }

        UnloadCurrentLevel();
        _currentLevel = newLevel;
        CurrentLevelPath = levelPath;
        GameScope.Track(newLevel);

        LoadingOverlay.Instance?.Hide();
        LevelChanged?.Invoke(levelPath);
        await Task.CompletedTask;
    }

    public static async Task Restart()
    {
        if (CurrentLevelPath != null)
        {
            await LoadLevel(CurrentLevelPath);
        }
    }

    public static void UnloadCurrent()
    {
        UnloadCurrentLevel();
        CurrentLevelPath = null;
    }

    private static void UnloadCurrentLevel()
    {
        if (_currentLevel != null)
        {
            GameScope.Untrack(_currentLevel);
            if (GodotObject.IsInstanceValid(_currentLevel))
            {
                _currentLevel.QueueFree();
            }
            _currentLevel = null;
        }
    }

    private static SceneTree? CurrentTree() => Engine.GetMainLoop() as SceneTree;

    public static void ResetForTests()
    {
        _epoch++;
        UnloadCurrentLevel();
        CurrentLevelPath = null;
        LevelChanged = null;
    }
}
