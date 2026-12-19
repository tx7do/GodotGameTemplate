using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 过渡遮罩：Cover（渐入黑幕）/ Reveal（渐出）/ SetImmediate。
/// 防场景切换时的空白帧；进游戏/回大厅都会先 Cover。
/// </summary>
public sealed partial class ScreenFader : CanvasLayer
{
    private static ScreenFader? _instance;

    private ColorRect _rect = null!;
    private Tween? _tween;

    public static ScreenFader Ensure(Node parent)
    {
        if (_instance != null && GodotObject.IsInstanceValid(_instance))
        {
            return _instance;
        }
        var fader = new ScreenFader { Name = "ScreenFader", Layer = 1000 };
        parent.AddChild(fader);

        fader._rect = new ColorRect
        {
            Color = Colors.Black,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = new Color(1, 1, 1, 0),
        };
        fader._rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        fader.AddChild(fader._rect);

        _instance = fader;
        return fader;
    }

    public bool IsCovered => _rect.Modulate.A > 0.99f;

    /// <summary>立即置为全遮/全透（无动画，防首帧闪烁用）。</summary>
    public void SetImmediate(bool covered)
    {
        KillTween();
        _rect.Modulate = new Color(1, 1, 1, covered ? 1f : 0f);
    }

    public void Cover(float duration = 0.25f)
    {
        FadeTo(1f, duration);
    }

    public void Reveal(float duration = 0.25f)
    {
        FadeTo(0f, duration);
    }

    private void FadeTo(float alpha, float duration)
    {
        KillTween();
        if (duration <= 0)
        {
            _rect.Modulate = new Color(1, 1, 1, alpha);
            return;
        }
        _tween = CreateTween();
        _tween.TweenProperty(_rect, "modulate:a", alpha, duration);
    }

    private void KillTween()
    {
        if (_tween != null && _tween.IsValid())
        {
            _tween.Kill();
        }
        _tween = null;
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
