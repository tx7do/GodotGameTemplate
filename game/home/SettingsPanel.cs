using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 设置面板：音乐/音效/震动/帧率/语言/缓存占用与清理（3 秒二次确认）。
/// 启动期由 Bootstrap Ensure（热更加载前就可用），游戏内由系统菜单打开——全局共用同一实例。
/// 读写全部走 GameSettings 门面（数据只有 PlayerSettings 一份）。
/// </summary>
public sealed partial class SettingsPanel : CanvasLayer
{
    public static SettingsPanel? Instance { get; private set; }
    private static bool _langSubscribed;

    private Label _titleLabel = null!;
    private Label _musicLabel = null!;
    private CheckButton _musicToggle = null!;
    private Label _sfxLabel = null!;
    private CheckButton _sfxToggle = null!;
    private Label _vibrationLabel = null!;
    private CheckButton _vibrationToggle = null!;
    private Label _frameRateLabel = null!;
    private OptionButton _frameRateOption = null!;
    private Label _languageLabel = null!;
    private OptionButton _languageOption = null!;
    private Label _cacheLabel = null!;
    private Button _clearButton = null!;
    private Button _closeButton = null!;

    private DateTime _clearArmedUntil = DateTime.MinValue;

    private static readonly (string Lang, string Key)[] Languages =
    [
        ("zh-CN", "ui.lang.zh"),
        ("en", "ui.lang.en"),
    ];

    public static SettingsPanel Ensure(Node parent)
    {
        if (Instance != null && GodotObject.IsInstanceValid(Instance))
        {
            return Instance;
        }

        var panel = new SettingsPanel
        {
            Name = "SettingsPanel",
            Layer = 860,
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

        var box = UiBuilder.CreateVBox(UiBuilder.CreatePanel(center, new Color(0.12f, 0.14f, 0.18f), 10, 24), 10);
        box.CustomMinimumSize = new Vector2(380, 0);

        panel._titleLabel = UiBuilder.CreateLabel(box, "", fontSize: 22, align: HorizontalAlignment.Center);

        // 开关行：label + CheckButton
        (panel._musicLabel, panel._musicToggle) = panel.CreateToggleRow(box);
        (panel._sfxLabel, panel._sfxToggle) = panel.CreateToggleRow(box);
        (panel._vibrationLabel, panel._vibrationToggle) = panel.CreateToggleRow(box);
        panel._musicToggle.Toggled += v =>
        {
            GameSettings.SetMusic(v);
            Haptics.Vibrate(20);
        };
        panel._sfxToggle.Toggled += v =>
        {
            GameSettings.SetSfx(v);
            Haptics.Vibrate(20);
        };
        panel._vibrationToggle.Toggled += v =>
        {
            GameSettings.SetVibration(v);
            Haptics.Vibrate(20);
        };

        // 帧率行
        var fpsRow = UiBuilder.CreateHBox(box, 12);
        panel._frameRateLabel = UiBuilder.CreateLabel(fpsRow, "", 16);
        panel._frameRateLabel.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        panel._frameRateOption = UiBuilder.CreateOptionButton();
        foreach (var fps in PlayerSettings.FrameRateChoices)
        {
            panel._frameRateOption.AddItem($"{fps}");
        }
        panel._frameRateOption.ItemSelected += index =>
            GameSettings.SetFrameRate(PlayerSettings.FrameRateChoices[(int)index]);
        fpsRow.AddChild(panel._frameRateOption);

        // 语言行
        var langRow = UiBuilder.CreateHBox(box, 12);
        panel._languageLabel = UiBuilder.CreateLabel(langRow, "", 16);
        panel._languageLabel.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        panel._languageOption = UiBuilder.CreateOptionButton();
        panel._languageOption.ItemSelected += index =>
        {
            if (index >= 0 && index < Languages.Length)
            {
                Localization.SetLanguage(Languages[index].Lang);
            }
        };
        langRow.AddChild(panel._languageOption);

        // 缓存行
        var cacheRow = UiBuilder.CreateHBox(box, 12);
        panel._cacheLabel = UiBuilder.CreateLabel(cacheRow, "", 14, UiBuilder.TextMuted);
        panel._cacheLabel.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        panel._clearButton = UiBuilder.CreateButton(cacheRow, "", 14, panel.OnClearClicked);

        panel._closeButton = UiBuilder.CreateButton(box, "", 16, panel.Hide);
        panel._closeButton.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;

        Instance = panel;
        if (!_langSubscribed)
        {
            Localization.LanguageChanged += () => Instance?.RefreshAll();
            _langSubscribed = true;
        }
        return panel;
    }

    private (Label Label, CheckButton Toggle) CreateToggleRow(VBoxContainer parent)
    {
        var row = UiBuilder.CreateHBox(parent, 12);
        var label = UiBuilder.CreateLabel(row, "", 16);
        label.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        var toggle = UiBuilder.CreateCheckButton();
        row.AddChild(toggle);
        return (label, toggle);
    }

    public new void Show()
    {
        Visible = true;
        SyncFromSettings();
        RefreshAll();
    }

    public new void Hide()
    {
        Visible = false;
        _clearArmedUntil = DateTime.MinValue;
    }

    public void Toggle()
    {
        if (Visible)
        {
            Hide();
        }
        else
        {
            Show();
        }
    }

    private void SyncFromSettings()
    {
        _musicToggle.SetPressedNoSignal(GameSettings.Music);
        _sfxToggle.SetPressedNoSignal(GameSettings.Sfx);
        _vibrationToggle.SetPressedNoSignal(GameSettings.Vibration);
        var fpsIndex = Array.IndexOf(PlayerSettings.FrameRateChoices, GameSettings.TargetFrameRate);
        _frameRateOption.Selected = fpsIndex < 0 ? 1 : fpsIndex;
    }

    private void OnClearClicked()
    {
        // 3 秒二次确认：第一次点进入待确认态，3 秒内再点才执行
        if (DateTime.UtcNow < _clearArmedUntil)
        {
            _clearArmedUntil = DateTime.MinValue;
            var ok = CacheManager.TryClearAll();
            RefreshAll();
            _clearButton.Text = Localization.Get(ok ? "ui.settings.cleared" : "ui.settings.clear_failed");
        }
        else
        {
            _clearArmedUntil = DateTime.UtcNow.AddSeconds(3);
            _clearButton.Text = Localization.Get("ui.settings.clear_confirm");
        }
    }

    private void RefreshAll()
    {
        _titleLabel.Text = Localization.Get("ui.settings.title");
        _musicLabel.Text = Localization.Get("ui.settings.music");
        _sfxLabel.Text = Localization.Get("ui.settings.sfx");
        _vibrationLabel.Text = Localization.Get("ui.settings.vibration");
        _frameRateLabel.Text = Localization.Get("ui.settings.frame_rate");
        _languageLabel.Text = Localization.Get("ui.settings.language");

        var selected = Localization.Language;
        _languageOption.Clear();
        var langIndex = 0;
        for (var i = 0; i < Languages.Length; i++)
        {
            _languageOption.AddItem(Localization.Get(Languages[i].Key));
            if (Languages[i].Lang == selected)
            {
                langIndex = i;
            }
        }
        _languageOption.Selected = langIndex;

        _clearButton.Text = Localization.Get("ui.settings.clear_cache");
        _closeButton.Text = Localization.Get("ui.common.close");
        RefreshCacheSize();
    }

    private void RefreshCacheSize()
    {
        _cacheLabel.Text = $"{Localization.Get("ui.settings.cache")}: "
            + Localization.Format("ui.settings.cache_size", CacheManager.CacheBytes() / 1048576.0);
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }
        // 待确认态 3 秒超时还原
        if (_clearArmedUntil != DateTime.MinValue && DateTime.UtcNow >= _clearArmedUntil)
        {
            _clearArmedUntil = DateTime.MinValue;
            _clearButton.Text = Localization.Get("ui.settings.clear_cache");
        }
        if (BackKey.PressedThisFrame)
        {
            Hide();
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
