using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 运行时代码构建 UI 的工具集：框架所有界面（补丁进度/大厅/设置/系统菜单/加载遮罩）都走这里，
/// 零预制体/.tscn 依赖——场景文件只保留骨架，UI 子节点全部代码生成。
/// 参考分辨率 1280x720（project.godot 用 canvas_items 拉伸模式适配）。
/// </summary>
public static class UiBuilder
{
    public const int DesignWidth = 1280;
    public const int DesignHeight = 720;

    // 调色板：与 icon.svg 同源的蓝，其余中性灰
    public static readonly Color Accent = Color.FromHtml("2b6cb0");
    public static readonly Color AccentDark = Color.FromHtml("1e4e8c");
    public static readonly Color Scrim = new(0f, 0f, 0f, 0.62f);
    public static readonly Color TextPrimary = Colors.White;
    public static readonly Color TextMuted = Color.FromHtml("cccccc");
    public static readonly Color Danger = Color.FromHtml("c0392b");

    private static SystemFont? _cjkFont;

    /// <summary>
    /// 共享系统中文字体：零资产体积依赖（桌面/安卓都有系统中文字体，按顺序回退）。
    /// 正式项目若要锁定品牌字体，替换为自己的 FontFile 即可。
    /// </summary>
    public static SystemFont CjkFont => _cjkFont ??= new SystemFont
    {
        FontNames = ["Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "SimHei", "sans-serif"],
    };

    /// <summary>建一个 CanvasLayer（layer 越大越靠上；补丁进度/遮罩类用高 layer）。</summary>
    public static CanvasLayer CreateLayer(Node parent, string name, int layer = 100)
    {
        var l = new CanvasLayer { Name = name, Layer = layer };
        parent.AddChild(l);
        return l;
    }

    /// <summary>满铺根 Control（后续子节点挂它上面）。</summary>
    public static Control CreateRoot(CanvasLayer layer, string name)
    {
        var root = new Control { Name = name };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);
        return root;
    }

    public static Label CreateLabel(
        Control parent, string text, int fontSize = 18, Color? color = null,
        HorizontalAlignment align = HorizontalAlignment.Left, bool autowrap = false)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = align,
            AutowrapMode = autowrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
        };
        label.AddThemeFontOverride("font", CjkFont);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color ?? TextPrimary);
        parent.AddChild(label);
        return label;
    }

    /// <summary>纯色矩形（对应 Unity 版"白图"的用途）。</summary>
    public static ColorRect CreateRect(
        Control parent, Color color, Control.MouseFilterEnum mouseFilter = Control.MouseFilterEnum.Ignore)
    {
        var rect = new ColorRect { Color = color, MouseFilter = mouseFilter };
        parent.AddChild(rect);
        return rect;
    }

    public static VBoxContainer CreateVBox(Control parent, int separation = 8)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", separation);
        parent.AddChild(box);
        return box;
    }

    public static HBoxContainer CreateHBox(Control parent, int separation = 8)
    {
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", separation);
        parent.AddChild(box);
        return box;
    }

    /// <summary>圆角面板（StyleBoxFlat，无需贴图）。</summary>
    public static PanelContainer CreatePanel(Control parent, Color bgColor, int cornerRadius = 8, int pad = 16)
    {
        var panel = new PanelContainer();
        var style = new StyleBoxFlat
        {
            BgColor = bgColor,
            CornerRadiusBottomLeft = cornerRadius,
            CornerRadiusBottomRight = cornerRadius,
            CornerRadiusTopLeft = cornerRadius,
            CornerRadiusTopRight = cornerRadius,
        };
        style.SetContentMarginAll(pad);
        panel.AddThemeStyleboxOverride("panel", style);
        parent.AddChild(panel);
        return panel;
    }

    public static ProgressBar CreateProgressBar(Control parent, int height = 10, Color? fill = null)
    {
        var bar = new ProgressBar
        {
            MinValue = 0,
            MaxValue = 1,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0, height),
        };
        var bg = new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.18f) };
        var fg = new StyleBoxFlat { BgColor = fill ?? Accent, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2, CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2 };
        bar.AddThemeStyleboxOverride("background", bg);
        bar.AddThemeStyleboxOverride("fill", fg);
        parent.AddChild(bar);
        return bar;
    }

    /// <summary>给控件应用共享中文字体（Button/OptionButton/CheckButton 等文本控件）。</summary>
    public static void CjkFontApply(Control control, int fontSize = 16)
    {
        control.AddThemeFontOverride("font", CjkFont);
        control.AddThemeFontSizeOverride("font_size", fontSize);
    }

    public static Button CreateButton(Control parent, string text, int fontSize = 18, Action? onPressed = null, bool autoFont = true)
    {
        var button = new Button { Text = text };
        if (autoFont)
        {
            CjkFontApply(button, fontSize);
        }
        if (onPressed != null)
        {
            button.Pressed += onPressed;
        }
        parent.AddChild(button);
        return button;
    }

    public static OptionButton CreateOptionButton(int fontSize = 16)
    {
        var option = new OptionButton();
        CjkFontApply(option, fontSize);
        return option;
    }

    public static CheckButton CreateCheckButton(int fontSize = 16)
    {
        var check = new CheckButton();
        CjkFontApply(check, fontSize);
        return check;
    }
}
