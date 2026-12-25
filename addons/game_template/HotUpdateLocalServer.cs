using System.Net;
using System.Text;
using Godot;

namespace GameTemplate.EditorTools;

/// <summary>
/// 本地热更服务器（纯 .NET HttpListener，零依赖）：serve 部署产物目录（ServerOutput/），
/// /games.json /pcks/*.pck /crypto.key 直接按文件回；请求走日志回调。
/// 只绑定 127.0.0.1（本机/模拟器反向代理用），不需要管理员权限。
/// </summary>
public sealed class HotUpdateLocalServer
{
    private HttpListener? _listener;
    private string _rootDir = "";
    private Action<string>? _log;

    public int Port { get; private set; }
    public bool Running { get; private set; }

    public void Start(int port, string rootDir, Action<string>? log = null)
    {
        if (Running)
        {
            StopServer();
        }
        _rootDir = rootDir;
        _log = log;
        Port = port;

        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        try
        {
            _listener.Start();
        }
        catch (Exception e)
        {
            _log?.Invoke($"启动失败（端口 {port} 可能被占用）：{e.Message}");
            _listener = null;
            return;
        }

        Running = true;
        _log?.Invoke($"服务中：http://127.0.0.1:{port}/  ←  {rootDir}");
        _listener.BeginGetContext(OnContext, _listener);
    }

    public void StopServer()
    {
        try
        {
            _listener?.Stop();
            _listener?.Close();
        }
        catch (Exception)
        {
            // 已停止的 listener 关闭异常可忽略
        }
        _listener = null;
        if (Running)
        {
            Running = false;
            _log?.Invoke("已停止");
        }
    }

    private void OnContext(IAsyncResult ar)
    {
        if (_listener == null || !Running)
        {
            return;
        }
        HttpListenerContext? ctx = null;
        try
        {
            ctx = _listener.EndGetContext(ar);
        }
        catch (Exception)
        {
            return; // Stop 时挂起的 BeginGetContext 会抛异常，属正常
        }

        try
        {
            _listener.BeginGetContext(OnContext, _listener);
            Handle(ctx);
        }
        catch (Exception e)
        {
            _log?.Invoke($"处理异常：{e.Message}");
        }
    }

    private void Handle(HttpListenerContext ctx)
    {
        var rawPath = Uri.UnescapeDataString(ctx.Request.Url?.AbsolutePath ?? "/");
        var relative = rawPath.TrimStart('/');
        if (relative.Length == 0)
        {
            relative = "games.json";
        }

        var rootFull = Path.GetFullPath(_rootDir);
        var rootWithSep = rootFull.EndsWith(Path.DirectorySeparatorChar)
            ? rootFull
            : rootFull + Path.DirectorySeparatorChar;
        var filePath = Path.GetFullPath(Path.Combine(rootFull, relative));
        if (!filePath.Equals(rootFull, StringComparison.OrdinalIgnoreCase) &&
            !filePath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
        {
            Respond(ctx, 403, "forbidden");
            return;
        }

        if (File.Exists(filePath))
        {
            var bytes = File.ReadAllBytes(filePath);
            ctx.Response.ContentType = GuessContentType(filePath);
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.OutputStream.Close();
            _log?.Invoke($"200 {ctx.Request.HttpMethod} {rawPath}  ({bytes.Length} B)");
            return;
        }

        Respond(ctx, 404, "not found");
        _log?.Invoke($"404 {ctx.Request.HttpMethod} {rawPath}");
    }

    private static void Respond(HttpListenerContext ctx, int code, string body)
    {
        ctx.Response.StatusCode = code;
        var bytes = Encoding.UTF8.GetBytes(body);
        ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
        ctx.Response.OutputStream.Close();
    }

    private static string GuessContentType(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".json" => "application/json",
            ".key" => "application/octet-stream",
            ".pck" => "application/octet-stream",
            _ => "application/octet-stream",
        };
    }
}
