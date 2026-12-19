using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 持久化目录约定（全部基于 user://，Windows 下即 %APPDATA%\Godot\app_userdata\&lt;项目名&gt;\）：
///   save/    存档与玩家设置（受"清空存档"工具影响）
///   cache/   更新下载暂存区（staging/prev/当前三态轮换，诊断台与"清缓存"管理）
///   patches/ 已生效的本地补丁 PCK（启动时尽早 LoadResourcePack）
/// </summary>
public static class Paths
{
    private static string? _userRoot;

    public static string UserRoot => _userRoot ??= ProjectSettings.GlobalizePath("user://");
    public static string SaveDir => Path.Combine(UserRoot, "save");
    public static string CacheDir => Path.Combine(UserRoot, "cache");
    public static string PatchesDir => Path.Combine(UserRoot, "patches");

    /// <summary>玩家设置文件（不随存档槽切换）。</summary>
    public static string PlayerSettingsFile => Path.Combine(SaveDir, "player_settings.json");

    /// <summary>存档文件路径；slot 0 = 老单档行为（save/ 根），其它槽 save/slot_N/。</summary>
    public static string SlotFile(int slot, string key)
    {
        return slot <= 0
            ? Path.Combine(SaveDir, key + ".json")
            : Path.Combine(SaveDir, $"slot_{slot}", key + ".json");
    }

    public static void ResetForTests() => _userRoot = null;
}
