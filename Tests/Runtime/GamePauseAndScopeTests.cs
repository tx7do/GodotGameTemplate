using GdUnit4;
using Godot;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Runtime;

/// <summary>暂停运行时契约：树 Paused + 主总线静音联动、事件广播、幂等。</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class GamePauseTests
{
    [BeforeTest]
    public void SetUp()
    {
        GamePause.ResetForTests();
        var tree = (SceneTree)Engine.GetMainLoop();
        GamePause.Bind(tree);
    }

    [AfterTest]
    public void TearDown()
    {
        GamePause.Resume();
        GamePause.ResetForTests();
    }

    [TestCase]
    public void Pause_SetsTreePaused_AndMutesMaster()
    {
        var paused = false;
        var resumed = false;
        GamePause.Paused += () => paused = true;
        GamePause.Resumed += () => resumed = true;

        GamePause.Pause();
        AssertThat(GamePause.IsPaused).IsTrue();
        AssertThat(((SceneTree)Engine.GetMainLoop()).Paused).IsTrue();
        var master = AudioServer.GetBusIndex("Master");
        AssertThat(AudioServer.IsBusMute(master)).IsTrue();

        GamePause.Resume();
        AssertThat(GamePause.IsPaused).IsFalse();
        AssertThat(((SceneTree)Engine.GetMainLoop()).Paused).IsFalse();
        AssertThat(AudioServer.IsBusMute(master)).IsFalse();

        AssertThat(paused).IsTrue();
        AssertThat(resumed).IsTrue();
    }

    [TestCase]
    public void Pause_Twice_Idempotent()
    {
        var count = 0;
        GamePause.Paused += () => count++;
        GamePause.Pause();
        GamePause.Pause();
        AssertThat(count).IsEqual(1);
    }

    [TestCase]
    public void Toggle_FlipsState()
    {
        GamePause.Toggle();
        AssertThat(GamePause.IsPaused).IsTrue();
        GamePause.Toggle();
        AssertThat(GamePause.IsPaused).IsFalse();
    }
}

/// <summary>清场作用域运行时契约：先逆序回调、再统一 QueueFree、异常回调不阻断。</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class GameScopeTests
{
    [BeforeTest]
    public void SetUp() => GameScope.ResetForTests();

    [AfterTest]
    public void TearDown() => GameScope.ResetForTests();

    [TestCase]
    public void DisposeAll_FreesTrackedNodes_AndRunsDisposersInReverse()
    {
        var order = new List<string>();
        var node = new Node { Name = "ScopeVictim" };
        var tree = (SceneTree)Engine.GetMainLoop();
        tree.Root.AddChild(node);
        GameScope.Track(node);

        GameScope.OnDispose(() => order.Add("first"));
        GameScope.OnDispose(() => order.Add("second"));

        GameScope.DisposeAll();
        AssertThat(order).ContainsExactly("second", "first"); // 逆序
        AssertThat(node.IsQueuedForDeletion()).IsTrue(); // QueueFree() 在帧末释放
        AssertThat(GameScope.TrackedCount).IsEqual(0);
        AssertThat(GameScope.DisposerCount).IsEqual(0);
    }

    [TestCase]
    public void ThrowingDisposer_DoesNotBlockOthers()
    {
        var ran = false;
        GameScope.OnDispose(() => throw new InvalidOperationException("boom"));
        GameScope.OnDispose(() => ran = true);
        GameScope.DisposeAll();
        AssertThat(ran).IsTrue();
    }

    [TestCase]
    public void Untrack_NodeIsNotFreed()
    {
        var node = new Node();
        var tree = (SceneTree)Engine.GetMainLoop();
        tree.Root.AddChild(node);
        GameScope.Track(node);
        GameScope.Untrack(node);
        GameScope.DisposeAll();
        AssertThat(GodotObject.IsInstanceValid(node)).IsTrue();
        node.QueueFree();
    }

    [TestCase]
    public void FreedNode_Track_NoOp()
    {
        var node = new Node();
        node.QueueFree();
        GameScope.Track(node); // 已释放节点登记无害
        GameScope.DisposeAll();
        AssertThat(GameScope.TrackedCount).IsEqual(0);
    }
}
