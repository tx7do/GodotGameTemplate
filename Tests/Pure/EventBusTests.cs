using GdUnit4;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Pure;

[TestSuite]
public sealed class EventBusTests
{
    public readonly record struct ScoreChanged(int NewScore);

    [BeforeTest]
    public void SetUp() => EventBus.ResetForTests();

    [AfterTest]
    public void TearDown() => EventBus.ResetForTests();

    [TestCase]
    public void Subscribe_Publish_Receives()
    {
        var received = new List<int>();
        EventBus.Subscribe<ScoreChanged>(e => received.Add(e.NewScore));
        EventBus.Publish(new ScoreChanged(7));
        EventBus.Publish(new ScoreChanged(9));
        AssertThat(received).ContainsExactly(7, 9);
    }

    [TestCase]
    public void Unsubscribe_StopsReceiving()
    {
        var received = new List<int>();
        Action<ScoreChanged> handler = e => received.Add(e.NewScore);
        EventBus.Subscribe(handler);
        EventBus.Unsubscribe(handler);
        EventBus.Publish(new ScoreChanged(1));
        AssertThat(received).IsEmpty();
    }

    [TestCase]
    public void Publish_WhileHandling_AllowsResubscribe_NextRound()
    {
        // 快照遍历：处理中新增的订阅本轮不触发、下轮触发
        var gotTwo = false;
        void First(ScoreChanged _)
        {
            EventBus.Subscribe<ScoreChanged>(Second);
        }
        void Second(ScoreChanged e) => gotTwo = e.NewScore == 1;

        EventBus.Subscribe<ScoreChanged>(First);
        EventBus.Publish(new ScoreChanged(1));
        AssertThat(gotTwo).IsFalse();
        EventBus.Publish(new ScoreChanged(1));
        AssertThat(gotTwo).IsTrue();
    }

    [TestCase]
    public void Count_And_Clear()
    {
        Action<ScoreChanged> same = _ => { };
        EventBus.Subscribe(same);
        EventBus.Subscribe(same);
        AssertThat(EventBus.Count<ScoreChanged>()).IsEqual(1); // 同一委托去重

        EventBus.Subscribe<ScoreChanged>(_ => { }); // 不同委托各算一个
        AssertThat(EventBus.Count<ScoreChanged>()).IsEqual(2);

        EventBus.Clear();
        AssertThat(EventBus.Count<ScoreChanged>()).IsEqual(0);
    }

    [TestCase]
    public void Publish_NoSubscribers_NoThrow()
    {
        EventBus.Publish(new ScoreChanged(1));
        AssertThat(EventBus.Count<ScoreChanged>()).IsEqual(0);
    }
}
