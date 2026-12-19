namespace GameTemplate.Common;

/// <summary>
/// 玩家设置的游戏侧门面：只转发，不持有数据（数据只有 PlayerSettings 一份）。
/// 游戏侧（示例游戏/关卡）读设置、订阅变更走这里，与启动期设置面板天然一致。
/// </summary>
public static class GameSettings
{
    public static bool Music => PlayerSettings.Music;
    public static bool Sfx => PlayerSettings.Sfx;
    public static bool Vibration => PlayerSettings.Vibration;
    public static int TargetFrameRate => PlayerSettings.TargetFrameRate;
    public static string Language => PlayerSettings.Language;

    public static void SetMusic(bool value) => PlayerSettings.Music = value;
    public static void SetSfx(bool value) => PlayerSettings.Sfx = value;
    public static void SetVibration(bool value) => PlayerSettings.Vibration = value;
    public static void SetFrameRate(int value) => PlayerSettings.TargetFrameRate = value;
    public static void SetLanguage(string value) => PlayerSettings.Language = value;

    /// <summary>变更事件（field 为空表示批量变更/重载）。</summary>
    public static event Action<PlayerSettings.SettingsChanged>? Changed
    {
        add => PlayerSettings.Changed += value;
        remove => PlayerSettings.Changed -= value;
    }
}
