using Godot;
using GameTemplate.Common;
using FileAccess = Godot.FileAccess;

namespace GameTemplate.Boot;

/// <summary>
/// 引导器（autoload）：启动到大厅/游戏的完整流程编排。
/// _Init   ：把本地已生效的补丁 PCK 尽早挂进资源系统（官方要求早于主场景 preload）
/// _Ready  ：配置/设置/本地化初始化 → 六步 RunFlow
/// RunFlow ：① 配置就绪 ② 清单（内置+远程+验签+密钥三级） ③ 停服维护阻断
///           ④ 强更门禁 ⑤ 资源初始化 ⑥ 分形态（单游戏自动直进 / 矩阵大厅）
/// </summary>
public partial class Bootstrap : Node
{
    public const string BootScenePath = "res://game/boot/boot.tscn";

    private HotUpdateConfig _config = new();
    private bool _flowRunning;

    public override void _EnterTree()
    {
        // 补丁加载必须发生在任何资源 preload 之前：autoload 的 _EnterTree 早于主场景加载
        GameUpdateManager.Configure();
        ApplyLocalPatches();
    }

    public override void _Ready()
    {
        SmokeTest.ConfigureFromArgs();
        DebugHud.ConfigureFromArgs();

        if (PckBuilder.Requested)
        {
            PckBuilder.BuildAndQuit();
            return;
        }

        PlayerSettings.Load();
        SaveSystem.LoadActiveSlot();
        Localization.Init();
        PlatformService.Init();
        _config = HotUpdateConfig.Load();
        GamePause.Bind(GetTree());
        GameRuntime.ReturnToHallHandler = ReturnToHall;

        var patchUi = PatchUI.Ensure(this);
        patchUi.RetryRequested += () => _ = RunFlowAsync();
        patchUi.UpdateRequested += OnForceUpdateClicked;

        // 设置面板热更加载前就可用（大厅右上角与游戏内系统菜单共用）
        SettingsPanel.Ensure(this);
        ScreenFader.Ensure(this).SetImmediate(false);
        DebugHud.Ensure(this);

        _ = RunFlowAsync();
    }

    public override void _Process(double delta)
    {
        SmokeTest.TickTimeout(delta);
    }

    // ---- 六步流程 ----

    private async Task RunFlowAsync()
    {
        if (_flowRunning)
        {
            return;
        }
        _flowRunning = true;
        var patchUi = PatchUI.Ensure(this);
        try
        {
            // ② 清单：内置兜底 → 远程（超时 10s，失败静默回落）
            var builtin = LoadBuiltinRegistry();
            GameRegistry? remote = null;
            if (_config.ServerBaseUrl.Length > 0)
            {
                remote = await FetchRemoteRegistryAsync();
            }

            var registry = remote ?? LoadBuiltinFullRegistry() ?? builtin;
            if (registry == null || registry.Games.Count == 0)
            {
                patchUi.ShowFailed();
                return;
            }

            // 验签（仅远程清单参与策略检查；Enforce 失败回落内置清单）
            var keySourceRegistry = remote;
            if (remote != null)
            {
                var (ok, warn) = RegistrySignature.CheckByPolicy(remote, (int)_config.Policy, _config.EmbeddedPublicKey);
                if (!ok)
                {
                    GD.PushWarning("[Bootstrap] registry signature verify FAILED (Enforce), fallback to builtin");
                    registry = builtin ?? registry;
                    keySourceRegistry = null;
                }
                else if (warn)
                {
                    GD.PushWarning("[Bootstrap] registry signature verify failed (Warn policy, continuing)");
                }
            }

            // 密钥三级下发（服务器 → 清单 → 内嵌；失败不阻断）
            var cryptoKey = await CryptoKeyFetcher.FetchAsync(CryptoKeySources.From(_config, keySourceRegistry));
            if (cryptoKey != null)
            {
                SaveSystem.SetEncryptionKey(cryptoKey);
                GD.Print($"[Bootstrap] crypto key resolved and applied: {cryptoKey.Length} chars");
            }

            // ③ 停服维护阻断
            if (registry.Maintenance)
            {
                patchUi.SetText("ui.patch.maintenance");
                patchUi.Show();
                return;
            }

            // ④ 强更门禁
            var appVersion = ProjectSettings.GetSetting(GameRuntime.AppVersionKey, "0.0.0").AsString();
            if (registry.MinAppVersion.Length > 0 && VersionUtils.IsBelow(appVersion, registry.MinAppVersion))
            {
                _forceUpdateUrl = registry.AppUpdateUrl;
                patchUi.ShowForceUpdate();
                return;
            }

            // ⑥ 分形态：单游戏自动直进，多游戏进矩阵大厅
            if (registry.Games.Count == 1)
            {
                await EnterGameAsync(registry.Games[0]);
            }
            else
            {
                ShowHall(registry.Games);
            }
        }
        catch (Exception e)
        {
            GD.PushError($"[Bootstrap] flow error: {e.Message}");
            patchUi.ShowFailed();
        }
        finally
        {
            _flowRunning = false;
        }
    }

    // ---- 进入/退出游戏 ----

    private async Task EnterGameAsync(GameInfo game)
    {
        var patchUi = PatchUI.Ensure(this);
        var fader = ScreenFader.Ensure(this);
        fader.Cover(0.2f);

        if (!game.IsLocal)
        {
            GameUpdateManager.Configure(serverBase: _config.ServerBaseUrl);
            patchUi.ShowProgress("ui.patch.downloading");
            var ok = await GameUpdateManager.EnsureReadyAsync(game);
            if (!ok)
            {
                patchUi.ShowFailed();
                SmokeTest.Fail("download failed");
                return;
            }
            ApplyGamePck(game);
        }

        GameRuntime.CurrentGameId = game.Id;
        GameRuntime.CurrentGameVersion = game.Version;

        GameHallUI.Ensure(this).Hide();
        patchUi.Hide();

        var error = GetTree().ChangeSceneToFile(game.Scene);
        if (error != Error.Ok)
        {
            GD.PushError($"[Bootstrap] change scene failed: {game.Scene} ({error})");
            patchUi.ShowFailed();
            SmokeTest.Fail("change scene failed");
            return;
        }
        fader.Reveal(0.25f);
        GD.Print($"[Bootstrap] entered game: {game.Id}@{game.Version}");
        SmokeTest.Pass();
    }

    /// <summary>契约桥回调：游戏内「返回大厅」统一入口。先清场再重跑流程。</summary>
    private void ReturnToHall()
    {
        GamePause.Resume();
        GameFlow.UnloadCurrent();
        GameScope.DisposeAll();
        EventBus.Clear();
        GameRuntime.CurrentGameId = null;
        GameRuntime.CurrentGameVersion = null;

        var fader = ScreenFader.Ensure(this);
        var error = GetTree().ChangeSceneToFile(BootScenePath);
        if (error != Error.Ok)
        {
            GD.PushError($"[Bootstrap] return to hall: change scene failed ({error})");
        }
        fader.Reveal(0.25f);
        _ = RunFlowAsync();
    }

    // ---- 大厅 ----

    private bool _hallWired;

    private void ShowHall(List<GameInfo> games)
    {
        PatchUI.Ensure(this).Hide();
        var hall = GameHallUI.Ensure(this);
        if (!_hallWired)
        {
            hall.EnterRequested += game => _ = EnterGameAsync(game);
            hall.SettingsRequested += () => SettingsPanel.Ensure(this).Show();
            _hallWired = true;
        }
        hall.Show(games, GameUpdateManager.StateLabelKey);
        GD.Print($"[Bootstrap] hall shown: {games.Count} games");
        SmokeTest.Pass(); // 矩阵形态的冒烟通过点 = 大厅已展示
    }

    private string? _forceUpdateUrl;

    private void OnForceUpdateClicked()
    {
        var url = !string.IsNullOrEmpty(_forceUpdateUrl)
            ? _forceUpdateUrl
            : LoadBuiltinFullRegistry()?.AppUpdateUrl;
        if (!string.IsNullOrEmpty(url))
        {
            OS.ShellOpen(url);
        }
    }

    // ---- 清单与 PCK ----

    private static GameRegistry? LoadBuiltinRegistry()
    {
        var text = ReadResText("res://game/configs/games.json");
        return text == null ? null : GameRegistry.Parse(text);
    }

    /// <summary>deploy 工具生成的内置兜底清单（gitignore，存在才用）。</summary>
    private static GameRegistry? LoadBuiltinFullRegistry()
    {
        var text = ReadResText("res://game/configs/games.builtin.json");
        return text == null ? null : GameRegistry.Parse(text);
    }

    private static string? ReadResText(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file == null ? null : file.GetAsText();
    }

    private async Task<GameRegistry?> FetchRemoteRegistryAsync()
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var resp = await SharedHttp.Client.GetAsync(
                $"{_config.ServerBaseUrl}/games.json", cts.Token);
            if (!resp.IsSuccessStatusCode)
            {
                return null;
            }
            var json = await resp.Content.ReadAsStringAsync(cts.Token);
            var registry = GameRegistry.Parse(json);
            if (registry != null)
            {
                GD.Print($"[Bootstrap] remote registry: {registry.Version}, {registry.Games.Count} games");
            }
            return registry;
        }
        catch (Exception e)
        {
            GD.PushWarning($"[Bootstrap] remote registry fetch failed: {e.Message}");
            return null;
        }
    }

    /// <summary>启动早期：把 cache/pcks/ 里「state 登记且 MD5 复验通过」的补丁全部挂载。</summary>
    private void ApplyLocalPatches()
    {
        try
        {
            GameUpdateManager.Configure(); // 缓存根默认 user://cache（引擎内调用安全）
            var dir = GameUpdateManager.PcksDir;
            if (!Directory.Exists(dir))
            {
                return;
            }
            foreach (var file in Directory.GetFiles(dir, "*.pck"))
            {
                TryLoadPck(Path.GetFileNameWithoutExtension(file), file);
            }
        }
        catch (Exception e)
        {
            GD.PushWarning($"[Bootstrap] apply local patches failed: {e.Message}");
        }
    }

    /// <summary>下载完成后立即挂载（本会话生效，无需重启）。</summary>
    private void ApplyGamePck(GameInfo game)
    {
        var file = Path.Combine(GameUpdateManager.PcksDir, game.Id + ".pck");
        TryLoadPck(game.Id, file);
    }

    private void TryLoadPck(string gameId, string pckPath)
    {
        if (!File.Exists(pckPath))
        {
            return;
        }
        var state = GameUpdateManager.GetLocalState(gameId);
        if (state == null)
        {
            return; // 无 state 登记 = 事务未完成，可能是半截文件
        }
        if (!GameUpdateManager.VerifyFileMd5(pckPath, state.Md5))
        {
            GD.PushWarning($"[Bootstrap] pck md5 mismatch, skip: {gameId}");
            return;
        }
        if (ProjectSettings.LoadResourcePack(pckPath))
        {
            GD.Print($"[Bootstrap] pck applied: {gameId}@{state.Version}");
        }
        else
        {
            GD.PushWarning($"[Bootstrap] LoadResourcePack failed: {gameId}");
        }
    }
}
