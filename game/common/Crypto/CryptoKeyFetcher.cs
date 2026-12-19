namespace GameTemplate.Common;

/// <summary>
/// 密钥三级下发：服务器 {base}/crypto.key → 清单 crypto_key → 配置内嵌 embedded_crypto_key。
/// 前级有效则用前级；全部缺失返回 null（存档加密退化为无密钥）。
/// </summary>
public static class CryptoKeyFetcher
{
    public const string ServerKeyPath = "crypto.key";

    public static string? ResolveEmbedded(HotUpdateConfig config, GameRegistry? registry)
    {
        if (!string.IsNullOrEmpty(registry?.CryptoKey))
        {
            return registry.CryptoKey;
        }
        return string.IsNullOrEmpty(config.EmbeddedCryptoKey) ? null : config.EmbeddedCryptoKey;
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
        try
        {
            using var resp = await client.GetAsync($"{serverBase}/{ServerKeyPath}", ct);
            if (!resp.IsSuccessStatusCode)
            {
                return null;
            }
            var key = (await resp.Content.ReadAsStringAsync(ct)).Trim();
            return key.Length == 0 ? null : key;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>组合：服务器优先，失败回落 ResolveEmbedded。</summary>
    public static async Task<string?> FetchAsync(
        HotUpdateConfig config, GameRegistry? registry, HttpClient? http = null, CancellationToken ct = default)
    {
        var fromServer = await FetchFromServerAsync(config.ServerBaseUrl, http, ct);
        return fromServer ?? ResolveEmbedded(config, registry);
    }

    public static void ResetForTests() { }
}
