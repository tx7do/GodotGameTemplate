using System.Net;
using GdUnit4;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Pure;

[TestSuite]
public sealed class CryptoKeyFetcherTests
{
    private TestKeyServer _server = null!;

    [BeforeTest]
    public void SetUp() => _server = new TestKeyServer();

    [AfterTest]
    public void TearDown() => _server.Dispose();

    private CryptoKeySources Sources(string? registry = null, string embedded = "") =>
        new(_server.BaseUrl, registry, embedded);

    [TestCase]
    public async Task ServerKey_WinsOverOthers()
    {
        _server.SetKey("server-key");
        var key = await CryptoKeyFetcher.FetchAsync(Sources(registry: "registry-key", embedded: "embedded-key"));
        AssertThat(key).IsEqual("server-key");
    }

    [TestCase]
    public async Task RegistryKey_SecondLevel_WhenServerMisses()
    {
        var key = await CryptoKeyFetcher.FetchAsync(Sources(registry: "registry-key", embedded: "embedded-key"));
        AssertThat(key).IsEqual("registry-key");
    }

    [TestCase]
    public async Task EmbeddedKey_LastFallback()
    {
        var key = await CryptoKeyFetcher.FetchAsync(Sources(embedded: "embedded-key"));
        AssertThat(key).IsEqual("embedded-key");
    }

    [TestCase]
    public void AllMissing_ReturnsNull()
    {
        AssertThat(CryptoKeyFetcher.ResolveEmbedded(new CryptoKeySources("", null, ""))).IsNull();
        AssertThat(CryptoKeyFetcher.ResolveEmbedded(new CryptoKeySources("", "", ""))).IsNull();
    }

    [TestCase]
    public void RegistryKey_EmptyString_TreatedAsMissing()
    {
        AssertThat(CryptoKeyFetcher.ResolveEmbedded(new CryptoKeySources("", "", "embedded"))).IsEqual("embedded");
    }

    [TestCase]
    public async Task ServerDown_FallsBackToEmbedded()
    {
        var sources = new CryptoKeySources("http://127.0.0.1:9", null, "embedded-key");
        var key = await CryptoKeyFetcher.FetchAsync(sources);
        AssertThat(key).IsEqual("embedded-key");
    }

    [TestCase]
    public async Task EmptyServerBase_SkipsServerLevel()
    {
        var sources = new CryptoKeySources("", "registry-key", "embedded-key");
        var key = await CryptoKeyFetcher.FetchAsync(sources);
        AssertThat(key).IsEqual("registry-key");
    }

    /// <summary>只服务 /crypto.key 的微型服务器。</summary>
    private sealed class TestKeyServer : IDisposable
    {
        private readonly HttpListener _listener = new();
        private string? _key;
        public string BaseUrl { get; }

        public TestKeyServer()
        {
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();

            _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            _listener.Start();
            BaseUrl = $"http://127.0.0.1:{port}";
            _listener.BeginGetContext(OnContext, _listener);
        }

        public void SetKey(string key) => _key = key;

        private void OnContext(IAsyncResult ar)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = _listener.EndGetContext(ar);
            }
            catch (Exception)
            {
                return;
            }
            _ = _listener.BeginGetContext(OnContext, _listener);
            var body = _key ?? string.Empty;
            var bytes = System.Text.Encoding.UTF8.GetBytes(body);
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.OutputStream.Close();
        }

        public void Dispose()
        {
            _listener.Stop();
            _listener.Close();
        }
    }
}
