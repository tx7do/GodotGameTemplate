using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 部署配置（game/configs/hot_update_config.tres，自定义 Resource）：
/// 环境列表与当前环境、验签策略、内嵌密钥/公钥（密钥下发第三级）。
/// </summary>
public partial class HotUpdateConfig : Resource
{
    public const string ConfigPath = "res://game/configs/hot_update_config.tres";

    /// <summary>验签策略：Off 不验 / Warn 只警告 / Enforce 拒载。</summary>
    public enum SignaturePolicy { Off = 0, Warn = 1, Enforce = 2 }

    [Export] public Godot.Collections.Array<EnvironmentEntry> Environments { get; set; } = new();
    [Export] public string ActiveEnvironment { get; set; } = "dev";
    [Export] public SignaturePolicy Policy { get; set; } = SignaturePolicy.Warn;
    [Export] public string EmbeddedCryptoKey { get; set; } = "";
    [Export] public string EmbeddedPublicKey { get; set; } = "";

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
        var loaded = ResourceLoader.Load<HotUpdateConfig>(ConfigPath, cacheMode: ResourceLoader.CacheMode.Replace);
        if (loaded != null)
        {
            return loaded;
        }
        GD.PushWarning($"[HotUpdateConfig] missing or invalid: {ConfigPath}, using defaults");
        return new HotUpdateConfig();
    }

    /// <summary>切换环境并持久化回 .tres（编辑器工具与诊断台共用）。</summary>
    public void SetActiveEnvironment(string name)
    {
        ActiveEnvironment = name;
        ResourceSaver.Save(this, ConfigPath);
    }
}
