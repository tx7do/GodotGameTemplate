namespace GameTemplate.Common;

/// <summary>共享 HttpClient：整体超时关闭（由空闲超时与重试机制接管），进程内复用连接池。</summary>
public static class SharedHttp
{
    public static HttpClient Client { get; } = new()
    {
        Timeout = Timeout.InfiniteTimeSpan,
        DefaultRequestHeaders = { { "User-Agent", "GodotGameTemplate" } },
    };
}
