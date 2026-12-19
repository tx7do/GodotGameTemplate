using Godot;
using GameTemplate.Common;
using FileAccess = Godot.FileAccess;

namespace GameTemplate.EditorTools;

/// <summary>
/// 热更诊断台：四分区体检——环境 / 清单 / 本地缓存 / 上线预检。
/// 结果分级 Ok / Info / Warn / Error，Warn 以上带修复建议。
/// </summary>
[Tool]
public sealed partial class DoctorWindow : Window
{
    private enum Status { Ok, Info, Warn, Error }

    private VBoxContainer _list = null!;
    private Label _summary = null!;

    public DoctorWindow()
    {
        Title = "热更诊断台";
    }

    public override void _Ready()
    {
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 12);
        margin.AddThemeConstantOverride("margin_right", 12);
        margin.AddThemeConstantOverride("margin_top", 12);
        margin.AddThemeConstantOverride("margin_bottom", 12);
        AddChild(margin);

        var vbox = UiBuilder.CreateVBox(margin, 8);

        var top = UiBuilder.CreateHBox(vbox, 8);
        _summary = UiBuilder.CreateLabel(top, "", 16);
        _summary.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        var refresh = UiBuilder.CreateButton(top, "重新检查", 15, RunChecks);

        var scroll = new ScrollContainer();
        scroll.SizeFlagsVertical = Control.SizeFlags.Expand;
        scroll.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        vbox.AddChild(scroll);
        _list = UiBuilder.CreateVBox(scroll, 4);
        _list.SizeFlagsHorizontal = Control.SizeFlags.Expand;

        _ = refresh;
        RunChecks();
    }

    private void RunChecks()
    {
        foreach (var child in _list.GetChildren())
        {
            child.QueueFree();
        }

        CheckEnvironment();
        CheckRegistry();
        CheckLocalCache();
        CheckLaunchReadiness();

        var errors = 0;
        var warns = 0;
        foreach (var child in _list.GetChildren())
        {
            if (child.GetMeta("status").AsString() == nameof(Status.Error))
            {
                errors++;
            }
            else if (child.GetMeta("status").AsString() == nameof(Status.Warn))
            {
                warns++;
            }
        }
        _summary.Text = errors > 0 ? $"发现 {errors} 个错误，{warns} 个警告" : warns > 0 ? $"{warns} 个警告，无错误" : "全部正常";
    }

    private void AddRow(Status status, string title, string detail)
    {
        var color = status switch
        {
            Status.Ok => new Color(0.5f, 0.9f, 0.5f),
            Status.Info => UiBuilder.TextMuted,
            Status.Warn => new Color(0.95f, 0.8f, 0.3f),
            _ => new Color(0.95f, 0.4f, 0.4f),
        };

        var row = UiBuilder.CreateVBox(_list, 2);
        var head = UiBuilder.CreateHBox(row, 8);
        var badge = UiBuilder.CreateLabel(head, $"[{status.ToString().ToUpper()}]", 13, color);
        UiBuilder.CreateLabel(head, title, 14);
        if (!string.IsNullOrEmpty(detail))
        {
            var detailLabel = UiBuilder.CreateLabel(row, detail, 12, UiBuilder.TextMuted, autowrap: true);
            detailLabel.CustomMinimumSize = new Vector2(660, 0);
        }
        row.SetMeta("status", status.ToString());
        _ = badge;
    }

    // ---- 分区一：环境 ----

    private void CheckEnvironment()
    {
        var v = Engine.GetVersionInfo();
        AddRow(Status.Ok, $"Godot {v["major"]}.{v["minor"]}.{v["patch"]} {v["status"]}",
            $"Mono={FeatureFlags.HasDotnet()}");

        HotUpdateConfig config;
        try
        {
            config = HotUpdateConfig.Load();
        }
        catch (Exception e)
        {
            AddRow(Status.Error, "部署配置加载失败", $"{HotUpdateConfig.ConfigPath} 无法加载：{e.Message}。修复：检查 .tres 文件是否损坏。");
            return;
        }

        AddRow(config.Environments.Count > 0 ? Status.Ok : Status.Warn,
            $"配置环境 {config.Environments.Count} 个，当前 [{config.ActiveEnvironment}]",
            config.Environments.Count == 0
                ? "没有配置环境。修复：编辑 hot_update_config.tres 添加 dev/prod 环境条目。"
                : $"当前环境服务器：{config.ServerBaseUrl}");

        if (config.Environments.Count > 0 && config.ServerBaseUrl.Length == 0)
        {
            AddRow(Status.Warn, $"当前环境 [{config.ActiveEnvironment}] 的服务器地址为空",
                "远程清单与 PCK 都会不可达（只能本地开发模式运行）。修复：编辑配置填写 BaseUrl。");
        }
    }

    // ---- 分区二：清单 ----

    private void CheckRegistry()
    {
        var definition = GameRegistry.Parse(ReadRes("res://game/configs/games.json") ?? "");
        if (definition == null)
        {
            AddRow(Status.Error, "清单定义解析失败",
                "res://game/configs/games.json 不是合法清单 JSON。修复：核对格式（games 数组，id/name/version/scene）。");
            return;
        }

        foreach (var game in definition.Games)
        {
            var sceneOk = !string.IsNullOrEmpty(game.Scene)
                && (ResourceLoader.Exists(game.Scene) || FileAccess.FileExists(game.Scene));
            AddRow(sceneOk ? Status.Ok : Status.Error,
                $"[{game.Id}] {game.Name}@{game.Version}",
                sceneOk ? $"入口场景 {game.Scene} 存在（本地开发模式：{game.IsLocal}）"
                    : $"入口场景不存在：{game.Scene}。修复：核对 scenes/ 目录与清单 scene 字段。");
        }

        // 内置兜底（deploy 产物，存在才检查）
        var builtin = ReadRes("res://game/configs/games.builtin.json");
        if (builtin != null)
        {
            var parsed = GameRegistry.Parse(builtin);
            AddRow(parsed != null ? Status.Ok : Status.Error,
                "内置兜底清单存在", parsed == null
                    ? "games.builtin.json 损坏。修复：重新跑 tools/deploy.py。"
                    : $"version={parsed.Version}，games={parsed.Games.Count}，minAppVersion={parsed.MinAppVersion}");
        }
        else
        {
            AddRow(Status.Info, "内置兜底清单不存在（games.builtin.json）",
                "远程不可达且无兜底时会退回本地定义（仅本地开发模式）。修复：跑 tools/deploy.py 生成。");
        }

        // 服务器清单（部署产物目录）
        var serverPath = ProjectSettings.GlobalizePath("res://ServerOutput/games.json");
        if (File.Exists(serverPath))
        {
            var parsed = GameRegistry.Parse(File.ReadAllText(serverPath));
            if (parsed == null)
            {
                AddRow(Status.Error, "ServerOutput/games.json 解析失败", "重新跑 tools/deploy.py。");
            }
            else
            {
                var missing = parsed.Games.Count(g => g.IsLocal || g.Pck.Length == 0);
                AddRow(missing == 0 ? Status.Ok : Status.Warn,
                    $"服务器清单 version={parsed.Version}",
                    missing == 0
                        ? $"签名={(!string.IsNullOrEmpty(parsed.Signature) ? "有" : "无")}，minAppVersion={parsed.MinAppVersion}，maintenance={parsed.Maintenance}"
                        : $"{missing} 个游戏缺少 pck/md5（PCK 未导出或未部署）。修复：先导出 PCK 再跑 deploy。");
            }
        }
        else
        {
            AddRow(Status.Info, "ServerOutput/games.json 不存在",
                "尚未部署过。修复：tools/deploy.py（先出 PCK）。");
        }
    }

    // ---- 分区三：本地缓存 ----

    private void CheckLocalCache()
    {
        try
        {
            var pcksDir = GameUpdateManager.PcksDir;
            if (!Directory.Exists(pcksDir))
            {
                AddRow(Status.Info, "本地热更缓存为空", $"缓存目录不存在：{pcksDir}（从未下载过补丁，正常）。");
                return;
            }

            foreach (var file in Directory.GetFiles(pcksDir, "*.pck"))
            {
                var id = Path.GetFileNameWithoutExtension(file);
                var state = GameUpdateManager.GetLocalState(id);
                if (state == null)
                {
                    AddRow(Status.Warn, $"[{id}] 无 state 记录（疑似半截文件）",
                        "上次更新事务被打断。修复：设置面板清缓存或手动删除该 pck。");
                    continue;
                }
                var ok = GameUpdateManager.VerifyFileMd5(file, state.Md5);
                AddRow(ok ? Status.Ok : Status.Warn, $"[{id}] @{state.Version}",
                    ok ? $"MD5 复验通过，下次启动自动挂载"
                        : "MD5 复验失败（缓存损坏）。修复：清空热更缓存后重新下载。");
            }

            foreach (var leftover in new[] { GameUpdateManager.StagingDir, GameUpdateManager.PrevDir })
            {
                if (Directory.Exists(leftover) && Directory.GetFiles(leftover).Length > 0)
                {
                    AddRow(Status.Info, $"中断更新残留：{Path.GetFileName(leftover)}",
                        "事务中途被打断的临时文件，不影响运行。修复：可清缓存释放空间。");
                }
            }
        }
        catch (Exception e)
        {
            AddRow(Status.Error, "本地缓存检查异常", e.Message);
        }
    }

    // ---- 分区四：上线预检 ----

    private void CheckLaunchReadiness()
    {
        var config = HotUpdateConfig.Load();

        switch (config.Policy)
        {
            case HotUpdateConfig.SignaturePolicy.Off:
                AddRow(Status.Warn, "清单验签已关闭（Off）",
                    "上线环境建议开启 Warn 或 Enforce。修复：编辑配置 Policy 字段。");
                break;
            case HotUpdateConfig.SignaturePolicy.Enforce when config.EmbeddedPublicKey.Length == 0:
                AddRow(Status.Error, "Enforce 策略但没有内嵌公钥",
                    "远程清单会被一律拒载。修复：菜单「签名：生成密钥对」自动写入公钥。");
                break;
            default:
                AddRow(Status.Ok, $"验签策略 {config.Policy}",
                    string.IsNullOrEmpty(config.EmbeddedPublicKey)
                        ? "策略需要公钥时才检查签名（当前无公钥，远程清单签名不会通过）"
                        : "公钥已内嵌");
                break;
        }

        AddRow(string.IsNullOrEmpty(config.EmbeddedCryptoKey) ? Status.Info : Status.Ok,
            "内嵌密钥（密钥下发第三级）",
            string.IsNullOrEmpty(config.EmbeddedCryptoKey)
                ? "未设置：存档加密将依赖服务器/清单密钥，都没有则不加密"
                : $"已设置（{config.EmbeddedCryptoKey.Length} 字符）");

        var keyFile = FileAccess.FileExists("res://game/configs/pck_encryption_key.txt");
        AddRow(keyFile ? Status.Ok : Status.Info,
            "PCK 加密（热更包）",
            !keyFile
                ? "未设置：热更 PCK 以明文下发。菜单「PCK 加密：生成密钥」开启（密钥须在导出主包前注入 project.godot，ci.sh export 自动完成）"
                : "已设置（game/configs/pck_encryption_key.txt）——PckBuilder 导出加密，主包固化同密钥后客户端自动解密");

        var serverPath = ProjectSettings.GlobalizePath("res://ServerOutput/games.json");
        if (File.Exists(serverPath))
        {
            var parsed = GameRegistry.Parse(File.ReadAllText(serverPath));
            if (parsed != null && parsed.Maintenance)
            {
                AddRow(Status.Error, "服务器清单处于停服维护状态", "玩家会被阻断在启动页。上线前确认 maintenance=false。");
            }
            if (parsed != null && config.Policy != HotUpdateConfig.SignaturePolicy.Off
                && string.IsNullOrEmpty(parsed.Signature))
            {
                AddRow(Status.Warn, "服务器清单未签名",
                    "验签开启时签名缺失按失败处理。修复：菜单「签名：签名服务器清单」。");
            }
        }
    }

    private static string? ReadRes(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file == null ? null : file.GetAsText();
    }
}

/// <summary>Engine.FeatureFlags.HasDotnet 的本地封装（避免依赖点散落）。</summary>
internal static class FeatureFlags
{
    public static bool HasDotnet() => OS.HasFeature("dotnet");
}
