using GdUnit4;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Runtime;

/// <summary>本地化运行时契约：框架表注册、切语言、兜底、key 回显、格式化、变更事件。</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class LocalizationTests
{
    private int _changedCount;

    [BeforeTest]
    public void SetUp()
    {
        Localization.ResetForTests();
        Localization.Init();
        _changedCount = 0;
        Localization.LanguageChanged += () => _changedCount++;
    }

    [AfterTest]
    public void TearDown()
    {
        Localization.SetLanguage(Localization.DefaultLanguage);
        Localization.ResetForTests();
    }

    [TestCase]
    public void Init_RegistersFrameworkTables()
    {
        AssertThat(Localization.Get("ui.hall.title")).IsEqual("游戏大厅"); // zh 默认
        Localization.SetLanguage("en");
        AssertThat(Localization.Get("ui.hall.title")).IsEqual("Game Hall");
    }

    [TestCase]
    public void MissingKey_EchoesKeyItself()
    {
        AssertThat(Localization.Get("ui.no_such_key")).IsEqual("ui.no_such_key");
    }

    [TestCase]
    public void FallbackTable_ServesAnyLanguage()
    {
        Localization.SetFallback("ui.custom.thing", "兜底文案");
        Localization.SetLanguage("en");
        AssertThat(Localization.Get("ui.custom.thing")).IsEqual("兜底文案");
    }

    [TestCase]
    public void SetLanguage_BroadcastsChanged()
    {
        var before = _changedCount;
        Localization.SetLanguage("en");
        AssertThat(_changedCount).IsEqual(before + 1);
        AssertThat(Localization.Language).IsEqual("en");
    }

    [TestCase]
    public void Format_UsesInvariantNumberStyle()
    {
        AssertThat(Localization.Format("ui.patch.progress", 1, 2)).IsEqual("1 / 2");
        AssertThat(Localization.Format("ui.hall.version", "1.2.3")).IsEqual("版本 1.2.3");
    }

    [TestCase]
    public void SetTable_InjectsRuntimeEntries()
    {
        Localization.SetTable("zh-CN", [new KeyValuePair<string, string>("ui.hall.title", "注入标题")]);
        AssertThat(Localization.Get("ui.hall.title")).IsEqual("注入标题");
    }
}
