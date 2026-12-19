using Godot;
using GameTemplate.Common;

namespace GameTemplate.Games.Main;

/// <summary>
/// 游戏 id "main" 的入口（入口场景根节点，_Ready 即入口逻辑）：装配会话件 → 进第一关。
/// 职责：装配会话件（音频/系统菜单/切后台监听）→ 进第一关。
/// 本目录（scenes/scripts）连同清单条目都是示例，可整体删除换成你自己的游戏。
/// </summary>
public partial class GameEntry : Node
{
    public override void _Ready()
    {
        // 会话件随场景生灭；GameScope 登记是给静态订阅/池等非节点资源兜底
        var audio = AudioManager.Ensure(this);
        audio.PlayBgm("res://game/games/main/audio/bgm_loop.wav"); // 示例音频（代码生成，可整体替换）
        _ = audio;

        GamePauseWatcher.Ensure(this);
        SystemMenu.Ensure(this);

        // 多语言热更示例：补丁 PCK 已在 autoload _EnterTree 挂载，这里注入的游戏文案表即热更后的版本
        LocalizationFiles.LoadDirectory("res://game/games/main/i18n");

        _ = GameFlow.LoadLevel("res://game/games/main/scenes/levels/level1.tscn");
    }
}
