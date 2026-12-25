#!/usr/bin/env python3
"""新建子游戏脚手架（编辑器菜单「新建游戏…」的 CLI 等价物）。

用法:
  python tools/new_game.py puzzle_2048 "2048 益智"

生成:
  game/games/<id>/scripts/GameEntry.cs
  game/games/<id>/scripts/LevelView.cs
  game/games/<id>/scenes/game.tscn
  game/games/<id>/scenes/levels/level1.tscn
  并登记进 game/configs/games.json
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
GAME_ROOT = ROOT / "game" / "games"
DEFINITION = ROOT / "game" / "configs" / "games.json"

GAME_ENTRY_TEMPLATE = '''using Godot;
using GameTemplate.Common;

namespace GameTemplate.Games.{pascal};

/// <summary>
/// 游戏 "{gid}" 的入口：装配会话件 → 进第一关。
/// </summary>
public partial class GameEntry : Node
{{
    public override void _Ready()
    {{
        AudioManager.Ensure(this);
        GamePauseWatcher.Ensure(this);
        SystemMenu.Ensure(this);
        _ = GameFlow.LoadLevel($"res://game/games/{gid}/scenes/levels/level1.tscn");
    }}
}}
'''

LEVEL_VIEW_TEMPLATE = '''using Godot;
using GameTemplate.Common;

namespace GameTemplate.Games.{pascal};

/// <summary>
/// 最小关卡模板：加分（埋点+自动结算演示）+ 返回大厅。按需扩展（EventBus/GameFlow/槽位参考 main 示例）。
/// </summary>
public partial class LevelView : Node
{{
    [Export] public string LevelId {{ get; set; }} = "1";
    private int _score;
    private Label _scoreLabel = null!;

    public override void _Ready()
    {{
        var layer = UiBuilder.CreateLayer(this, "LevelUi", layer: 10);
        var root = UiBuilder.CreateRoot(layer, "Root");
        SafeAreaFitter.Fit(root);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);
        var box = UiBuilder.CreateVBox(center, 10);
        _scoreLabel = UiBuilder.CreateLabel(box, "0", 24, align: HorizontalAlignment.Center);
        UiBuilder.CreateButton(box, "加分", 18, OnAddScore);
        UiBuilder.CreateButton(box, "返回大厅", 14, () => GameRuntime.RequestReturnToHall());
        _ = LevelId;
    }}

    private void OnAddScore()
    {{
        _score++;
        _scoreLabel.Text = _score.ToString();
        PlatformService.ReportEvent("score_gained", new Dictionary<string, string>
        {{
            ["level"] = LevelId,
            ["score"] = _score.ToString(),
        }});

        // 10 分触发胜利结算（壳层样板演示）
        if (_score >= 10)
        {{
            ResultPanel.ShowResult(this, "ui.result.victory", _score,
                onRestart: () => _ = GameFlow.Restart(),
                onHome: () => GameRuntime.RequestReturnToHall());
        }}
    }}
}}
'''

SCENE_TEMPLATE = '''[gd_scene load_steps=2 format=3]

[ext_resource type="Script" path="{script}" id="1_script"]

[node name="{node}" type="Node"]
script = ExtResource("1_script")
'''


def to_pascal(snake: str) -> str:
    return "".join(p[:1].upper() + p[1:] for p in snake.split("_") if p)


def write(path: Path, content: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8", newline="\n")
    print(f"  生成 {path.relative_to(ROOT)}")


def main() -> int:
    if len(sys.argv) < 2:
        print(__doc__)
        return 1
    gid = sys.argv[1]
    name = sys.argv[2] if len(sys.argv) > 2 else gid

    if not re.fullmatch(r"[a-z][a-z0-9_]*", gid):
        print(f"✗ 游戏 id 非法（需要 snake_case）：{gid}")
        return 2
    root = GAME_ROOT / gid
    if (root / "scenes" / "game.tscn").exists():
        print(f"✗ 游戏已存在：{root}")
        return 2

    pascal = to_pascal(gid)
    print(f"新建游戏 {gid}（{name}）:")
    write(root / "scripts" / "GameEntry.cs", GAME_ENTRY_TEMPLATE.format(pascal=pascal, gid=gid))
    write(root / "scripts" / "LevelView.cs", LEVEL_VIEW_TEMPLATE.format(pascal=pascal))
    write(root / "scenes" / "game.tscn",
          SCENE_TEMPLATE.format(script=f"res://game/games/{gid}/scripts/GameEntry.cs", node="GameMain"))
    write(root / "scenes" / "levels" / "level1.tscn",
          SCENE_TEMPLATE.format(script=f"res://game/games/{gid}/scripts/LevelView.cs", node="Level1"))

    definition = json.loads(DEFINITION.read_text(encoding="utf-8"))
    if not any(g["id"] == gid for g in definition.get("games", [])):
        definition.setdefault("games", []).append({
            "id": gid,
            "name": name,
            "version": "1.0.0",
            "scene": f"res://game/games/{gid}/scenes/game.tscn",
        })
        DEFINITION.write_text(
            json.dumps(definition, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")
        print(f"  登记 {DEFINITION.relative_to(ROOT)}")
    print("✓ 完成。单游戏形态下它会成为启动游戏；矩阵形态出现在大厅列表。")
    return 0


if __name__ == "__main__":
    sys.exit(main())
