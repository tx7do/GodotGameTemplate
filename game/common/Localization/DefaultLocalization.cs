namespace GameTemplate.Common;

/// <summary>
/// 框架自带文案表（zh-CN + en）。key 约定 ui.&lt;区域&gt;.*。
/// 游戏自己的文案用同样的方式另起 key 前缀，不要污染 ui.* 框架段。
/// </summary>
public static class DefaultLocalization
{
    public static void Register()
    {
        var zh = new Dictionary<string, string>
        {
            ["ui.common.ok"] = "确定",
            ["ui.common.cancel"] = "取消",
            ["ui.common.confirm"] = "确认",
            ["ui.common.retry"] = "重试",
            ["ui.common.close"] = "关闭",
            ["ui.common.loading"] = "加载中…",

            ["ui.patch.checking"] = "正在检查更新…",
            ["ui.patch.downloading"] = "正在下载更新…",
            ["ui.patch.applying"] = "正在应用更新…",
            ["ui.patch.up_to_date"] = "已是最新版本",
            ["ui.patch.failed"] = "更新失败",
            ["ui.patch.network_slow"] = "网络不稳定，正在重试",
            ["ui.patch.maintenance"] = "服务器维护中，请稍后再试",
            ["ui.patch.force_update"] = "发现新版本，需要更新后才能进入",
            ["ui.patch.go_update"] = "去更新",
            ["ui.patch.progress"] = "{0} / {1}",

            ["ui.hall.title"] = "游戏大厅",
            ["ui.hall.settings"] = "设置",
            ["ui.hall.enter"] = "进入",
            ["ui.hall.state_download"] = "待下载",
            ["ui.hall.state_update"] = "可更新",
            ["ui.hall.state_ready"] = "已就绪",
            ["ui.hall.empty"] = "暂无游戏",
            ["ui.hall.version"] = "版本 {0}",

            ["ui.settings.title"] = "设置",
            ["ui.settings.music"] = "音乐",
            ["ui.settings.sfx"] = "音效",
            ["ui.settings.vibration"] = "震动",
            ["ui.settings.frame_rate"] = "帧率",
            ["ui.settings.language"] = "语言",
            ["ui.settings.cache"] = "缓存占用",
            ["ui.settings.cache_size"] = "{0:F1} MB",
            ["ui.settings.clear_cache"] = "清理缓存",
            ["ui.settings.clear_confirm"] = "确定清理全部缓存？",
            ["ui.settings.cleared"] = "已清理",
            ["ui.settings.clear_failed"] = "清理失败，文件被占用",

            ["ui.menu.paused"] = "已暂停",
            ["ui.menu.continue"] = "继续游戏",
            ["ui.menu.settings"] = "设置",
            ["ui.menu.exit_game"] = "退出游戏",
            ["ui.menu.exit_confirm"] = "确定退出当前游戏？",

            ["ui.flow.loading"] = "正在加载…",
            ["game.sample.notice"] = "默认公告：本条来自主包内置文案（可被热更 PCK 覆盖）",
            ["ui.result.victory"] = "胜利！",
            ["ui.result.defeat"] = "失败…",
            ["ui.result.again"] = "再来一次",

            ["ui.sample.title"] = "示例游戏",
            ["ui.sample.add_score"] = "加分",
            ["ui.sample.score"] = "分数 {0}",
            ["ui.sample.next_level"] = "下一关",
            ["ui.sample.prev_level"] = "上一关",
            ["ui.sample.slot"] = "存档槽 {0}",
            ["ui.sample.saved"] = "已自动保存",
            ["ui.sample.hint"] = "点击按钮加分并自动存档；本示例仅作演示，可整体删除。",

            ["ui.lang.zh"] = "中文",
            ["ui.lang.en"] = "English",
        };

        var en = new Dictionary<string, string>
        {
            ["ui.common.ok"] = "OK",
            ["ui.common.cancel"] = "Cancel",
            ["ui.common.confirm"] = "Confirm",
            ["ui.common.retry"] = "Retry",
            ["ui.common.close"] = "Close",
            ["ui.common.loading"] = "Loading…",

            ["ui.patch.checking"] = "Checking for updates…",
            ["ui.patch.downloading"] = "Downloading update…",
            ["ui.patch.applying"] = "Applying update…",
            ["ui.patch.up_to_date"] = "Up to date",
            ["ui.patch.failed"] = "Update failed",
            ["ui.patch.network_slow"] = "Network unstable, retrying",
            ["ui.patch.maintenance"] = "Server maintenance, please try again later",
            ["ui.patch.force_update"] = "A new version is required to continue",
            ["ui.patch.go_update"] = "Update",
            ["ui.patch.progress"] = "{0} / {1}",

            ["ui.hall.title"] = "Game Hall",
            ["ui.hall.settings"] = "Settings",
            ["ui.hall.enter"] = "Enter",
            ["ui.hall.state_download"] = "Not downloaded",
            ["ui.hall.state_update"] = "Update available",
            ["ui.hall.state_ready"] = "Ready",
            ["ui.hall.empty"] = "No games",
            ["ui.hall.version"] = "Version {0}",

            ["ui.settings.title"] = "Settings",
            ["ui.settings.music"] = "Music",
            ["ui.settings.sfx"] = "Sound",
            ["ui.settings.vibration"] = "Vibration",
            ["ui.settings.frame_rate"] = "Frame rate",
            ["ui.settings.language"] = "Language",
            ["ui.settings.cache"] = "Cache",
            ["ui.settings.cache_size"] = "{0:F1} MB",
            ["ui.settings.clear_cache"] = "Clear cache",
            ["ui.settings.clear_confirm"] = "Clear all cached data?",
            ["ui.settings.cleared"] = "Cleared",
            ["ui.settings.clear_failed"] = "Failed: files are in use",

            ["ui.menu.paused"] = "Paused",
            ["ui.menu.continue"] = "Resume",
            ["ui.menu.settings"] = "Settings",
            ["ui.menu.exit_game"] = "Exit game",
            ["ui.menu.exit_confirm"] = "Exit current game?",

            ["ui.flow.loading"] = "Loading…",
            ["game.sample.notice"] = "Default notice: built into the app package (can be overridden by hot-update PCK)",
            ["ui.result.victory"] = "Victory!",
            ["ui.result.defeat"] = "Defeat…",
            ["ui.result.again"] = "Play again",

            ["ui.sample.title"] = "Sample Game",
            ["ui.sample.add_score"] = "Add score",
            ["ui.sample.score"] = "Score {0}",
            ["ui.sample.next_level"] = "Next level",
            ["ui.sample.prev_level"] = "Previous level",
            ["ui.sample.slot"] = "Slot {0}",
            ["ui.sample.saved"] = "Auto saved",
            ["ui.sample.hint"] = "Tap to add score, auto saves. Demo only — safe to delete.",

            ["ui.lang.zh"] = "中文",
            ["ui.lang.en"] = "English",
        };

        foreach (var (key, value) in zh)
        {
            Localization.SetFallback(key, value);
        }
        Localization.SetTable(Localization.DefaultLanguage, zh);
        Localization.SetTable("en", en);
    }
}
