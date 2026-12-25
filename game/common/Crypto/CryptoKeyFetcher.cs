namespace GameTemplate.Common;

/// <summary>
/// 密钥三级下发的引擎无关快照：服务器地址 / 清单级密钥 / 内嵌密钥。
/// （不能直接用 HotUpdateConfig：Resource 派生类不能脱离 Godot 引擎构造，纯逻辑测试会原生崩溃）
/// </summary>
public readonly record struct CryptoKeySources(string ServerBase, string? RegistryKey, string EmbeddedKey)
{
    public static CryptoKeySources From(HotUpdateConfig config, GameRegistry? registry)
    {
        return new CryptoKeySources(config.ServerBaseUrl, registry?.CryptoKey, config.EmbeddedCryptoKey);
    }
}

/// <summary>
/// 密钥三级下发：服务器 {base}/crypto.key → 清单 crypto_key → 配置内嵌 embedded_crypto_key。
/// 前级有效则用前级；全部缺失返回 null（存档加密退化为无密钥）。
/// </summary>
public static class CryptoKeyFetcher
{
    public const string ServerKeyPath = "crypto.key";

    public static string? ResolveEmbedded(in CryptoKeySources sources)
    {
        if (!string.IsNullOrEmpty(sources.RegistryKey))
        {
            return sources.RegistryKey;
        }
        return string.IsNullOrEmpty(sources.EmbeddedKey) ? null : sources.EmbeddedKey;
    }

    /// <summary>尝试从服务器拉取密钥；失败/为空返回 null（不抛异常，密钥缺失不阻断启动）。</summary>
    public static async Task<string?> FetchFromServerAsync(
        string serverBase, HttpClient? http = null, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(serverBase))
        {
            return null;
        }
        var client = http ?? SharedHttp.Client;
        var baseUrl = serverBase.TrimEnd('/');
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using var resp = await client.GetAsync($"{baseUrl}/{ServerKeyPath}", timeoutCts.Token);
            if (!resp.IsSuccessStatusCode)
            {
                return null;
            }
            var key = (await resp.Content.ReadAsStringAsync(timeoutCts.Token)).Trim();
            return key.Length == 0 ? null : key;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>组合：服务器优先，失败回落 ResolveEmbedded。</summary>
    public static async Task<string?> FetchAsync(
        CryptoKeySources sources, HttpClient? http = null, CancellationToken ct = default)
    {
        var fromServer = await FetchFromServerAsync(sources.ServerBase, http, ct);
        return fromServer ?? ResolveEmbedded(in sources);
    }

    public static void ResetForTests() { }
}
