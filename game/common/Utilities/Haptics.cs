using Godot;

namespace GameTemplate.Common;

/// <summary>震动反馈统一入口，受 PlayerSettings.Vibration 开关约束。</summary>
public static class Haptics
{
    public static void Vibrate(int durationMs = 40)
    {
        if (PlayerSettings.Vibration)
        {
            Input.VibrateHandheld(durationMs);
        }
    }
}
