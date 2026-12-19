namespace GameTemplate.Common;

/// <summary>
/// 类型安全事件总线：Subscribe/Publish 按事件类型分发。
/// 快照遍历——订阅者在处理中增删订阅不影响本轮。约定单线程（主线程）使用。
/// </summary>
public static class EventBus
{
    private static readonly Dictionary<Type, List<Delegate>> Subscribers = new();

    public static void Subscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!Subscribers.TryGetValue(typeof(T), out var list))
        {
            list = new List<Delegate>();
            Subscribers[typeof(T)] = list;
        }
        if (!list.Contains(handler))
        {
            list.Add(handler);
        }
    }

    public static void Unsubscribe<T>(Action<T> handler)
    {
        if (Subscribers.TryGetValue(typeof(T), out var list))
        {
            list.Remove(handler);
            if (list.Count == 0)
            {
                Subscribers.Remove(typeof(T));
            }
        }
    }

    public static void Publish<T>(T evt)
    {
        if (!Subscribers.TryGetValue(typeof(T), out var list))
        {
            return;
        }

        // 快照遍历：处理中新的订阅/退订只影响下一轮
        var snapshot = list.ToArray();
        foreach (var d in snapshot)
        {
            ((Action<T>)d)(evt);
        }
    }

    public static int Count<T>()
    {
        return Subscribers.TryGetValue(typeof(T), out var list) ? list.Count : 0;
    }

    public static void Clear() => Subscribers.Clear();

    public static void ResetForTests() => Clear();
}
