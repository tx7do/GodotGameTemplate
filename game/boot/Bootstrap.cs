using Godot;

namespace GameTemplate.Boot;

/// <summary>
/// 引导器（autoload）：游戏启动的第一站。
/// Phase 1 仅验证工程可跑；完整六步 RunFlow（配置→清单→验签→门禁→资源→进大厅/游戏）在更新链阶段接入。
/// </summary>
public partial class Bootstrap : Node
{
    public override void _Ready()
    {
        GD.Print("[Bootstrap] ready");
    }
}
