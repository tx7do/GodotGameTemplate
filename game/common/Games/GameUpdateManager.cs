using System.Security.Cryptography;
using System.Text.Json;

namespace GameTemplate.Common;

/// <summary>
/// 游戏更新管理器：事务化下载 PCK。
/// 目录布局（cache 根下）：pcks/（当前生效 + state.json）、pcks.staging/、pcks.prev/。
/// 事务协议：全部下载到 staging 并逐个 MD5 校验 → 旧当前挪 prev → staging 换名当前 → 最后写 state.json。
/// "state.json 存在 = 该条目完整可加载"；加载前以 state 里的 md5 复验磁盘文件。
/// 网络：整体超时关闭，改为「空闲超时」（连续无数据才判败，每读到数据就续命）+ 指数退避重试。
/// </summary>
public static class GameUpdateManager
{
    public const int IdleTimeoutMs = 15000;
    public const int MaxRetries = 5;

    private static string _cacheRoot = "";
    private static string _serverBase = "";

    /// <summary>当前下载进度（0..1）与目标游戏 id；UI 每帧轮询，避免跨线程触碰节点。</summary>
    public static double CurrentProgress { get; private set; }
    public static string CurrentGameId { get; private set; } = "";

    public static string PcksDir => Path.Combine(CacheRoot, "pcks");
    public static string StagingDir => Path.Combine(CacheRoot, "pcks.staging");
    public static string PrevDir => Path.Combine(CacheRoot, "pcks.prev");
    public static string StateFile => Path.Combine(PcksDir, "state.json");

    private static string CacheRoot => _cacheRoot.Length > 0 ? _cacheRoot : Paths.CacheDir;

    public static void Configure(string? cacheRoot = null, string? serverBase = null)
    {
        _cacheRoot = cacheRoot ?? "";
        _serverBase = serverBase ?? "";
    }

    // ---- 本地状态 ----

    public sealed class GameUpdateStateData
    {
        [System.Text.Json.Serialization.JsonPropertyName("games")]
        public Dictionary<string, GameLocalEntry> Games { get; set; } = new();
    }

    public sealed class GameLocalEntry
    {
        [System.Text.Json.Serialization.JsonPropertyName("version")]
        public string Version { get; set; } = "";

        [System.Text.Json.Serialization.JsonPropertyName("md5")]
        public string Md5 { get; set; } = "";
    }

    public static GameLocalEntry? GetLocalState(string gameId)
    {
        try
        {
            var json = File.ReadAllText(StateFile);
            var state = JsonSerializer.Deserialize(json, TemplateJsonContext.Default.GameUpdateStateData);
            return state?.Games.GetValueOrDefault(gameId);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>本地 PCK 是否可用（state 有记录且磁盘文件 md5 复验通过）。</summary>
    public static bool IsLocalReady(GameInfo game)
    {
        var local = GetLocalState(game.Id);
        if (local == null)
        {
            return false;
        }
        return VerifyFileMd5(game, local.Md5);
    }

    public static bool HasUpdate(GameInfo game)
    {
        var local = GetLocalState(game.Id);
        if (local == null)
        {
            return !game.IsLocal;
        }
        return VersionUtils.Compare(game.Version, local.Version) > 0;
    }

    /// <summary>大厅状态标签（本地化 key）：待下载 / 可更新 / 已就绪。本地开发模式恒「已就绪」。</summary>
    public static string StateLabelKey(GameInfo game)
    {
        if (game.IsLocal)
        {
            return "ui.hall.state_ready";
        }
        if (!IsLocalReady(game))
        {
            return "ui.hall.state_download";
        }
        return HasUpdate(game) ? "ui.hall.state_update" : "ui.hall.state_ready";
    }

    /// <summary>确保游戏 PCK 已就绪：需要且可更新则下载；返回是否就绪（本地开发模式恒 true）。</summary>
    public static async Task<bool> EnsureReadyAsync(GameInfo game, CancellationToken ct = default)
    {
        if (game.IsLocal)
        {
            return true;
        }
        if (IsLocalReady(game) && !HasUpdate(game))
        {
            return true;
        }
        return await DownloadGameAsync(game, ct);
    }

    // ---- 下载 ----

    private static readonly int[] RetryDelaysMs = [500, 1000, 2000, 4000, 8000];

    public static async Task<bool> DownloadGameAsync(GameInfo game, CancellationToken ct = default)
    {
        CurrentGameId = game.Id;
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                await DownloadOnceAsync(game, ct);
                return true;
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                if (attempt >= MaxRetries - 1)
                {
                    CurrentProgress = 0;
                    return false;
                }
                try
                {
                    await Task.Delay(RetryDelaysMs[Math.Min(attempt, RetryDelaysMs.Length - 1)], ct);
                }
                catch (OperationCanceledException)
                {
                    return false;
                }
            }
        }
    }

    private static async Task DownloadOnceAsync(GameInfo game, CancellationToken ct)
    {
        Directory.CreateDirectory(StagingDir);
        var stagingFile = Path.Combine(StagingDir, game.Id + ".pck");
        var url = $"{_serverBase}/pcks/{game.Pck}";

        await DownloadToFileAsync(url, stagingFile, game, ct);

        // 校验：MD5 必须匹配才算事务第一步完成
        var actual = ComputeMd5(stagingFile);
        if (!string.Equals(actual, game.Md5, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(stagingFile);
            throw new IOException($"md5 mismatch for {game.Id}: expect {game.Md5}, got {actual}");
        }

        // 事务换名：prev 清掉 → 当前挪 prev → staging 挪当前 → state 最后写
        Directory.CreateDirectory(PcksDir);
        var currentFile = Path.Combine(PcksDir, game.Id + ".pck");
        var prevFile = Path.Combine(PrevDir, game.Id + ".pck");
        Directory.CreateDirectory(PrevDir);
        if (File.Exists(prevFile))
        {
            File.Delete(prevFile);
        }
        if (File.Exists(currentFile))
        {
            File.Move(currentFile, prevFile, overwrite: true);
        }
        File.Move(stagingFile, currentFile, overwrite: true);

        var state = ReadStateOrEmpty();
        state.Games[game.Id] = new GameLocalEntry { Version = game.Version, Md5 = actual };
        AtomicFile.WriteAllText(StateFile, JsonSerializer.Serialize(state, TemplateJsonContext.Default.GameUpdateStateData));
        CurrentProgress = 1;
    }

    private static async Task DownloadToFileAsync(string url, string destPath, GameInfo game, CancellationToken ct)
    {
        using var resp = await SharedHttp.Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();

        await using var file = File.Create(destPath);
        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        var buffer = new byte[81920];
        long total = game.Size > 0 ? game.Size : resp.Content.Headers.ContentLength ?? 0;
        long readSoFar = 0;

        // 空闲超时：连续 IdleTimeoutMs 毫秒无数据才判败；每读到数据就续命（网络慢但活着的连接不误杀）
        using var idleCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        idleCts.CancelAfter(IdleTimeoutMs);
        while (true)
        {
            int n;
            try
            {
                n = await stream.ReadAsync(buffer, idleCts.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new IOException($"idle timeout: no data for {IdleTimeoutMs}ms from {url}");
            }
            if (n == 0)
            {
                break;
            }
            await file.WriteAsync(buffer.AsMemory(0, n), ct);
            readSoFar += n;
            CurrentProgress = total > 0 ? Math.Min(1.0, (double)readSoFar / total) : 0;
            idleCts.CancelAfter(IdleTimeoutMs);
        }
    }

    // ---- 工具 ----

    private static GameUpdateStateData ReadStateOrEmpty()
    {
        try
        {
            var json = File.ReadAllText(StateFile);
            var state = JsonSerializer.Deserialize(json, TemplateJsonContext.Default.GameUpdateStateData);
            return state ?? new GameUpdateStateData();
        }
        catch (Exception)
        {
            return new GameUpdateStateData();
        }
    }

    public static string ComputeMd5(string path)
    {
        using var md5 = MD5.Create();
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(md5.ComputeHash(stream)).ToLowerInvariant();
    }

    /// <summary>通用 MD5 复验：期望值为空恒通过；文件缺失或异常为失败。</summary>
    public static bool VerifyFileMd5(string path, string expectedMd5)
    {
        if (string.IsNullOrEmpty(expectedMd5))
        {
            return true;
        }
        if (!File.Exists(path))
        {
            return false;
        }
        try
        {
            return string.Equals(ComputeMd5(path), expectedMd5, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>按清单 md5 复验本地 PCK 文件；清单无 md5（本地模式）恒 true。</summary>
    public static bool VerifyFileMd5(GameInfo game, string expectedMd5)
    {
        if (game.IsLocal)
        {
            return true;
        }
        return VerifyFileMd5(Path.Combine(PcksDir, game.Id + ".pck"), expectedMd5);
    }

    public static void ResetForTests()
    {
        _cacheRoot = "";
        _serverBase = "";
        CurrentProgress = 0;
        CurrentGameId = "";
    }
}
