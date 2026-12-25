using Godot;
using Uba;
using FileAccess = Godot.FileAccess;

namespace GameTemplate.Common;

/// <summary>
/// Godot 4 上下文提供者：持久化 deviceId 到 user://uba_device_id，采集平台与客户端信息。
/// </summary>
public sealed class GodotUbaContextProvider : IContextProvider
{
    private const string DeviceIdPath = "user://uba_device_id";
    private readonly string _deviceId;
    private readonly string _sessionId;
    private readonly string _platform;

    public GodotUbaContextProvider()
    {
        _deviceId = LoadOrCreateDeviceId();
        _sessionId = Guid.NewGuid().ToString("D");
        _platform = DetectPlatform();
    }

    public string GetDeviceId() => _deviceId;

    public string GetSessionId() => _sessionId;

    public string GetPlatform() => _platform;

    public ClientInfo GetClientInfo()
    {
        var info = Engine.GetVersionInfo();
        var godotVer = info.TryGetValue("string", out var v) ? v.AsString() : "4";
        return new ClientInfo
        {
            UserAgent = $"Godot/{godotVer} ({OS.GetName()} {OS.GetVersion()})",
        };
    }

    private static string LoadOrCreateDeviceId()
    {
        try
        {
            if (FileAccess.FileExists(DeviceIdPath))
            {
                using var read = FileAccess.Open(DeviceIdPath, FileAccess.ModeFlags.Read);
                var existing = read?.GetAsText().Trim();
                if (!string.IsNullOrEmpty(existing))
                {
                    return existing;
                }
            }
        }
        catch
        {
            // Ignore read errors and generate a fresh deviceId.
        }

        var id = Guid.NewGuid().ToString("D");
        try
        {
            using var write = FileAccess.Open(DeviceIdPath, FileAccess.ModeFlags.Write);
            write?.StoreString(id);
        }
        catch
        {
            // Ignore persistence errors (e.g. read-only test environment).
        }
        return id;
    }

    private static string DetectPlatform()
    {
        var os = OS.GetName().ToLowerInvariant();
        if (os.Contains("android")) return "android";
        if (os.Contains("ios")) return "ios";
        if (os.Contains("windows")) return "windows";
        if (os.Contains("macos") || os.Contains("osx")) return "macos";
        if (os.Contains("linux")) return "linux";
        if (os.Contains("web")) return "webgl";
        return "godot";
    }
}
