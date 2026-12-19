using GdUnit4;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Pure;

[TestSuite]
public sealed class VersionUtilsTests
{
    [TestCase]
    public void Compare_EqualVersions_ReturnsZero()
    {
        AssertThat(VersionUtils.Compare("1.2.3", "1.2.3")).IsEqual(0);
        AssertThat(VersionUtils.Compare("1.2", "1.2.0")).IsEqual(0);
        AssertThat(VersionUtils.Compare("", "")).IsEqual(0);
    }

    [TestCase]
    public void Compare_Ordering()
    {
        AssertThat(VersionUtils.Compare("1.2.3", "1.2.4")).IsLess(0);
        AssertThat(VersionUtils.Compare("1.10.0", "1.9.0")).IsGreater(0);
        AssertThat(VersionUtils.Compare("2.0.0", "1.99.99")).IsGreater(0);
    }

    [TestCase]
    public void Compare_ToleratesGarbageSegments()
    {
        // 非数字段当 0：容忍 "1.0.0-beta" 之类脏数据而不抛异常
        AssertThat(VersionUtils.Compare("1.0.0-beta", "1.0.0")).IsEqual(0);
        AssertThat(VersionUtils.Compare("abc", "1.0.0")).IsLess(0);
        AssertThat(VersionUtils.Compare(null, "0.0.0")).IsEqual(0);
    }

    [TestCase]
    public void IsBelow_Gate()
    {
        AssertThat(VersionUtils.IsBelow("1.0.0", "1.0.1")).IsTrue();
        AssertThat(VersionUtils.IsBelow("1.0.1", "1.0.1")).IsFalse();
        AssertThat(VersionUtils.IsBelow("1.0.2", "1.0.1")).IsFalse();
    }
}
