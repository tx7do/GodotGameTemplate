using System.Globalization;

namespace GameTemplate.Common;

/// <summary>
/// 零依赖极简本地化：表 + 兜底 + 语言变更事件 + 找不到 key 回显 key 本身。
/// 语言状态持久化在 PlayerSettings.Language（单一数据源），本类只负责查表与广播。
/// 热更 PCK 可通过 SetTable 注入新文案表（JSON 文件读取由调用方完成）。
/// </summary>
public static class Localization
{
    public const string DefaultLanguage = "zh-CN";

    public static event Action? LanguageChanged;

    private static readonly Dictionary<string, Dictionary<string, string>> Tables = new();
    private static readonly Dictionary<string, string> Fallback = new();
    private static bool _inited;

    /// <summary>当前语言（跟随 PlayerSettings）。</summary>
    public static string Language => PlayerSettings.Language;

    /// <summary>必须在任何 UI 构建之前调用：恢复语言 + 注册框架文案表。</summary>
    public static void Init()
    {
        if (_inited)
        {
            return;
        }
        PlayerSettings.Load();
        PlayerSettings.Changed += OnSettingsChanged;
        DefaultLocalization.Register();
        _inited = true;
    }

    private static void OnSettingsChanged(PlayerSettings.SettingsChanged e)
    {
        if (e.Field is nameof(PlayerSettings.Language) or null)
        {
            LanguageChanged?.Invoke();
        }
    }

    /// <summary>切换语言（持久化由 PlayerSettings 完成，广播由 Changed 联动）。</summary>
    public static void SetLanguage(string lang) => PlayerSettings.Language = lang;

    /// <summary>查 key；当前语言缺失走兜底表，再缺失回显 key 本身（不抛异常）。</summary>
    public static string Get(string key)
    {
        if (Tables.TryGetValue(Language, out var table) && table.TryGetValue(key, out var value))
        {
            return value;
        }
        return Fallback.TryGetValue(key, out var fb) ? fb : key;
    }

    /// <summary>带占位符格式化（占位符 {0}/{1}...，恒定区域设置保证数字格式稳定）。</summary>
    public static string Format(string key, params object?[] args)
    {
        return string.Format(CultureInfo.InvariantCulture, Get(key), args);
    }

    public static void SetTable(string lang, IEnumerable<KeyValuePair<string, string>> entries)
    {
        if (!Tables.TryGetValue(lang, out var table))
        {
            table = new Dictionary<string, string>();
            Tables[lang] = table;
        }
        foreach (var (key, value) in entries)
        {
            table[key] = value;
        }
    }

    public static void Set(string lang, string key, string value)
    {
        SetTable(lang, [new KeyValuePair<string, string>(key, value)]);
    }

    /// <summary>兜底表（默认中文）：任何语言缺失的 key 都会落到这里。</summary>
    public static void SetFallback(string key, string value) => Fallback[key] = value;

    public static bool HasTable(string lang) => Tables.ContainsKey(lang);

    public static void ResetForTests()
    {
        Tables.Clear();
        Fallback.Clear();
        _inited = false;
        LanguageChanged = null;
        PlayerSettings.ResetForTests();
    }
}
