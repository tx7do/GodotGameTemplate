using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 节点对象池：按 PackedScene 复用实例。Get/Release 只做显隐与列表管理，
/// 节点需由使用方自行 AddChild（池不搬运父子关系，避免信号回调里的 reparent 竞态）。
/// 游戏退出时由使用方注册 GameScope.OnDispose(pool.Clear) 统一回收。
/// </summary>
public sealed class NodePool
{
    private readonly PackedScene _scene;
    private readonly List<Node> _idle = new();
    private readonly List<Node> _inUse = new();

    public NodePool(PackedScene scene)
    {
        _scene = scene ?? throw new ArgumentNullException(nameof(scene));
    }

    public static NodePool FromPath(string resPath)
    {
        var scene = ResourceLoader.Load<PackedScene>(resPath)
            ?? throw new FileNotFoundException($"pool scene not found: {resPath}");
        return new NodePool(scene);
    }

    public Node Get()
    {
        Node node;
        if (_idle.Count > 0)
        {
            node = _idle[^1];
            _idle.RemoveAt(_idle.Count - 1);
        }
        else
        {
            node = _scene.Instantiate();
        }
        SetVisible(node, true);
        _inUse.Add(node);
        return node;
    }

    public void Release(Node node)
    {
        if (!_inUse.Remove(node))
        {
            return;
        }
        SetVisible(node, false);
        _idle.Add(node);
    }

    public void Clear()
    {
        foreach (var node in _idle.Concat(_inUse))
        {
            if (GodotObject.IsInstanceValid(node))
            {
                node.QueueFree();
            }
        }
        _idle.Clear();
        _inUse.Clear();
    }

    public int IdleCount => _idle.Count;
    public int InUseCount => _inUse.Count;

    private static void SetVisible(Node node, bool visible)
    {
        if (node is CanvasItem canvasItem)
        {
            canvasItem.Visible = visible;
        }
        node.ProcessMode = visible ? Node.ProcessModeEnum.Inherit : Node.ProcessModeEnum.Disabled;
    }
}
