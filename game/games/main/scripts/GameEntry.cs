using Godot;
using GameTemplate.Common;

namespace GameTemplate.Games.Main;

/// <summary>
/// 游戏 id "main" 的入口（对应 Unity 版 GameMain.Run 契约：入口场景根节点，_Ready 即 Run）。
/// 职责：装配会话件（音频/系统菜单/切后台监听）→ 进第一关。
/// 本目录（scenes/scripts）连同清单条目都是示例，可整体删除换成你自己的游戏。
/// </summary>
public partial class GameEntry : Node
{
    public override void _Ready()
    {
        // 会话件随场景生灭；GameScope 登记是给静态订阅/池等非节点资源兜底
        var audio = AudioManager.Ensure(this);
        // BGM/SFX 用法（示例无音频资产，保持零资产原则）：
        //   audio.PlayBgm("res://game/games/main/audio/bgm.ogg");
        //   audio.PlaySfx("res://game/games/main/audio/click.ogg");
        _ = audio;

        GamePauseWatcher.Ensure(this);
        SystemMenu.Ensure(this);

        _ = GameFlow.LoadLevel("res://game/games/main/scenes/levels/level1.tscn");
    }
}
