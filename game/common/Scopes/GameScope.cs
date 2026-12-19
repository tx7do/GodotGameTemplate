using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 退出清场作用域：游戏会话期间登记的节点与回调，退出游戏（返回大厅）时统一释放。
/// 顺序：先逆序执行回调（解绑/停音/归还资源），再统一 QueueFree 节点。
/// </summary>
public static class GameScope
{
    private static readonly List<Node> Tracked = new();
    private static readonly List<Action> Disposers = new();

    /// <summary>登记节点：退出游戏时 QueueFree。重复登记无害。</summary>
    public static void Track(Node node)
    {
        if (node == null || !GodotObject.IsInstanceValid(node))
        {
            return;
        }
        if (!Tracked.Contains(node))
        {
            Tracked.Add(node);
        }
    }

    public static void Untrack(Node node) => Tracked.Remove(node);

    /// <summary>登记清理回调：退出游戏时逆序执行。</summary>
    public static void OnDispose(Action disposer)
    {
        ArgumentNullException.ThrowIfNull(disposer);
        Disposers.Add(disposer);
    }

    public static void RemoveDisposer(Action disposer) => Disposers.Remove(disposer);

    public static void DisposeAll()
    {
        for (var i = Disposers.Count - 1; i >= 0; i--)
        {
            try
            {
                Disposers[i]();
            }
            catch (Exception e)
            {
                GD.PushWarning($"[GameScope] disposer threw: {e.Message}");
            }
        }
        Disposers.Clear();

        for (var i = Tracked.Count - 1; i >= 0; i--)
        {
            var node = Tracked[i];
            if (GodotObject.IsInstanceValid(node))
            {
                node.QueueFree();
            }
        }
        Tracked.Clear();
    }

    public static int TrackedCount => Tracked.Count;
    public static int DisposerCount => Disposers.Count;

    public static void ResetForTests()
    {
        Tracked.Clear();
        Disposers.Clear();
    }
}
