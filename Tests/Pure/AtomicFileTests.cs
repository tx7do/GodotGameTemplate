using GdUnit4;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Pure;

[TestSuite]
public sealed class AtomicFileTests
{
    private string _dir = "";

    [BeforeTest]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "ggt_tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    [AfterTest]
    public void TearDown()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    [TestCase]
    public void WriteThenRead_RoundTrips()
    {
        var path = Path.Combine(_dir, "a.json");
        AtomicFile.WriteAllText(path, "{\"v\":1}");
        AssertThat(File.ReadAllText(path)).IsEqual("{\"v\":1}");
        AssertThat(AtomicFile.ReadAllText(path)).IsEqual("{\"v\":1}");
    }

    [TestCase]
    public void Overwrite_LeavesBackup()
    {
        var path = Path.Combine(_dir, "a.json");
        AtomicFile.WriteAllText(path, "old");
        AtomicFile.WriteAllText(path, "new");
        AssertThat(File.ReadAllText(path)).IsEqual("new");
        AssertThat(File.ReadAllText(path + AtomicFile.BackupSuffix)).IsEqual("old");
        // 无 .tmp 残留
        AssertThat(File.Exists(path + AtomicFile.TempSuffix)).IsFalse();
    }

    [TestCase]
    public void Read_MissingFile_FallsBackToBackup()
    {
        var path = Path.Combine(_dir, "a.json");
        AtomicFile.WriteAllText(path, "v1");
        AtomicFile.WriteAllText(path, "v2"); // 覆盖写后 .bak = v1
        File.Delete(path);                   // 目标丢失（只留 .bak）
        AssertThat(AtomicFile.ReadAllText(path)).IsEqual("v1");
        // 且恢复并回写了目标
        AssertThat(File.Exists(path)).IsTrue();
    }

    [TestCase]
    public void Read_MissingWithoutBackup_Throws()
    {
        AssertThrown(() => AtomicFile.ReadAllText(Path.Combine(_dir, "nope.json")))
            .IsInstanceOf<FileNotFoundException>();
    }

    [TestCase]
    public void RecoverFromBackup_OverwritesCorruptTarget()
    {
        var path = Path.Combine(_dir, "a.json");
        AtomicFile.WriteAllText(path, "v1");
        AtomicFile.WriteAllText(path, "v2"); // .bak = v1
        File.WriteAllText(path, "{\"corrupt"); // 模拟写坏
        var recovered = AtomicFile.TryRecoverFromBackup(path, out var content);
        AssertThat(recovered).IsTrue();
        AssertThat(content).IsEqual("v1");
        AssertThat(File.ReadAllText(path)).IsEqual("v1");
    }

    [TestCase]
    public void FirstWrite_NoBackupYet_FallbackThrows()
    {
        // .bak 只在覆盖写时产生；首写即丢则无兜底可回
        var path = Path.Combine(_dir, "first.json");
        AtomicFile.WriteAllText(path, "only");
        File.Delete(path);
        AssertThrown(() => AtomicFile.ReadAllText(path)).IsInstanceOf<FileNotFoundException>();
        AssertThat(AtomicFile.TryRecoverFromBackup(path, out _)).IsFalse();
    }

    [TestCase]
    public void Delete_RemovesAllSiblings()
    {
        var path = Path.Combine(_dir, "a.json");
        AtomicFile.WriteAllText(path, "x");
        File.WriteAllText(path + ".tmp", "y");
        AtomicFile.Delete(path);
        AssertThat(File.Exists(path)).IsFalse();
        AssertThat(File.Exists(path + AtomicFile.BackupSuffix)).IsFalse();
        AssertThat(File.Exists(path + AtomicFile.TempSuffix)).IsFalse();
    }
}
