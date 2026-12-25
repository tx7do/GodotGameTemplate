using System.Text.Json;
using Godot;
using FileAccess = Godot.FileAccess;

namespace GameTemplate.Common;

/// <summary>
/// 文案表文件加载器：从目录读取 strings.&lt;lang&gt;.json（扁平 key→value），注入对应语言表。
/// 典型用途：文案表随 PCK 热更——补丁挂载发生在 autoload 的 _EnterTree（早于任何场景），
/// 游戏入口再调用 LoadDirectory 即可让热更后的文案生效（SetTable 覆盖旧值）。
/// </summary>
public static class LocalizationFiles
{
    /// <summary>加载目录下全部 strings.&lt;lang&gt;.json；目录不存在静默跳过（本地开发无 i18n 目录是常态）。</summary>
    public static void LoadDirectory(string resDir)
    {
        using var dir = DirAccess.Open(resDir);
        if (dir == null)
        {
            return;
        }

        dir.ListDirBegin();
        var name = dir.GetNext();
        while (name.Length > 0)
        {
            if (!dir.CurrentIsDir() && name.StartsWith("strings.") && name.EndsWith(".json"))
            {
                var lang = name["strings.".Length..^".json".Length];
                using var file = FileAccess.Open($"{resDir}/{name}", FileAccess.ModeFlags.Read);
                var json = file?.GetAsText();
                if (!string.IsNullOrEmpty(json))
                {
                    try
                    {
                        var entries = JsonSerializer.Deserialize(json, TemplateJsonContext.Default.DictionaryStringString);
                        if (entries != null)
                        {
                            Localization.SetTable(lang, entries);
                            GD.Print($"[LocalizationFiles] {lang}: {entries.Count} entries ← {resDir}/{name}");
                        }
                    }
                    catch (Exception e)
                    {
                        GD.PushWarning($"[LocalizationFiles] failed to parse {resDir}/{name}: {e.Message}");
                    }
                }
            }
            name = dir.GetNext();
        }
        dir.ListDirEnd();
    }

    public static void ResetForTests() { }
}
