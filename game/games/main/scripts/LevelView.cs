using System.Text.Json;
using Godot;
using GameTemplate.Common;

namespace GameTemplate.Games.Main;

/// <summary>
/// 示例关卡视图：加分（自动存档）/ 上一关下一关（GameFlow 换关）/ 多槽位切档 / 返回大厅。
/// 演示 SaveSystem（含版本迁移）、EventBus、GameFlow、GameRuntime 契约桥的拼装方式。
/// </summary>
public partial class LevelView : Node
{
    public const string SaveKey = "sample";
    public const int SaveVersion = 2;

    /// <summary>加分事件（EventBus 演示：其他系统可订阅，不直接引用关卡）。</summary>
    public readonly record struct ScoreChanged(int NewScore);

    [Export] public string LevelId { get; set; } = "1";

    private int _score;
    private Label _titleLabel = null!;
    private Label _scoreLabel = null!;
    private Label _noticeLabel = null!;
    private Label _savedLabel = null!;

    public override void _Ready()
    {
        BuildUi();
        var data = SaveSystem.LoadVersioned<SampleData>(SaveKey, SaveVersion, Migrate);
        _score = data?.Score ?? 0;
        Refresh();
        Localization.LanguageChanged += RefreshNotice;
        RefreshNotice();
    }

    /// <summary>版本迁移链：v1（只有 score）→ v2（加 level 字段）。</summary>
    internal static string? Migrate(int fromVersion, string json)
    {
        if (fromVersion == 1)
        {
            var old = JsonSerializer.Deserialize(json, TemplateJsonContext.Default.SampleDataV1);
            return JsonSerializer.Serialize(
                new SampleData { Score = old?.Score ?? 0, Level = "1" },
                TemplateJsonContext.Default.SampleData);
        }
        return null;
    }

    private void BuildUi()
    {
        var layer = UiBuilder.CreateLayer(this, "LevelUi", layer: 10);
        var root = UiBuilder.CreateRoot(layer, "Root");
        SafeAreaFitter.Fit(root);

        var bg = UiBuilder.CreateRect(root, new Color(0.10f, 0.12f, 0.16f));
        bg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);

        var box = UiBuilder.CreateVBox(center, 10);
        box.CustomMinimumSize = new Vector2(420, 0);

        _titleLabel = UiBuilder.CreateLabel(box, "", 24, align: HorizontalAlignment.Center);
        _scoreLabel = UiBuilder.CreateLabel(box, "", 20, align: HorizontalAlignment.Center);

        var addButton = UiBuilder.CreateButton(box, Localization.Get("ui.sample.add_score"), 18, OnAddScore);

        var levelRow = UiBuilder.CreateHBox(box, 8);
        levelRow.Alignment = BoxContainer.AlignmentMode.Center;
        UiBuilder.CreateButton(levelRow, Localization.Get("ui.sample.prev_level"), 14, () => GoLevel(1));
        UiBuilder.CreateButton(levelRow, Localization.Get("ui.sample.next_level"), 14, () => GoLevel(2));

        var slotRow = UiBuilder.CreateHBox(box, 8);
        slotRow.Alignment = BoxContainer.AlignmentMode.Center;
        for (var slot = 0; slot <= 2; slot++)
        {
            var captured = slot;
            UiBuilder.CreateButton(slotRow, Localization.Format("ui.sample.slot", slot), 14, () => SwitchSlot(captured));
        }

        // 性能演示入口（对象池压力 + 万行虚拟列表，示例件可删）
        UiBuilder.CreateButton(box, "性能演示", 14, () => PerfDemoPanel.Toggle(this));

        var backButton = UiBuilder.CreateButton(box, Localization.Get("ui.menu.exit_game"), 14,
            () => GameRuntime.RequestReturnToHall());

        _savedLabel = UiBuilder.CreateLabel(box, "", 13, UiBuilder.TextMuted, HorizontalAlignment.Center);
        _savedLabel.Visible = false;

        // 多语言热更示例：game.sample.notice 默认来自主包，热更 PCK 注入后变为热更文案
        _noticeLabel = UiBuilder.CreateLabel(box, "", 12, UiBuilder.Accent, HorizontalAlignment.Center, autowrap: true);
        _noticeLabel.CustomMinimumSize = new Vector2(420, 0);

        var hint = UiBuilder.CreateLabel(box, Localization.Get("ui.sample.hint"), 12, UiBuilder.TextMuted,
            HorizontalAlignment.Center, autowrap: true);
        hint.CustomMinimumSize = new Vector2(420, 0);
        _ = addButton;
        _ = backButton;
    }

    private void OnAddScore()
    {
        _score++;
        SaveSystem.SaveVersioned(SaveKey, new SampleData { Score = _score, Level = LevelId }, SaveVersion);
        EventBus.Publish(new ScoreChanged(_score));
        AudioManager.Instance?.PlaySfx("res://game/games/main/audio/click.wav");
        Refresh();
        Haptics.Vibrate(20);
        PlatformService.ReportEvent("sample_add_score", new Dictionary<string, string>
        {
            ["level"] = LevelId,
            ["score"] = _score.ToString(),
        });

        _savedLabel.Text = Localization.Get("ui.sample.saved");
        _savedLabel.Visible = true;
        var tween = CreateTween();
        tween.TweenInterval(1.2);
        tween.TweenCallback(Callable.From(() => _savedLabel.Visible = false));

        // 10 分触发胜利结算（壳层样板演示：重开/下一关/回大厅 三路径）
        if (_score >= 10)
        {
            ResultPanel.ShowResult(
                this, "ui.result.victory", _score,
                onRestart: () => _ = GameFlow.Restart(),
                onNext: () => GoLevel(LevelId == "1" ? 2 : 1),
                onHome: () => GameRuntime.RequestReturnToHall());
        }
    }

    private void GoLevel(int level)
    {
        if ($"{level}" == LevelId)
        {
            return;
        }
        _ = GameFlow.LoadLevel($"res://game/games/main/scenes/levels/level{level}.tscn");
    }

    private void SwitchSlot(int slot)
    {
        SaveSystem.SwitchSlot(slot);
        var data = SaveSystem.LoadVersioned<SampleData>(SaveKey, SaveVersion, Migrate);
        _score = data?.Score ?? 0;
        Refresh();
    }

    private void RefreshNotice()
    {
        _noticeLabel.Text = Localization.Get("game.sample.notice");
    }

    private void Refresh()
    {
        _titleLabel.Text = $"{Localization.Get("ui.sample.title")} · L{LevelId} · {Localization.Format("ui.sample.slot", SaveSystem.ActiveSlot)}";
        _scoreLabel.Text = Localization.Format("ui.sample.score", _score);
    }

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= RefreshNotice;
    }

    public static void ResetForTests() { }
}

public sealed class SampleData
{
    [System.Text.Json.Serialization.JsonPropertyName("score")]
    public int Score { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("level")]
    public string Level { get; set; } = "1";
}

public sealed class SampleDataV1
{
    [System.Text.Json.Serialization.JsonPropertyName("score")]
    public int Score { get; set; }
}
