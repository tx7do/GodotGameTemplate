using System.Text;
using System.Text.Json;
using Godot;
using GameTemplate.Common;
using FileAccess = Godot.FileAccess;

namespace GameTemplate.EditorTools;

/// <summary>
/// 新建游戏脚手架：输入 id（snake_case）与名字，生成
/// game/games/&lt;id&gt;/{scripts/scenes} + 登记进 games.json，然后刷新文件系统。
/// </summary>
[Tool]
public sealed partial class ScaffolderDialog : ConfirmationDialog
{
    private LineEdit _idEdit = null!;
    private LineEdit _nameEdit = null!;

    public ScaffolderDialog()
    {
        Title = "新建游戏";
        OkButtonText = "生成";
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

        var idRow = UiBuilder.CreateHBox(vbox, 8);
        UiBuilder.CreateLabel(idRow, "游戏 id", 15);
        _idEdit = new LineEdit { PlaceholderText = "snake_case，如 puzzle_2048", CustomMinimumSize = new Vector2(240, 0) };
        UiBuilder.CjkFontApply(_idEdit, 15);
        idRow.AddChild(_idEdit);

        var nameRow = UiBuilder.CreateHBox(vbox, 8);
        UiBuilder.CreateLabel(nameRow, "显示名", 15);
        _nameEdit = new LineEdit { PlaceholderText = "大厅里显示的名字", CustomMinimumSize = new Vector2(240, 0) };
        UiBuilder.CjkFontApply(_nameEdit, 15);
        nameRow.AddChild(_nameEdit);

        Confirmed += OnConfirmed;
        _ = vbox;
    }

    private void OnConfirmed()
    {
        var id = _idEdit.Text.Trim();
        var name = _nameEdit.Text.Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(id, "^[a-z][a-z0-9_]*$"))
        {
            GD.PrintErr($"[Scaffold] 游戏 id 非法（需要 snake_case）：{id}");
            return;
        }
        if (name.Length == 0)
        {
            name = id;
        }

        var pascal = ToPascal(id);
        var root = $"res://game/games/{id}";
        if (FileAccess.FileExists($"{root}/scenes/game.tscn"))
        {
            GD.PrintErr($"[Scaffold] 游戏已存在：{root}");
            return;
        }

        WriteRes($"{root}/scripts/GameEntry.cs", GameEntryTemplate(pascal, id));
        WriteRes($"{root}/scripts/LevelView.cs", LevelViewTemplate(pascal));
        WriteRes($"{root}/scenes/game.tscn",
            SceneTemplate($"res://game/games/{id}/scripts/GameEntry.cs", "GameMain"));
        WriteRes($"{root}/scenes/levels/level1.tscn",
            SceneTemplate($"res://game/games/{id}/scripts/LevelView.cs", "Level1"));

        RegisterInGamesJson(id, name);
        EditorInterface.Singleton.GetResourceFilesystem().Scan();
        GD.Print($"[Scaffold] 已生成 {root} 并登记进 games.json（单游戏形态下它会自动成为启动游戏；矩阵形态出现在大厅列表）");
        Hide();
    }

    private static void RegisterInGamesJson(string id, string name)
    {
        var path = "res://game/configs/games.json";
        var registry = GameRegistry.Parse(ReadRes(path) ?? "{}") ?? new GameRegistry();
        if (registry.Find(id) != null)
        {
            return;
        }
        registry.Games.Add(new GameInfo
        {
            Id = id,
            Name = name,
            Version = "1.0.0",
            Scene = $"res://game/games/{id}/scenes/game.tscn",
        });

        // 定义文件保持手写友好的缩进格式，逐条手工序列化
        var sb = new StringBuilder();
        sb.Append("{\n  \"games\": [\n");
        for (var i = 0; i < registry.Games.Count; i++)
        {
            var g = registry.Games[i];
            sb.Append("    {\n");
            sb.Append($"      \"id\": {Json(g.Id)},\n");
            sb.Append($"      \"name\": {Json(g.Name)},\n");
            sb.Append($"      \"version\": {Json(g.Version)},\n");
            sb.Append($"      \"scene\": {Json(g.Scene)}\n");
            sb.Append(i < registry.Games.Count - 1 ? "    },\n" : "    }\n");
        }
        sb.Append("  ]\n}\n");
        WriteRes(path, sb.ToString());
    }

    private static string Json(string s) => System.Text.Json.JsonEncodedText.Encode(s).ToString();

    private static string ToPascal(string snake)
    {
        var parts = snake.Split('_', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
    }

    private static string GameEntryTemplate(string pascal, string id) => $$"""
using Godot;
using GameTemplate.Common;

namespace GameTemplate.Games.{{pascal}};

/// <summary>
/// 游戏 "{{id}}" 的入口：装配会话件 → 进第一关。
/// </summary>
public partial class GameEntry : Node
{
    public override void _Ready()
    {
        AudioManager.Ensure(this);
        GamePauseWatcher.Ensure(this);
        SystemMenu.Ensure(this);
        _ = GameFlow.LoadLevel("res://game/games/{{id}}/scenes/levels/level1.tscn");
    }
}
""";

    private static string LevelViewTemplate(string pascal) => $$"""
using Godot;
using GameTemplate.Common;

namespace GameTemplate.Games.{{pascal}};

/// <summary>
/// 最小关卡模板：加分（埋点+自动结算演示）+ 返回大厅。按需扩展（EventBus/GameFlow/槽位参考 main 示例）。
/// </summary>
public partial class LevelView : Node
{
    [Export] public string LevelId { get; set; } = "1";
    private int _score;

    public override void _Ready()
    {
        var layer = UiBuilder.CreateLayer(this, "LevelUi", layer: 10);
        var root = UiBuilder.CreateRoot(layer, "Root");
        SafeAreaFitter.Fit(root);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);
        var box = UiBuilder.CreateVBox(center, 10);
        var scoreLabel = UiBuilder.CreateLabel(box, "0", 24, align: HorizontalAlignment.Center);
        UiBuilder.CreateButton(box, "加分", 18, OnAddScore);
        UiBuilder.CreateButton(box, "返回大厅", 14, () => GameRuntime.RequestReturnToHall());
        _ = LevelId;
    }

    private void OnAddScore()
    {
        _score++;
        PlatformService.ReportEvent("score_gained", new Dictionary<string, string>
        {
            ["level"] = LevelId,
            ["score"] = _score.ToString(),
        });

        // 10 分触发胜利结算（壳层样板演示）
        if (_score >= 10)
        {
            ResultPanel.ShowResult(this, "ui.result.victory", _score,
                onRestart: () => _ = GameFlow.Restart(),
                onHome: () => GameRuntime.RequestReturnToHall());
        }
    }
}
""";

    private static string SceneTemplate(string scriptPath, string nodeName) => $"""
[gd_scene load_steps=2 format=3]

[ext_resource type="Script" path="{scriptPath}" id="1_script"]

[node name="{nodeName}" type="Node"]
script = ExtResource("1_script")
""";

    private static string? ReadRes(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file == null ? null : file.GetAsText();
    }

    private static void WriteRes(string path, string content)
    {
        var dir = path[..path.LastIndexOf('/')];
        DirAccess.MakeDirRecursiveAbsolute(dir);
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        file?.StoreString(content);
    }
}
