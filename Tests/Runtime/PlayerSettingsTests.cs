using GdUnit4;
using Godot;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Runtime;

/// <summary>玩家设置运行时契约：事件广播、帧率归一、Apply 一次广播、持久化落盘。</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class PlayerSettingsTests
{
    private List<PlayerSettings.SettingsChanged> _events = null!;

    [BeforeTest]
    public void SetUp()
    {
        PlayerSettings.ResetForTests();
        _events = [];
        PlayerSettings.Changed += e => _events.Add(e);
    }

    [AfterTest]
    public void TearDown()
    {
        PlayerSettings.ResetToDefaults(); // 恢复 user:// 里的默认设置
        PlayerSettings.ResetForTests();
    }

    [TestCase]
    public void Toggle_BroadcastsField()
    {
        PlayerSettings.Music = false;
        AssertThat(_events).HasSize(1);
        AssertThat(_events[0].Field).IsEqual(nameof(PlayerSettings.Music));
        AssertThat(PlayerSettings.Music).IsFalse();
    }

    [TestCase]
    public void SameValue_NoBroadcast()
    {
        var current = PlayerSettings.Music;
        PlayerSettings.Music = current;
        AssertThat(_events).IsEmpty();
    }

    [TestCase]
    public void FrameRate_NormalizedToChoices()
    {
        AssertThat(PlayerSettings.NormalizeFrameRate(15)).IsEqual(30);
        AssertThat(PlayerSettings.NormalizeFrameRate(30)).IsEqual(30);
        AssertThat(PlayerSettings.NormalizeFrameRate(45)).IsEqual(60);
        AssertThat(PlayerSettings.NormalizeFrameRate(60)).IsEqual(60);
        AssertThat(PlayerSettings.NormalizeFrameRate(90)).IsEqual(120);
        AssertThat(PlayerSettings.NormalizeFrameRate(240)).IsEqual(120);
    }

    [TestCase]
    public void Apply_BroadcastsOnce()
    {
        PlayerSettings.Apply(music: false, sfx: false, vibration: false, frameRate: 120);
        AssertThat(_events).HasSize(1);
        AssertThat(_events[0].Field).IsNull(); // 批量变更 field 为 null
        AssertThat(PlayerSettings.Music).IsFalse();
        AssertThat(PlayerSettings.TargetFrameRate).IsEqual(120);
        // 引擎帧率已应用
        AssertThat(Engine.MaxFps).IsEqual(120);
    }

    [TestCase]
    public void Persist_SurvivesReload()
    {
        PlayerSettings.Sfx = false;
        PlayerSettings.Reload();
        AssertThat(PlayerSettings.Sfx).IsFalse();
    }
}
