using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameTemplate.Common;

/// <summary>
/// 游戏清单（games.json）模型。三份角色：
///   定义     game/configs/games.json        开发者手写，兼做离线兜底（无 md5 字段 = 本地开发模式）
///   服务器版 ServerOutput/games.json        deploy 工具生成：+version/minAppVersion/cryptoKey/signature 等
///   内置版   打包时拷入 res://（gitignore）  远程不可达时兜底
/// 字段命名 snake_case（JsonPropertyName），与部署工具和手写习惯一致。
/// </summary>
public sealed class GameRegistry
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    /// <summary>最低 App 版本门禁（空 = 不启用）。</summary>
    [JsonPropertyName("min_app_version")]
    public string MinAppVersion { get; set; } = "";

    [JsonPropertyName("maintenance")]
    public bool Maintenance { get; set; }

    /// <summary>清单级密钥（密钥下发第二级）。</summary>
    [JsonPropertyName("crypto_key")]
    public string? CryptoKey { get; set; }

    /// <summary>清单签名（对去掉本字段的 payload 做 RSA-SHA256）。</summary>
    [JsonPropertyName("signature")]
    public string? Signature { get; set; }

    /// <summary>强更跳转地址（minAppVersion 门禁触发时打开）。</summary>
    [JsonPropertyName("app_update_url")]
    public string? AppUpdateUrl { get; set; }

    [JsonPropertyName("games")]
    public List<GameInfo> Games { get; set; } = new();

    // ---- 解析 ----

    public static GameRegistry? Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, TemplateJsonContext.Default.GameRegistry);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public GameInfo? Find(string gameId) => Games.FirstOrDefault(g => g.Id == gameId);

    /// <summary>是否纯本地开发模式：所有条目都没有 md5（无远程更新语义，场景直接本地加载）。</summary>
    public bool IsLocalDefinition => Games.Count > 0 && Games.All(g => string.IsNullOrEmpty(g.Md5));
}

public sealed class GameInfo
{
    /// <summary>游戏 id = game/games/&lt;id&gt;/ 目录名，也是 PCK 文件名（&lt;id&gt;.pck）。</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    /// <summary>每游戏版本：PCK 内容有变即变。</summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    /// <summary>入口场景 res:// 路径（约定 game/games/&lt;id&gt;/scenes/game.tscn）。</summary>
    [JsonPropertyName("scene")]
    public string Scene { get; set; } = "";

    /// <summary>服务器上的 PCK 文件名（空 = 本地开发模式）。</summary>
    [JsonPropertyName("pck")]
    public string Pck { get; set; } = "";

    /// <summary>PCK 的 MD5（小写 hex；空 = 本地开发模式）。</summary>
    [JsonPropertyName("md5")]
    public string Md5 { get; set; } = "";

    /// <summary>PCK 字节数（下载进度用）。</summary>
    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonIgnore]
    public bool IsLocal => string.IsNullOrEmpty(Md5);
}
