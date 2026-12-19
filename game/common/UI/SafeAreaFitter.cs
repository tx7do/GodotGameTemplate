using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 刘海屏/圆角/手势条安全区适配：把控件约束到系统安全区。
/// 桌面平台安全区恒为全窗口，本适配恒等无操作。
/// </summary>
public static class SafeAreaFitter
{
    public static void Fit(Control control)
    {
        control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var viewportSize = control.GetViewportRect().Size;
        var windowSize = (Vector2)DisplayServer.WindowGetSize();
        if (windowSize.X <= 0 || windowSize.Y <= 0 || viewportSize.X <= 0 || viewportSize.Y <= 0)
        {
            return;
        }

        // 物理像素 → 内容坐标换算（canvas_items 拉伸模式下两者不同）
        // 4.8 的安全区 API 是 GetDisplaySafeArea（相对物理屏幕）；移动端全屏时窗口即屏幕，换算成立
        var ratio = viewportSize / windowSize;
        var safe = DisplayServer.GetDisplaySafeArea((int)DisplayServer.ScreenOfMainWindow);
        if (safe.Size.X <= 0 || safe.Size.Y <= 0)
        {
            return;
        }

        control.OffsetLeft = safe.Position.X * ratio.X;
        control.OffsetTop = safe.Position.Y * ratio.Y;
        control.OffsetRight = -(windowSize.X - safe.End.X) * ratio.X;
        control.OffsetBottom = -(windowSize.Y - safe.End.Y) * ratio.Y;
    }
}
