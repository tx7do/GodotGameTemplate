using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 调试 HUD：`--debug-hud` 命令行参数开启（或编辑器菜单开关）。
/// 显示 FPS / 内存 / App 版本 / 当前游戏 id 与版本（GameRuntime 信息桥供数）。
/// </summary>
public sealed partial class DebugHud : CanvasLayer
{
    public static bool Enabled { get; set; }
    public static DebugHud? Instance { get; private set; }

    private Label _label = null!;

    public static void ConfigureFromArgs()
    {
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--debug-hud")
            {
                Enabled = true;
            }
        }
    }

    public static DebugHud? Ensure(Node parent)
    {
        if (!Enabled)
        {
            return null;
        }
        if (Instance != null && GodotObject.IsInstanceValid(Instance))
        {
            return Instance;
        }

        var hud = new DebugHud { Name = "DebugHud", Layer = 1001, ProcessMode = ProcessModeEnum.Always };
        parent.AddChild(hud);

        var root = UiBuilder.CreateRoot(hud, "Root");
        SafeAreaFitter.Fit(root);
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
        hud._label = UiBuilder.CreateLabel(root, "", fontSize: 13, color: new Color(0.6f, 1f, 0.6f));
        hud._label.Position = new Vector2(8, 8);

        Instance = hud;
        return hud;
    }

    public override void _Process(double delta)
    {
        var mem = OS.GetMemoryInfo();
        var physicalBytes = mem.TryGetValue("physical", out var v) ? v.AsInt64() : 0;
        _label.Text = $"FPS {Engine.GetFramesPerSecond()}"
            + $"\nMEM {physicalBytes / 1048576.0:F0} MB"
            + $"\nAPP {ProjectSettings.GetSetting(GameRuntime.AppVersionKey, "0.0.0").AsString()}"
            + $"\nGAME {GameRuntime.CurrentGameId ?? "-"}@{GameRuntime.CurrentGameVersion ?? "-"}";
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
