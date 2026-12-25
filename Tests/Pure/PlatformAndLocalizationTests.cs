using GdUnit4;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Pure;

/// <summary>
/// 纯逻辑回归：平台实现 Name 多态重写 + 默认本地化关键 key 完整性。
/// </summary>
[TestSuite]
public sealed class PlatformAndLocalizationTests
{
    [TestCase]
    public void PlatformNames_ResolveThroughInterface()
    {
        IPlatform stub = PlatformStub.Instance;
        IPlatform android = PlatformAndroid.Instance;
        IPlatform steam = PlatformSteam.Instance;

        AssertThat(stub.Name).IsEqual("Stub");
        AssertThat(android.Name).IsEqual("Android");
        AssertThat(steam.Name).IsEqual("Steam");
    }

    [TestCase]
    public void DefaultLocalization_ContainsRequiredUiKeys()
    {
        Localization.ResetForTests();
        DefaultLocalization.Register();

        string[] requiredKeys =
        [
            "ui.common.ok",
            "ui.common.cancel",
            "ui.common.close",
            "ui.patch.checking",
            "ui.patch.downloading",
            "ui.patch.failed",
            "ui.patch.maintenance",
            "ui.patch.force_update",
            "ui.hall.title",
            "ui.hall.enter",
            "ui.hall.settings",
            "ui.settings.title",
            "ui.settings.clear_cache",
            "ui.settings.cleared",
            "ui.settings.clear_failed",
            "ui.result.victory",
            "ui.result.defeat",
            "ui.result.again",
            "ui.menu.exit_game",
        ];

        foreach (var key in requiredKeys)
        {
            AssertThat(Localization.Get(key)).IsNotEqual(key);
        }

        Localization.ResetForTests();
    }
}
