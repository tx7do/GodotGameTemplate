using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 结算面板样板：胜利/失败标题 + 分数 + 重开/下一关/回大厅 三按钮（按需显示）。
/// 展示即暂停（GamePause），关闭时恢复——与 SystemMenu 语义一致。
/// 典型用法（示例游戏 LevelView 有完整接入）：
///   ResultPanel.ShowResult(this, "ui.result.victory", score,
///       onRestart: () => _ = GameFlow.Restart(),
///       onNext: () => _ = GameFlow.LoadLevel(next),
///       onHome: () => GameRuntime.RequestReturnToHall());
/// </summary>
public sealed partial class ResultPanel : CanvasLayer
{
    public static ResultPanel? Instance { get; private set; }
    private static bool _langSubscribed;

    private Label _titleLabel = null!;
    private Label _scoreLabel = null!;
    private Button _restartButton = null!;
    private Button _nextButton = null!;
    private Button _homeButton = null!;

    private string _titleKey = "ui.result.victory";
    private int _score;
    private Action? _onRestart;
    private Action? _onNext;
    private Action? _onHome;
    private bool _wasPaused;

    public static ResultPanel Ensure(Node parent)
    {
        if (Instance != null && GodotObject.IsInstanceValid(Instance))
        {
            return Instance;
        }

        var panel = new ResultPanel
        {
            Name = "ResultPanel",
            Layer = 880,
            Visible = false,
            ProcessMode = ProcessModeEnum.Always,
        };
        parent.AddChild(panel);

        var root = UiBuilder.CreateRoot(panel, "Root");
        UiBuilder.CreateRect(root, UiBuilder.Scrim, Control.MouseFilterEnum.Stop)
            .SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);

        var box = UiBuilder.CreateVBox(UiBuilder.CreatePanel(center, new Color(0.12f, 0.14f, 0.18f), 10, 28), 12);
        box.CustomMinimumSize = new Vector2(360, 0);

        panel._titleLabel = UiBuilder.CreateLabel(box, "", fontSize: 26, align: HorizontalAlignment.Center);
        panel._scoreLabel = UiBuilder.CreateLabel(box, "", fontSize: 18, color: UiBuilder.TextMuted, align: HorizontalAlignment.Center);

        panel._restartButton = UiBuilder.CreateButton(box, "", 16, () => panel.CloseAnd(panel._onRestart));
        panel._nextButton = UiBuilder.CreateButton(box, "", 16, () => panel.CloseAnd(panel._onNext));
        panel._homeButton = UiBuilder.CreateButton(box, "", 16, () => panel.CloseAnd(panel._onHome));

        Instance = panel;
        if (!_langSubscribed)
        {
            Localization.LanguageChanged += () => Instance?.RefreshTexts();
            _langSubscribed = true;
        }
        return panel;
    }

    /// <summary>展示结算。三个回调按需给：null 的按钮不显示。</summary>
    public static void ShowResult(
        Node parent, string titleKey, int score,
        Action? onRestart = null, Action? onNext = null, Action? onHome = null)
    {
        var panel = Ensure(parent);
        panel._titleKey = titleKey;
        panel._score = score;
        panel._onRestart = onRestart;
        panel._onNext = onNext;
        panel._onHome = onHome;

        panel._wasPaused = GamePause.IsPaused;
        GamePause.Pause(); // 结算即暂停；关闭时还原到展示前的暂停态

        panel._restartButton.Visible = onRestart != null;
        panel._nextButton.Visible = onNext != null;
        panel._homeButton.Visible = onHome != null;
        panel.Visible = true;
        panel.RefreshTexts();
    }

    private void CloseAnd(Action? action)
    {
        Visible = false;
        if (!_wasPaused)
        {
            GamePause.Resume();
        }
        action?.Invoke();
    }

    private void RefreshTexts()
    {
        _titleLabel.Text = Localization.Get(_titleKey);
        _scoreLabel.Text = Localization.Format("ui.sample.score", _score);
        _restartButton.Text = Localization.Get("ui.result.again");
        _nextButton.Text = Localization.Get("ui.sample.next_level");
        _homeButton.Text = Localization.Get("ui.menu.exit_game");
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
