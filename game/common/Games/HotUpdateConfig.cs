using System.Text.Json;
using FileAccess = Godot.FileAccess;
using System.Text.Json.Serialization;
using Godot;

namespace GameTemplate.Common;

/// <summary>环境条目：一个名字对应一个服务器根地址。</summary>
public sealed class EnvironmentEntry
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("base_url")]
    public string BaseUrl { get; set; } = "";
}

/// <summary>
/// 部署配置（game/configs/hot_update_config.json，纯 POCO + STJ 源生成）。
/// 特意不用 .tres/Resource：C# script-backed Resource 在 headless 编辑器导入会段错误，
/// 且 Resource 派生类不能脱离 Godot 引擎构造（纯逻辑测试无法触碰）。
/// 编辑器内写回走 FileAccess（开发态可写），运行时只读。
/// </summary>
public sealed class HotUpdateConfig
{
    public const string ConfigPath = "res://game/configs/hot_update_config.json";

    /// <summary>验签策略：Off 不验 / Warn 只警告 / Enforce 拒载。</summary>
    [JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<SignaturePolicy>))]
    public enum SignaturePolicy { Off = 0, Warn = 1, Enforce = 2 }

    [JsonPropertyName("environments")]
    public List<EnvironmentEntry> Environments { get; set; } = [];

    [JsonPropertyName("active_environment")]
    public string ActiveEnvironment { get; set; } = "dev";

    [JsonPropertyName("policy")]
    public SignaturePolicy Policy { get; set; } = SignaturePolicy.Warn;

    /// <summary>密钥下发第三级：内嵌密钥（空 = 无）。</summary>
    [JsonPropertyName("embedded_crypto_key")]
    public string EmbeddedCryptoKey { get; set; } = "";

    /// <summary>清单验签公钥（PEM，随包分发）。</summary>
    [JsonPropertyName("embedded_public_key")]
    public string EmbeddedPublicKey { get; set; } = "";


    /// <summary>当前环境的服务器根地址（清单与 PCK 都从这里拼 URL）。</summary>
    public string ServerBaseUrl
    {
        get
        {
            foreach (var env in Environments)
            {
                if (env.Name == ActiveEnvironment)
                {
                    return env.BaseUrl.TrimEnd('/');
                }
            }
            return "";
        }
    }

    public static HotUpdateConfig Load()
    {
        try
        {
            using var file = FileAccess.Open(ConfigPath, FileAccess.ModeFlags.Read);
            var json = file?.GetAsText();
            if (!string.IsNullOrEmpty(json))
            {
                var config = JsonSerializer.Deserialize(json, TemplateJsonContext.Default.HotUpdateConfig);
                if (config != null)
                {
                    return config;
                }
            }
        }
        catch (Exception e)
        {
            GD.PushWarning($"[HotUpdateConfig] load failed: {e.Message}");
        }
        GD.PushWarning($"[HotUpdateConfig] missing or invalid: {ConfigPath}, using defaults");
        return new HotUpdateConfig();
    }

    /// <summary>切换环境并持久化回 JSON（编辑器工具与诊断台共用；运行时不调用）。</summary>
    public void SetActiveEnvironment(string name)
    {
        ActiveEnvironment = name;
        var dir = ConfigPath[..ConfigPath.LastIndexOf('/')];
        DirAccess.MakeDirRecursiveAbsolute(dir);
        using var file = FileAccess.Open(ConfigPath, FileAccess.ModeFlags.Write);
        file?.StoreString(JsonSerializer.Serialize(this, TemplateJsonContext.Default.HotUpdateConfig));
    }

    /// <summary>编辑器工具写回公钥（签名工具共用）。</summary>
    public void Save()
    {
        var dir = ConfigPath[..ConfigPath.LastIndexOf('/')];
        DirAccess.MakeDirRecursiveAbsolute(dir);
        using var file = FileAccess.Open(ConfigPath, FileAccess.ModeFlags.Write);
        file?.StoreString(JsonSerializer.Serialize(this, TemplateJsonContext.Default.HotUpdateConfig));
    }
}
