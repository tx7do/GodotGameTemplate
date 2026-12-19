using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 刘海屏/圆角/手势条安全区适配：把控件约束到系统安全区。
/// 安全区取「显示器的安全区 ∩ 窗口矩形」再换算成内容坐标——
/// 桌面端交集恒等于窗口本身（自动无操作）；移动端全屏时窗口即屏幕，正确收缩。
/// 注意：GetDisplaySafeArea 返回的是相对物理屏幕的坐标，直接拿来做窗口内偏移会把
/// 内容推出窗口外（界面"全空"事故的根因），必须先与窗口矩形求交。
/// </summary>
public static class SafeAreaFitter
{
    public static void Fit(Control control)
    {
        control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var viewportSize = control.GetViewportRect().Size;
        var windowSize = (Vector2)DisplayServer.WindowGetSize();
        var windowPos = (Vector2)DisplayServer.WindowGetPosition();
        if (windowSize.X <= 0 || windowSize.Y <= 0 || viewportSize.X <= 0 || viewportSize.Y <= 0)
        {
            return;
        }

        // 物理像素 → 内容坐标比例（canvas_items 拉伸模式下两者不同）
        var ratio = viewportSize / windowSize;

        var safeRaw = DisplayServer.GetDisplaySafeArea((int)DisplayServer.ScreenOfMainWindow);
        var safeScreen = new Rect2(safeRaw.Position, safeRaw.Size);
        var windowRect = new Rect2(windowPos, windowSize);
        if (safeScreen.Size.X <= 0 || safeScreen.Size.Y <= 0 || !safeScreen.Intersects(windowRect))
        {
            return; // 无安全区信息（桌面常见）或完全不相交：满铺
        }

        var clipped = safeScreen.Intersection(windowRect);
        if (clipped.Size.X <= 0 || clipped.Size.Y <= 0)
        {
            return;
        }

        // 以窗口为原点换算
        var rel = (clipped.Position - windowPos) * ratio;
        var relEnd = (clipped.End - windowPos) * ratio;
        control.OffsetLeft = rel.X;
        control.OffsetTop = rel.Y;
        control.OffsetRight = relEnd.X - viewportSize.X;
        control.OffsetBottom = relEnd.Y - viewportSize.Y;
    }
}
