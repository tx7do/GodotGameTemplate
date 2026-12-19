using Godot;
using GameTemplate.Common;

namespace GameTemplate.EditorTools;

/// <summary>
/// 模板插件入口：全部工具挂在 Project → Tools 菜单下，零外部依赖。
/// 菜单项：诊断台 / 本地服务器 / 新建游戏 / 签名 / 切换环境 / 目录直达 / 清缓存 / 运行冒烟。
/// </summary>
[Tool]
public partial class GameTemplatePlugin : EditorPlugin
{
    private static DoctorWindow? _doctor;
    private static LocalServerWindow? _server;
    private static ScaffolderDialog? _scaffolder;

    private readonly List<string> _menuItems = [];

    public override void _EnterTree()
    {
        AddItem("热更诊断台…", OpenDoctor);
        AddItem("本地热更服务器…", OpenServer);
        AddItem("新建游戏…", OpenScaffolder);
        AddItem("签名：生成密钥对", GenerateKeys);
        AddItem("签名：签名服务器清单", SignRegistry);
        AddItem("PCK 加密：生成密钥", GeneratePckEncryptionKey);

        // 按配置里的环境列表动态生成切换项
        var config = HotUpdateConfig.Load();
        foreach (var env in config.Environments)
        {
            var name = env.Name;
            AddItem($"切换环境 → {name}（{env.BaseUrl}）", () => SwitchEnvironment(name));
        }

        AddItem("打开存档目录", () => OpenDir(Paths.SaveDir));
        AddItem("打开缓存目录", () => OpenDir(Paths.CacheDir));
        AddItem("打开部署产物目录", () => OpenDir("res://ServerOutput"));
        AddItem("清空热更缓存", ClearHotUpdateCache);
        AddItem("运行冒烟测试", RunSmokeTest);
    }

    public override void _ExitTree()
    {
        foreach (var item in _menuItems)
        {
            RemoveToolMenuItem(item);
        }
        _menuItems.Clear();
        _server?.StopServer();
    }

    private void AddItem(string name, Action action)
    {
        AddToolMenuItem(name, Callable.From(action));
        _menuItems.Add(name);
    }

    // ---- 窗口 ----

    private static void OpenDoctor()
    {
        if (_doctor == null || !GodotObject.IsInstanceValid(_doctor))
        {
            _doctor = new DoctorWindow();
            EditorInterface.Singleton.GetBaseControl().AddChild(_doctor);
        }
        _doctor.PopupCentered(new Vector2I(720, 640));
    }

    private static void OpenServer()
    {
        if (_server == null || !GodotObject.IsInstanceValid(_server))
        {
            _server = new LocalServerWindow();
            EditorInterface.Singleton.GetBaseControl().AddChild(_server);
        }
        _server.PopupCentered(new Vector2I(640, 480));
    }

    private static void OpenScaffolder()
    {
        if (_scaffolder == null || !GodotObject.IsInstanceValid(_scaffolder))
        {
            _scaffolder = new ScaffolderDialog();
            EditorInterface.Singleton.GetBaseControl().AddChild(_scaffolder);
        }
        _scaffolder.PopupCentered(new Vector2I(420, 200));
    }

    // ---- 动作 ----

    private static void GenerateKeys()
    {
        var error = SigningTools.GenerateKeyPair();
        GD.Print(error == null
            ? $"[Plugin] 密钥对已生成：{SigningTools.SigningDir}/（私钥 gitignore，公钥已写入配置）"
            : $"[Plugin] 生成失败：{error}");
    }

    private static void GeneratePckEncryptionKey()
    {
        var key = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var path = ProjectSettings.GlobalizePath("res://game/configs/pck_encryption_key.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, key);
        GD.Print("[Plugin] PCK 加密密钥已写入 game/configs/pck_encryption_key.txt（gitignore，不入库）。"
            + "⚠ 密钥必须在导出主包前注入 project.godot（ci.sh export 自动完成）；轮换密钥 = 重发主包");
    }

    private static void SignRegistry()
    {
        var error = SigningTools.SignServerRegistry();
        GD.Print(error == null
            ? "[Plugin] ServerOutput/games.json 已签名（signature 字段回写，公钥已写入配置）"
            : $"[Plugin] 签名失败：{error}");
    }

    private static void SwitchEnvironment(string name)
    {
        var config = HotUpdateConfig.Load();
        config.SetActiveEnvironment(name);
        GD.Print($"[Plugin] 环境已切换为 {name} → {config.ServerBaseUrl}（重启游戏生效）");
    }

    private static void OpenDir(string path)
    {
        var dir = path.StartsWith("res://") ? ProjectSettings.GlobalizePath(path) : path;
        Directory.CreateDirectory(dir);
        OS.ShellOpen(dir);
    }

    private static void ClearHotUpdateCache()
    {
        GD.Print(CacheManager.TryClearAll()
            ? "[Plugin] 热更缓存已清空（存档不受影响）"
            : "[Plugin] 清缓存失败：文件被占用");
    }

    private static void RunSmokeTest()
    {
        // 起本地服 → 以 --smoke-test 跑当前项目 → 退出码判定（编辑器后台执行，不阻塞）
        var server = new HotUpdateLocalServer();
        var config = HotUpdateConfig.Load();
        server.Start(8080, ProjectSettings.GlobalizePath("res://ServerOutput"), msg => GD.Print($"[Smoke] {msg}"));

        var godot = OS.GetExecutablePath();
        var project = ProjectSettings.GlobalizePath("res://");
        Callable.From(() => GD.Print("[Smoke] 冒烟测试已启动，完成后看下方输出…")).CallDeferred();

        Task.Run(async () =>
        {
            try
            {
                var output = new Godot.Collections.Array();
                string[] args = ["--path", project, "--", SmokeTest.ArgName];
                var code = OS.Execute(godot, args, output, true);
                var verdict = code == 0 ? "PASS ✓" : $"FAIL（退出码 {code}，0=通过 1=超时 2=失败）";
                Callable.From(() =>
                {
                    GD.Print($"[Smoke] 冒烟测试结果：{verdict}");
                    server.StopServer();
                }).CallDeferred();
            }
            catch (Exception e)
            {
                Callable.From(() =>
                {
                    GD.Print($"[Smoke] 冒烟启动失败：{e.Message}");
                    server.StopServer();
                }).CallDeferred();
            }
            await Task.CompletedTask;
        });
    }
}
