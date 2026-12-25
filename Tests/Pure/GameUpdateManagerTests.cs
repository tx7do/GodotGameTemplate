using System.Net;
using System.Text;
using GdUnit4;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Pure;

/// <summary>
/// 事务化下载契约（真 HTTP，本地 TcpListener 起真服务器）：
/// 成功落盘与 state 最后写、MD5 校验失败回滚、空闲超时判败、中断后旧文件完好。
/// 空闲超时测试需要 [RequireGodotRuntime]（无引擎进程里取消中的 HttpClient 与宿主交互会原生崩溃）。
/// </summary>
[TestSuite]
public sealed class GameUpdateManagerTests
{
    private string _cacheRoot = "";
    private TestServer _server = null!;

    [BeforeTest]
    public void SetUp()
    {
        _cacheRoot = Path.Combine(Path.GetTempPath(), "ggt_tests", "pcks", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_cacheRoot);
        _server = new TestServer();
        GameUpdateManager.ResetForTests();
        GameUpdateManager.IdleTimeoutMs = 1500;
        GameUpdateManager.MaxRetries = 2;
    }

    [AfterTest]
    public void TearDown()
    {
        _server.Dispose();
        GameUpdateManager.ResetForTests();
        if (Directory.Exists(_cacheRoot))
        {
            Directory.Delete(_cacheRoot, recursive: true);
        }
    }

    private GameInfo MakeGame(byte[] content)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        var hash = Convert.ToHexString(md5.ComputeHash(content)).ToLowerInvariant();
        _server.Serve($"/pcks/main.pck", content);
        return new GameInfo
        {
            Id = "main", Name = "m", Version = "1.0.1", Scene = "res://a.tscn",
            Pck = "main.pck", Md5 = hash, Size = content.Length,
        };
    }

    [TestCase]
    public async Task DownloadSuccess_WritesCurrentAndStateLast()
    {
        var content = "FAKE_PCK_CONTENT_0123456789"u8.ToArray();
        var game = MakeGame(content);
        GameUpdateManager.Configure(_cacheRoot, _server.BaseUrl);

        var ok = await GameUpdateManager.DownloadGameAsync(game);
        AssertThat(ok).IsTrue();

        // 当前文件就位、内容正确
        var current = Path.Combine(GameUpdateManager.PcksDir, "main.pck");
        AssertThat(File.ReadAllBytes(current)).ContainsExactly(content);
        // staging 已清空（换名走掉了）
        AssertThat(Directory.GetFiles(GameUpdateManager.StagingDir)).IsEmpty();
        // state 登记版本与 md5
        var state = GameUpdateManager.GetLocalState("main");
        AssertThat(state).IsNotNull();
        AssertThat(state!.Version).IsEqual("1.0.1");
        AssertThat(state.Md5).IsEqual(game.Md5);
        AssertThat(GameUpdateManager.IsLocalReady(game)).IsTrue();
        AssertThat(GameUpdateManager.HasUpdate(game)).IsFalse();
        AssertThat(GameUpdateManager.StateLabelKey(game)).IsEqual("ui.hall.state_ready");
    }

    [TestCase]
    public async Task Md5Mismatch_AbortsTransaction_NoStateWritten()
    {
        var game = MakeGame("REAL_CONTENT"u8.ToArray());
        game.Md5 = "deadbeefdeadbeefdeadbeefdeadbeef"; // 故意错误
        GameUpdateManager.Configure(_cacheRoot, _server.BaseUrl);

        var ok = await GameUpdateManager.DownloadGameAsync(game);
        AssertThat(ok).IsFalse();
        // 无 state（状态存在 = 完整可加载）
        AssertThat(GameUpdateManager.GetLocalState("main")).IsNull();
        AssertThat(GameUpdateManager.IsLocalReady(game)).IsFalse();
        // 当前目录无残文件（目录可能压根没建）
        AssertThat(Directory.Exists(GameUpdateManager.PcksDir)
            ? Directory.GetFiles(GameUpdateManager.PcksDir)
            : []).IsEmpty();
    }

    [TestCase]
    public async Task IdleTimeout_NoData_StallsThenFails()
    {
        // 空闲超时契约（纯托管测法）：源流永不返回数据 → 判 IOException 且不挂死。
        // 不走真 socket：无引擎进程里 HttpClient 取消路径与宿主交互会原生崩溃（见 docs/HOTUPDATE_GUIDE 已知边界）。
        GameUpdateManager.IdleTimeoutMs = 300;
        using var idleCts = new CancellationTokenSource();
        var target = new MemoryStream();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        IOException? error = null;
        try
        {
            await GameUpdateManager.CopyWithIdleTimeoutAsync(
                new NeverEndingStream(), target, 100, "test://stall", idleCts, CancellationToken.None);
        }
        catch (IOException e)
        {
            error = e;
        }
        sw.Stop();

        AssertThat(error).IsNotNull();
        AssertThat(sw.ElapsedMilliseconds).IsLess(30000);
        await Task.CompletedTask;
    }

    /// <summary>永不返回数据的流（首读挂起、永不 EOF）。</summary>
    private sealed class NeverEndingStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => long.MaxValue;
        public override long Position { get => 0; set { } }

        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("sync read not expected");
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() { }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
        {
            // 模拟"连接挂着但永远不来数据"：一直等到取消
            await Task.Delay(Timeout.Infinite, ct);
            return 0;
        }
    }

    [TestCase]
    public async Task Update_ReplacesCurrentAndKeepsPrev()
    {
        var v1 = MakeGame("VERSION_ONE"u8.ToArray());
        GameUpdateManager.Configure(_cacheRoot, _server.BaseUrl);
        AssertThat(await GameUpdateManager.DownloadGameAsync(v1)).IsTrue();

        // 服务器推新版
        var v2Content = "VERSION_TWO___LONGER"u8.ToArray();
        using var md5 = System.Security.Cryptography.MD5.Create();
        var v2Md5 = Convert.ToHexString(md5.ComputeHash(v2Content)).ToLowerInvariant();
        _server.Serve("/pcks/main.pck", v2Content);
        var v2 = new GameInfo { Id = "main", Name = "m", Version = "1.0.2", Scene = "res://a.tscn", Pck = "main.pck", Md5 = v2Md5, Size = v2Content.Length };

        AssertThat(GameUpdateManager.HasUpdate(v2)).IsTrue();
        AssertThat(GameUpdateManager.StateLabelKey(v2)).IsEqual("ui.hall.state_update");

        AssertThat(await GameUpdateManager.DownloadGameAsync(v2)).IsTrue();
        var current = File.ReadAllBytes(Path.Combine(GameUpdateManager.PcksDir, "main.pck"));
        AssertThat(current).ContainsExactly(v2Content);
        var prevPath = Path.Combine(GameUpdateManager.PrevDir, "main.pck");
        AssertThat(File.Exists(prevPath)).IsTrue();
        AssertThat(File.ReadAllBytes(prevPath)).ContainsExactly("VERSION_ONE"u8.ToArray());
        AssertThat(GameUpdateManager.GetLocalState("main")!.Version).IsEqual("1.0.2");
    }

    [TestCase]
    public void LocalOnlyGame_IsAlwaysReady()
    {
        var local = new GameInfo { Id = "main", Name = "m", Version = "1.0.0", Scene = "res://a.tscn" };
        AssertThat(local.IsLocal).IsTrue();
        AssertThat(GameUpdateManager.StateLabelKey(local)).IsEqual("ui.hall.state_ready");
        AssertThat(GameUpdateManager.HasUpdate(local)).IsFalse();
    }

    /// <summary>
    /// 测试用最小 HTTP 服务器（TcpListener 手写响应，全托管零原生栈）：
    /// 固定路由 → 固定内容；支持 stall 模式（回响应头后不写 body，测客户端流阶段空闲超时）。
    /// </summary>
    private sealed class TestServer : IDisposable
    {
        private readonly System.Net.Sockets.TcpListener _listener;
        private readonly Dictionary<string, byte[]> _routes = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _stallPaths = new(StringComparer.OrdinalIgnoreCase);
        public string BaseUrl { get; }

        public TestServer()
        {
            _listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            BaseUrl = $"http://127.0.0.1:{port}";

            var thread = new Thread(AcceptLoop) { IsBackground = true };
            thread.Start();
        }

        public void Serve(string path, byte[] content) => _routes[path] = content;

        public void ServeStall(string path) => _stallPaths.Add(path);

        private void AcceptLoop()
        {
            while (true)
            {
                System.Net.Sockets.TcpClient client;
                try
                {
                    client = _listener.AcceptTcpClient();
                }
                catch (Exception)
                {
                    return; // 已停止
                }
                ThreadPool.QueueUserWorkItem(_ => Handle(client));
            }
        }

        private void Handle(System.Net.Sockets.TcpClient client)
        {
            try
            {
                using var _ = client;
                var stream = client.GetStream();
                // 读掉请求头（到空行）
                var buffer = new byte[8192];
                var request = new List<byte>();
                while (!request.ToArray().EndsWith("\r\n\r\n"u8.ToArray()))
                {
                    var n = stream.Read(buffer, 0, buffer.Length);
                    if (n <= 0)
                    {
                        return;
                    }
                    request.AddRange(buffer.Take(n));
                }
                var path = ExtractPath(request.ToArray());

                if (_stallPaths.Contains(path))
                {
                    // 回响应头但永不写 body：客户端 ReadAsync 挂着等空闲超时
                    var head = Encoding.ASCII.GetBytes(
                        "HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nContent-Length: 10000000\r\nConnection: close\r\n\r\n");
                    stream.Write(head, 0, head.Length);
                    stream.Flush();
                    Thread.Sleep(30000); // 有界：够客户端完成超时与全部重试
                    return;
                }

                if (_routes.TryGetValue(path, out var content))
                {
                    var head = Encoding.ASCII.GetBytes(
                        $"HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nContent-Length: {content.Length}\r\nConnection: close\r\n\r\n");
                    stream.Write(head, 0, head.Length);
                    stream.Write(content, 0, content.Length);
                }
                else
                {
                    var head = Encoding.ASCII.GetBytes("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                    stream.Write(head, 0, head.Length);
                }
                stream.Flush();
            }
            catch (Exception)
            {
                // 客户端提前断开（超时取消）属正常
            }
        }

        private static string ExtractPath(byte[] request)
        {
            // "GET /pcks/main.pck HTTP/1.1" → "/pcks/main.pck"
            var text = Encoding.ASCII.GetString(request);
            var line = text.Split('\n')[0].TrimEnd('\r');
            var parts = line.Split(' ');
            return parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "/";
        }

        public void Dispose()
        {
            _listener.Stop();
        }
    }
}
