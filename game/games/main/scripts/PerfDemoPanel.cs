using Godot;
using GameTemplate.Common;

namespace GameTemplate.Games.Main;

/// <summary>
/// 性能演示面板（示例件，可删）：对象池压力测试 + 万行虚拟列表。
/// 展示 NodePool（框架件）与 VirtualList（框架件）的完整用法。
/// </summary>
public sealed partial class PerfDemoPanel : CanvasLayer
{
    public static PerfDemoPanel? Instance { get; private set; }

    private NodePool? _cubePool;
    private readonly List<Tween> _cubeTweens = new();
    private VirtualList _virtualList = null!;
    private Label _poolLabel = null!;
    private PackedScene _cubeScene = null!;

    public static PerfDemoPanel Ensure(Node parent)
    {
        if (Instance != null && GodotObject.IsInstanceValid(Instance))
        {
            return Instance;
        }

        var panel = new PerfDemoPanel
        {
            Name = "PerfDemoPanel",
            Layer = 700,
            Visible = false,
            ProcessMode = ProcessModeEnum.Always,
        };
        parent.AddChild(panel);

        var root = UiBuilder.CreateRoot(panel, "Root");
        UiBuilder.CreateRect(root, UiBuilder.Scrim, Control.MouseFilterEnum.Stop)
            .SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 64);
        margin.AddThemeConstantOverride("margin_right", 64);
        margin.AddThemeConstantOverride("margin_top", 32);
        margin.AddThemeConstantOverride("margin_bottom", 32);
        root.AddChild(margin);

        var vbox = UiBuilder.CreateVBox(margin, 10);

        var title = UiBuilder.CreateLabel(vbox, "性能演示（对象池 / 虚拟列表）", 22, align: HorizontalAlignment.Center);

        // 对象池压力：动态 Pack 一个 12x12 方块场景 → NodePool 复用
        panel._cubeScene = new PackedScene();
        var sample = new ColorRect { Color = UiBuilder.Accent, Size = new Vector2(12, 12) };
        panel._cubeScene.Pack(sample);
        sample.Free();

        var poolRow = UiBuilder.CreateHBox(vbox, 10);
        panel._poolLabel = UiBuilder.CreateLabel(poolRow, "池：未使用", 14, UiBuilder.TextMuted);
        panel._poolLabel.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        UiBuilder.CreateButton(poolRow, "生成 200 个池化节点（3 秒后回收）", 14, panel.SpawnCubes);
        UiBuilder.CreateButton(poolRow, "立即回收", 14, panel.ReleaseCubes);

        // 虚拟列表：10000 行
        UiBuilder.CreateLabel(vbox, "虚拟列表 10000 行（只实例化可见行）：", 14, UiBuilder.TextMuted);
        panel._virtualList = new VirtualList { CustomMinimumSize = new Vector2(0, 340) };
        vbox.AddChild(panel._virtualList);

        UiBuilder.CreateButton(vbox, "关闭", 16, panel.Hide).SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;

        Instance = panel;
        _ = title;
        return panel;
    }

    public static void Toggle(Node parent)
    {
        var panel = Ensure(parent);
        if (panel.Visible)
        {
            panel.Hide();
        }
        else
        {
            panel.Visible = true;
            if (panel._virtualList.ItemCount == 0)
            {
                var rows = new string[10000];
                for (var i = 0; i < rows.Length; i++)
                {
                    rows[i] = $"第 {i + 1} 行 / 10000";
                }
                panel._virtualList.SetData(rows, rowHeight: 30);
            }
        }
    }

    /// <summary>NodePool 压力：批量 Get + 随机位置 + 漂移动画，3 秒后统一回收。</summary>
    private void SpawnCubes()
    {
        ReleaseCubes(); // 先清旧的
        _cubePool ??= new NodePool(_cubeScene);

        var host = GetTree().Root;
        for (var i = 0; i < 200; i++)
        {
            var cube = (Control)_cubePool.Get();
            host.AddChild(cube);
            cube.Position = new Vector2(
                Random.Shared.Next(0, (int)host.Size.X), Random.Shared.Next(0, (int)host.Size.Y));
            var tween = cube.CreateTween();
            var target = cube.Position + new Vector2(Random.Shared.Next(-120, 120), Random.Shared.Next(-120, 120));
            tween.TweenProperty(cube, "position", target, 3.0);
            _cubeTweens.Add(tween);
        }
        UpdatePoolLabel();
    }

    private void ReleaseCubes()
    {
        foreach (var tween in _cubeTweens)
        {
            if (tween.IsValid())
            {
                tween.Kill();
            }
        }
        _cubeTweens.Clear();
        if (_cubePool != null)
        {
            // 池的 Release 需要逐节点；这里走 Clear 整体回收（演示"退出清场"语义）
            _cubePool.Clear();
        }
        UpdatePoolLabel();
    }

    private void UpdatePoolLabel()
    {
        _poolLabel.Text = _cubePool == null ? "池：未使用" : $"池：空闲 {_cubePool.IdleCount} / 在用 {_cubePool.InUseCount}";
    }

    public override void _ExitTree()
    {
        ReleaseCubes();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public static void ResetForTests() => Instance = null;
}
