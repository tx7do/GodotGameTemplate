using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Uba;
using FileAccess = Godot.FileAccess;

namespace GameTemplate.Common;

/// <summary>UBA 配置文件模型（对应 res://game/configs/uba_config.json）。</summary>
public sealed class UbaFileConfig
{
    [JsonPropertyName("enabled")] public bool Enabled { get; set; }
    [JsonPropertyName("endpoint")] public string Endpoint { get; set; } = "";
    [JsonPropertyName("app_id")] public string AppId { get; set; } = "";
    [JsonPropertyName("app_secret")] public string AppSecret { get; set; } = "";
    [JsonPropertyName("path")] public string Path { get; set; } = "/uba/v1/report";
    [JsonPropertyName("batch_size")] public int BatchSize { get; set; } = 20;
    [JsonPropertyName("flush_interval_ms")] public int FlushIntervalMs { get; set; } = 5000;
    [JsonPropertyName("max_retries")] public int MaxRetries { get; set; } = 3;
    [JsonPropertyName("timeout_ms")] public int TimeoutMs { get; set; } = 8000;
    [JsonPropertyName("retry_base_delay_ms")] public int RetryBaseDelayMs { get; set; } = 1000;
    [JsonPropertyName("debug")] public bool Debug { get; set; }
}

/// <summary>
/// GoWind UBA 埋点门面。默认读取 res://game/configs/uba_config.json；
/// 当 enabled=false 或 endpoint/app_id/app_secret 任一为空时自动禁用（全部调用 no-op）。
/// </summary>
public static class UbaAnalytics
{
    public const string DefaultConfigPath = "res://game/configs/uba_config.json";

    private static UbaClient? _client;

    /// <summary>SDK 是否已启用并初始化完成。</summary>
    public static bool IsEnabled => _client != null;

    /// <summary>底层 UbaClient 实例（未启用时为 null）。</summary>
    public static UbaClient? Client => _client;

    /// <summary>从配置文件初始化（由 PlatformService.Init 调用）。</summary>
    public static void InitFromConfig(string configPath = DefaultConfigPath)
    {
        try
        {
            if (!FileAccess.FileExists(configPath))
            {
                GD.Print($"[UBA] disabled (config not found: {configPath})");
                return;
            }
            using var file = FileAccess.Open(configPath, FileAccess.ModeFlags.Read);
            var json = file?.GetAsText();
            if (string.IsNullOrWhiteSpace(json))
            {
                GD.Print("[UBA] disabled (empty config)");
                return;
            }
            var cfg = System.Text.Json.JsonSerializer.Deserialize<UbaFileConfig>(json);
            if (cfg == null || !cfg.Enabled ||
                string.IsNullOrWhiteSpace(cfg.Endpoint) ||
                string.IsNullOrWhiteSpace(cfg.AppId) ||
                string.IsNullOrWhiteSpace(cfg.AppSecret))
            {
                GD.Print("[UBA] disabled (unconfigured in uba_config.json)");
                return;
            }

            Init(new UbaConfig
            {
                Endpoint = cfg.Endpoint,
                AppId = cfg.AppId,
                AppSecret = cfg.AppSecret,
                Path = string.IsNullOrWhiteSpace(cfg.Path) ? "/uba/v1/report" : cfg.Path,
                BatchSize = cfg.BatchSize > 0 ? cfg.BatchSize : 20,
                FlushInterval = cfg.FlushIntervalMs > 0 ? cfg.FlushIntervalMs : 5000,
                MaxRetries = cfg.MaxRetries >= 0 ? cfg.MaxRetries : 3,
                Timeout = cfg.TimeoutMs > 0 ? cfg.TimeoutMs : 8000,
                RetryBaseDelay = cfg.RetryBaseDelayMs > 0 ? cfg.RetryBaseDelayMs : 1000,
                Debug = cfg.Debug,
            });
        }
        catch (Exception e)
        {
            GD.PushWarning($"[UBA] init skipped due to error: {e.Message}");
        }
    }

    /// <summary>手动初始化 UBA 客户端。</summary>
    public static void Init(UbaConfig config, IHttpTransport? transport = null, IContextProvider? context = null)
    {
        Dispose();
        _client = new UbaClient(config, transport, context ?? new GodotUbaContextProvider());
        GD.Print($"[UBA] initialized: endpoint={config.Endpoint} appId={config.AppId}");
    }

    public static void Track(string eventName, IReadOnlyDictionary<string, string>? props = null, TrackOptions? options = null)
    {
        if (_client == null) return;
        Dictionary<string, string>? copy = null;
        if (props != null)
        {
            copy = new Dictionary<string, string>(props.Count);
            foreach (var kv in props) copy[kv.Key] = kv.Value;
        }
        _client.Track(eventName, copy, options);
    }

    public static void TrackRisk(string eventName, RiskEvent risk, TrackOptions? options = null)
    {
        _client?.TrackRisk(eventName, risk, options);
    }

    public static void Identify(uint userId) => _client?.Identify(userId);

    public static void ResetUser() => _client?.ResetUser();

    public static void SetSuperProperties(Dictionary<string, string> props) => _client?.SetSuperProperties(props);

    public static Task<FlushResult> FlushAsync() =>
        _client != null ? _client.FlushAsync() : Task.FromResult(new FlushResult { Success = true });

    public static void Dispose()
    {
        _client?.Dispose();
        _client = null;
    }
}
