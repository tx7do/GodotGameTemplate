using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 系统菜单（Esc / Android 返回键呼出）：继续 / 设置 / 退出游戏（二次确认）。
/// 呼出即暂停；「继续」恢复。菜单自身 ProcessMode=Always，暂停下可交互。
/// 设置入口打开主包同一个 SettingsPanel（启动期与游戏内共用）。
/// </summary>
public sealed partial class SystemMenu : CanvasLayer
{
    public static SystemMenu? Instance { get; private set; }
    private static bool _langSubscribed;

    private Label _titleLabel = null!;
    private Button _continueButton = null!;
    private Button _settingsButton = null!;
    private Button _exitButton = null!;
    private Label _confirmLabel = null!;
    private HBoxContainer _confirmButtons = null!;
    private Button _confirmYes = null!;
    private Button _confirmNo = null!;
    private VBoxContainer _mainButtons = null!;

    public static SystemMenu Ensure(Node parent)
    {
        if (Instance != null && GodotObject.IsInstanceValid(Instance))
        {
            return Instance;
        }

        var menu = new SystemMenu { Name = "SystemMenu", Layer = 850, Visible = false, ProcessMode = ProcessModeEnum.Always };
        parent.AddChild(menu);

        var root = UiBuilder.CreateRoot(menu, "Root");
        UiBuilder.CreateRect(root, UiBuilder.Scrim, Control.MouseFilterEnum.Stop)
            .SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);

        var panel = UiBuilder.CreatePanel(center, new Color(0.12f, 0.14f, 0.18f), cornerRadius: 10, pad: 24);
        var box = UiBuilder.CreateVBox(panel, 12);
        box.CustomMinimumSize = new Vector2(320, 0);

        menu._titleLabel = UiBuilder.CreateLabel(box, "", fontSize: 22, align: HorizontalAlignment.Center);

        menu._mainButtons = UiBuilder.CreateVBox(box, 8);
        menu._continueButton = UiBuilder.CreateButton(menu._mainButtons, "", 18, menu.OnContinue);
        menu._settingsButton = UiBuilder.CreateButton(menu._mainButtons, "", 18, menu.OnSettings);
        menu._exitButton = UiBuilder.CreateButton(menu._mainButtons, "", 18, menu.OnExitRequested);

        menu._confirmLabel = UiBuilder.CreateLabel(box, "", fontSize: 16, align: HorizontalAlignment.Center);
        menu._confirmButtons = UiBuilder.CreateHBox(box, 12);
        menu._confirmButtons.Alignment = BoxContainer.AlignmentMode.Center;
        menu._confirmYes = UiBuilder.CreateButton(menu._confirmButtons, "", 16, menu.OnExitConfirmed);
        menu._confirmNo = UiBuilder.CreateButton(menu._confirmButtons, "", 16, menu.OnCancelConfirm);

        Instance = menu;
        if (!_langSubscribed)
        {
            Localization.LanguageChanged += () => Instance?.RefreshTexts();
            _langSubscribed = true;
        }
        return menu;
    }

    public new void Show()
    {
        ShowMainView();
        GamePause.Pause();
        Visible = true;
        RefreshTexts();
    }

    public new void Hide()
    {
        Visible = false;
    }

    public void Toggle()
    {
        if (Visible)
        {
            OnContinue();
        }
        else
        {
            Show();
        }
    }

    private void ShowMainView()
    {
        _mainButtons.Visible = true;
        _confirmLabel.Visible = false;
        _confirmButtons.Visible = false;
    }

    private void ShowConfirmView()
    {
        _mainButtons.Visible = false;
        _confirmLabel.Visible = true;
        _confirmButtons.Visible = true;
        RefreshTexts();
    }

    private void OnContinue()
    {
        Visible = false;
        GamePause.Resume();
    }

    private void OnSettings()
    {
        SettingsPanel.Ensure(this).Show();
    }

    private void OnExitRequested() => ShowConfirmView();

    private void OnExitConfirmed()
    {
        Visible = false;
        // 回大厅流程会统一 Resume + 清场
        GameRuntime.RequestReturnToHall();
    }

    private void OnCancelConfirm() => ShowMainView();

    private void RefreshTexts()
    {
        _titleLabel.Text = Localization.Get("ui.menu.paused");
        _continueButton.Text = Localization.Get("ui.menu.continue");
        _settingsButton.Text = Localization.Get("ui.menu.settings");
        _exitButton.Text = Localization.Get("ui.menu.exit_game");
        _confirmLabel.Text = Localization.Get("ui.menu.exit_confirm");
        _confirmYes.Text = Localization.Get("ui.common.confirm");
        _confirmNo.Text = Localization.Get("ui.common.cancel");
    }

    public override void _Process(double delta)
    {
        if (BackKey.PressedThisFrame && SettingsPanel.Instance is not { Visible: true })
        {
            Toggle();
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
