using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 全屏加载遮罩：GameFlow 换关时自动调用；其它长任务也可复用。
/// </summary>
public sealed partial class LoadingOverlay : CanvasLayer
{
    public static LoadingOverlay? Instance { get; private set; }
    private static bool _langSubscribed;

    private ColorRect _scrim = null!;
    private Label _label = null!;

    private string _textKey = "ui.flow.loading";
    private object?[] _args = [];

    public static LoadingOverlay Ensure(Node parent)
    {
        if (Instance != null && GodotObject.IsInstanceValid(Instance))
        {
            return Instance;
        }

        var overlay = new LoadingOverlay { Name = "LoadingOverlay", Layer = 800, Visible = false };
        parent.AddChild(overlay);

        overlay._scrim = UiBuilder.CreateRect(
            UiBuilder.CreateRoot(overlay, "Root"), UiBuilder.Scrim, Control.MouseFilterEnum.Stop);
        overlay._scrim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        overlay._scrim.AddChild(center);
        overlay._label = UiBuilder.CreateLabel(center, "", fontSize: 22);

        Instance = overlay;
        if (!_langSubscribed)
        {
            Localization.LanguageChanged += () => Instance?.RefreshText();
            _langSubscribed = true;
        }
        return overlay;
    }

    public void Show(string textKey, params object?[] args)
    {
        _textKey = textKey;
        _args = args;
        Visible = true;
        RefreshText();
    }

    public new void Hide()
    {
        Visible = false;
    }

    private void RefreshText()
    {
        _label.Text = Localization.Format(_textKey, _args);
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
