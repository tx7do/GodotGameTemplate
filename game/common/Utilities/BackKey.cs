using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 返回键统一入口：桌面 Esc / Android 返回键都映射到内置动作 ui_cancel。
/// </summary>
public static class BackKey
{
    /// <summary>本帧是否按下了返回键。</summary>
    public static bool PressedThisFrame => Input.IsActionJustPressed("ui_cancel");
}
