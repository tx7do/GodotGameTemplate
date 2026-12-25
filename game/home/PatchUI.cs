using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 补丁/更新进度界面：启动流程的六步里所有阻断态（检查更新、下载、失败重试、维护、强更）都显示在这层。
/// 文案存 key + args（语言切换即重渲染）；进度每帧从 GameUpdateManager 拉取（避免跨线程触碰节点）。
/// </summary>
public sealed partial class PatchUI : CanvasLayer
{
    private static PatchUI? _instance;
    private static bool _langSubscribed;

    private Label _title = null!;
    private ProgressBar _bar = null!;
    private Label _percent = null!;
    private Label _hint = null!;
    private HBoxContainer _buttons = null!;
    private Button _retryButton = null!;
    private Button _updateButton = null!;

    private string _textKey = "ui.patch.checking";
    private object?[] _args = [];
    private bool _showBar;

    /// <summary>重试按钮被点（Bootstrap 决定重跑哪一步）。</summary>
    public event Action? RetryRequested;
    /// <summary>「去更新」被点（Bootstrap 打开强更地址）。</summary>
    public event Action? UpdateRequested;

    public static PatchUI Ensure(Node parent)
    {
        if (_instance != null && GodotObject.IsInstanceValid(_instance))
        {
            return _instance;
        }

        var ui = new PatchUI { Name = "PatchUI", Layer = 900, Visible = false };
        parent.AddChild(ui);

        var root = UiBuilder.CreateRoot(ui, "Root");
        UiBuilder.CreateRect(root, UiBuilder.Scrim, Control.MouseFilterEnum.Stop)
            .SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);

        var panel = UiBuilder.CreatePanel(center, new Color(0.12f, 0.14f, 0.18f), cornerRadius: 10, pad: 28);
        var box = UiBuilder.CreateVBox(panel, 10);
        box.CustomMinimumSize = new Vector2(420, 0);

        ui._title = UiBuilder.CreateLabel(box, "", fontSize: 22, align: HorizontalAlignment.Center);
        ui._bar = UiBuilder.CreateProgressBar(box, height: 12);
        ui._percent = UiBuilder.CreateLabel(box, "", fontSize: 14, color: UiBuilder.TextMuted, align: HorizontalAlignment.Center);
        ui._hint = UiBuilder.CreateLabel(box, "", fontSize: 14, color: UiBuilder.TextMuted, align: HorizontalAlignment.Center, autowrap: true);
        ui._buttons = UiBuilder.CreateHBox(box, 12);
        ui._buttons.Alignment = BoxContainer.AlignmentMode.Center;

        ui._retryButton = UiBuilder.CreateButton(ui._buttons, Localization.Get("ui.common.retry"), fontSize: 18,
            () => ui.RetryRequested?.Invoke());
        ui._updateButton = UiBuilder.CreateButton(ui._buttons, Localization.Get("ui.patch.go_update"), fontSize: 18,
            () => ui.UpdateRequested?.Invoke());

        _instance = ui;
        if (!_langSubscribed)
        {
            Localization.LanguageChanged += () => _instance?.RefreshTexts();
            _langSubscribed = true;
        }
        return ui;
    }

    public new void Show()
    {
        base.Show();
        RefreshTexts();
    }

    public new void Hide()
    {
        base.Hide();
    }

    /// <summary>显示状态文本（key + 占位符参数，语言切换自动重渲染）。</summary>
    public void SetText(string key, params object?[] args)
    {
        _textKey = key;
        _args = args;
        RefreshTexts();
    }

    /// <summary>显示进度条形态（下载中）。</summary>
    public void ShowProgress(string key, params object?[] args)
    {
        _showBar = true;
        _retryButton.Visible = false;
        _updateButton.Visible = false;
        SetText(key, args);
    }

    /// <summary>失败态：显示重试按钮。</summary>
    public void ShowFailed(string key = "ui.patch.failed")
    {
        _showBar = false;
        SetText(key);
        _retryButton.Visible = true;
        _updateButton.Visible = false;
        Show();
    }

    /// <summary>强更态：显示「去更新」按钮。</summary>
    public void ShowForceUpdate(string key = "ui.patch.force_update")
    {
        _showBar = false;
        SetText(key);
        _retryButton.Visible = false;
        _updateButton.Visible = true;
        Show();
    }

    private void RefreshTexts()
    {
        _title.Text = Localization.Format(_textKey, _args);
        _retryButton.Text = Localization.Get("ui.common.retry");
        _updateButton.Text = Localization.Get("ui.patch.go_update");
        _bar.Visible = _showBar;
        _percent.Visible = _showBar;
    }

    public override void _Process(double delta)
    {
        if (!Visible || !_showBar)
        {
            return;
        }
        var p = GameUpdateManager.CurrentProgress;
        _bar.Value = p;
        _percent.Text = Localization.Format("ui.patch.progress", $"{p * 100:F0}%", "100%");
    }

    public override void _ExitTree()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    public static void ResetForTests() => _instance = null;
}
