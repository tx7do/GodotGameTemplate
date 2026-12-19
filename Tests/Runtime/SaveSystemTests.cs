using GdUnit4;
using GameTemplate.Common;
using GameTemplate.Games.Main;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Runtime;

/// <summary>
/// 存档系统运行时契约（依赖 user:// 目录，需 Godot 运行时）：
/// 读写往返、多槽位、版本迁移、GTS1 加密往返、明文兼容。
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class SaveSystemTests
{
    private const string Key = "test_save_data";

    [BeforeTest]
    public void SetUp()
    {
        SaveSystem.ResetForTests();
        SaveEvents.ResetForTests();
    }

    [AfterTest]
    public void TearDown()
    {
        SaveSystem.SetEncryptionKey("");
        SaveSystem.Delete(Key, 0);
        SaveSystem.Delete(Key, 1);
        SaveSystem.Delete(Key, 2);
        SaveSystem.ResetForTests();
        SaveEvents.ResetForTests();
    }

    [TestCase]
    public void SaveThenLoad_RoundTrips()
    {
        SaveSystem.Save(Key, new SampleData { Score = 42, Level = "2" });
        var loaded = SaveSystem.Load<SampleData>(Key);
        AssertThat(loaded).IsNotNull();
        AssertThat(loaded!.Score).IsEqual(42);
        AssertThat(loaded.Level).IsEqual("2");
        AssertThat(SaveSystem.Has(Key)).IsTrue();
    }

    [TestCase]
    public void Load_Missing_ReturnsDefault()
    {
        AssertThat(SaveSystem.Load<SampleData>("test_never_written")).IsNull();
        AssertThat(SaveSystem.Has("test_never_written")).IsFalse();
    }

    [TestCase]
    public void Slots_AreIsolated()
    {
        SaveSystem.Save(Key, new SampleData { Score = 1 }, 1);
        SaveSystem.Save(Key, new SampleData { Score = 2 }, 2);

        AssertThat(SaveSystem.Load<SampleData>(Key, 1)!.Score).IsEqual(1);
        AssertThat(SaveSystem.Load<SampleData>(Key, 2)!.Score).IsEqual(2);
        AssertThat(SaveSystem.Load<SampleData>(Key, 0)).IsNull();

        AssertThat(SaveSystem.SlotHasAny(1)).IsTrue();
        AssertThat(SaveSystem.SlotHasAny(0)).IsFalse();
        AssertThat(SaveSystem.ListSlots()).Contains(1, 2);
    }

    [TestCase]
    public void SwitchSlot_BroadcastsAndPersists()
    {
        var notified = new List<int>();
        SaveEvents.SlotChanged += slot => notified.Add(slot);
        SaveSystem.SwitchSlot(3);
        AssertThat(notified).ContainsExactly(3);
        AssertThat(SaveSystem.ActiveSlot).IsEqual(3);
        // 回 0，清理
        SaveSystem.SwitchSlot(0);
        AssertThat(SaveSystem.ActiveSlot).IsEqual(0);
        AssertThat(notified).ContainsExactly(3, 0);
    }

    [TestCase]
    public void Versioned_MigratesUpTheChain()
    {
        // 写 v1 结构（直接写旧 JSON，模拟老档）
        AtomicFile.WriteAllText(Paths.SlotFile(0, Key), """{"score":7}""");

        var loaded = SaveSystem.LoadVersioned<SampleData>(Key, 2, (fromVersion, json) =>
        {
            if (fromVersion == 1)
            {
                var old = System.Text.Json.JsonSerializer.Deserialize(json, TemplateJsonContext.Default.SampleDataV1);
                return System.Text.Json.JsonSerializer.Serialize(
                    new SampleData { Score = old?.Score ?? 0, Level = "1" },
                    TemplateJsonContext.Default.SampleData);
            }
            return null;
        });

        AssertThat(loaded).IsNotNull();
        AssertThat(loaded!.Score).IsEqual(7);
        AssertThat(loaded.Level).IsEqual("1");
    }

    [TestCase]
    public void Versioned_NewerSave_ReturnsDefault()
    {
        SaveSystem.SaveVersioned(Key, new SampleData { Score = 9 }, 99);
        var loaded = SaveSystem.LoadVersioned<SampleData>(Key, 2, (_, _) => null);
        AssertThat(loaded).IsNull(); // 新版档+旧版程序：不迁移不炸
    }

    [TestCase]
    public void Encryption_RoundTrips_AndWritesGts1Magic()
    {
        SaveSystem.SetEncryptionKey("pass-phrase-123");
        AssertThat(SaveSystem.EncryptionEnabled).IsTrue();

        SaveSystem.Save(Key, new SampleData { Score = 5, Level = "1" });
        var raw = AtomicFile.ReadAllBytes(Paths.SlotFile(0, Key));
        AssertThat(System.Text.Encoding.ASCII.GetString(raw, 0, 4)).IsEqual("GTS1"); // 密文落盘
        AssertThat(System.Text.Encoding.UTF8.GetString(raw).Contains("Score")).IsFalse(); // 明文不泄漏

        var loaded = SaveSystem.Load<SampleData>(Key);
        AssertThat(loaded!.Score).IsEqual(5);

        // 关闭加密重写 → 明文 JSON
        SaveSystem.SetEncryptionKey("");
        SaveSystem.Save(Key, new SampleData { Score = 6 });
        var text = AtomicFile.ReadAllText(Paths.SlotFile(0, Key));
        AssertThat(text.Contains("Score")).IsTrue();
        AssertThat(SaveSystem.Load<SampleData>(Key)!.Score).IsEqual(6);
    }

    [TestCase]
    public void PlaintextFile_Readable_WhenEncryptionEnabled()
    {
        // 老明文档在开启加密后仍可读（只影响新写入）
        AtomicFile.WriteAllText(Paths.SlotFile(0, Key), """{"score":11,"level":"1"}""");
        SaveSystem.SetEncryptionKey("some-key");
        var loaded = SaveSystem.Load<SampleData>(Key);
        AssertThat(loaded!.Score).IsEqual(11);
        // 下次写入自动转密文
        SaveSystem.Save(Key, new SampleData { Score = 12 });
        AssertThat(System.Text.Encoding.ASCII.GetString(AtomicFile.ReadAllBytes(Paths.SlotFile(0, Key)), 0, 4))
            .IsEqual("GTS1");
    }

    [TestCase]
    public void Delete_RemovesFile()
    {
        SaveSystem.Save(Key, new SampleData { Score = 1 });
        AssertThat(SaveSystem.Has(Key)).IsTrue();
        SaveSystem.Delete(Key);
        AssertThat(SaveSystem.Has(Key)).IsFalse();
    }
}

