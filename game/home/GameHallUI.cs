using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 矩阵形态的大厅：滚动游戏列表（名称/版本/状态/进入按钮）+ 右上角设置入口。
/// 单游戏形态由 Bootstrap 自动直进，不显示本层。
/// UI 全代码构建，语言切换即整表重渲染。
/// </summary>
public sealed partial class GameHallUI : CanvasLayer
{
    private static GameHallUI? _instance;
    private static bool _langSubscribed;

    private Label _titleLabel = null!;
    private Button _settingsButton = null!;
    private VBoxContainer _listBox = null!;
    private Label _emptyLabel = null!;

    private IReadOnlyList<GameInfo> _games = [];
    private Func<GameInfo, string>? _stateLabelKey;

    /// <summary>点击某游戏的「进入」。</summary>
    public event Action<GameInfo>? EnterRequested;
    /// <summary>右上角设置按钮。</summary>
    public event Action? SettingsRequested;

    public static GameHallUI Ensure(Node parent)
    {
        if (_instance != null && GodotObject.IsInstanceValid(_instance))
        {
            return _instance;
        }

        var ui = new GameHallUI { Name = "GameHallUI", Layer = 200, Visible = false };
        parent.AddChild(ui);

        var root = UiBuilder.CreateRoot(ui, "Root");
        SafeAreaFitter.Fit(root);

        var bg = UiBuilder.CreateRect(root, new Color(0.08f, 0.09f, 0.12f));
        bg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 48);
        margin.AddThemeConstantOverride("margin_right", 48);
        margin.AddThemeConstantOverride("margin_top", 32);
        margin.AddThemeConstantOverride("margin_bottom", 32);
        root.AddChild(margin);

        var vbox = UiBuilder.CreateVBox(margin, 16);

        // 顶栏：标题 + 设置按钮
        var top = UiBuilder.CreateHBox(vbox, 12);
        ui._titleLabel = UiBuilder.CreateLabel(top, "", fontSize: 28);
        ui._titleLabel.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        ui._settingsButton = UiBuilder.CreateButton(top, "", fontSize: 18, () => ui.SettingsRequested?.Invoke());

        // 游戏滚动列表
        var scroll = new ScrollContainer();
        scroll.SizeFlagsVertical = Control.SizeFlags.Expand;
        scroll.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        vbox.AddChild(scroll);
        ui._listBox = UiBuilder.CreateVBox(scroll, 10);
        ui._listBox.SizeFlagsHorizontal = Control.SizeFlags.Expand;

        ui._emptyLabel = UiBuilder.CreateLabel(vbox, "", fontSize: 18, color: UiBuilder.TextMuted,
            align: HorizontalAlignment.Center);

        _instance = ui;
        if (!_langSubscribed)
        {
            Localization.LanguageChanged += () => _instance?.Rebuild();
            _langSubscribed = true;
        }
        return ui;
    }

    /// <summary>展示大厅。stateLabelKey 返回每个游戏的本地化状态 key（待下载/可更新/已就绪）。</summary>
    public void Show(IReadOnlyList<GameInfo> games, Func<GameInfo, string> stateLabelKey)
    {
        _games = games;
        _stateLabelKey = stateLabelKey;
        Visible = true;
        Rebuild();
    }

    public new void Hide()
    {
        Visible = false;
    }

    private void Rebuild()
    {
        if (!Visible)
        {
            return;
        }

        _titleLabel.Text = Localization.Get("ui.hall.title");
        _settingsButton.Text = Localization.Get("ui.hall.settings");
        _emptyLabel.Text = Localization.Get("ui.hall.empty");

        foreach (var child in _listBox.GetChildren())
        {
            child.QueueFree();
        }

        _emptyLabel.Visible = _games.Count == 0;

        foreach (var game in _games)
        {
            var panel = UiBuilder.CreatePanel(_listBox, new Color(0.14f, 0.16f, 0.2f), cornerRadius: 8, pad: 14);
            panel.SizeFlagsHorizontal = Control.SizeFlags.Expand;

            var row = UiBuilder.CreateHBox(panel, 12);

            var nameLabel = UiBuilder.CreateLabel(row, game.Name, fontSize: 20);
            nameLabel.SizeFlagsHorizontal = Control.SizeFlags.Expand;

            var versionLabel = UiBuilder.CreateLabel(row, Localization.Format("ui.hall.version", game.Version),
                fontSize: 14, color: UiBuilder.TextMuted);

            var stateLabel = UiBuilder.CreateLabel(row, Localization.Get(_stateLabelKey?.Invoke(game) ?? "ui.hall.state_ready"),
                fontSize: 14, color: UiBuilder.Accent);

            var enterButton = UiBuilder.CreateButton(row, Localization.Get("ui.hall.enter"), fontSize: 16,
                () => EnterRequested?.Invoke(game));
            var gameId = game.Id;
            enterButton.TooltipText = gameId;
        }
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
