using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 出包冒烟协议：`--smoke-test` 模式下，流程成功走完（进游戏）写退出码 0，
/// 失败写 2，超时（Bootstrap 检查）写 1。tools/player_smoke.py 据此判定。
/// </summary>
public static class SmokeTest
{
    public const string ArgName = "--smoke-test";
    public const double TimeoutSeconds = 120;

    public static bool Armed { get; private set; }
    public static bool Finished { get; private set; }

    public static void ConfigureFromArgs()
    {
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            if (arg == ArgName)
            {
                Armed = true;
            }
        }
    }

    /// <summary>流程成功（进入游戏场景）调用；幂等。</summary>
    public static void Pass()
    {
        if (!Armed || Finished)
        {
            return;
        }
        Finished = true;
        GD.Print("[SmokeTest] PASS");
        ((SceneTree)Engine.GetMainLoop()).Quit(0);
    }

    /// <summary>流程失败调用。</summary>
    public static void Fail(string reason = "")
    {
        if (!Armed || Finished)
        {
            return;
        }
        Finished = true;
        GD.PushError($"[SmokeTest] FAIL: {reason}");
        ((SceneTree)Engine.GetMainLoop()).Quit(2);
    }

    /// <summary>Bootstrap 每帧检查：超时退出码 1。</summary>
    public static void TickTimeout(double delta)
    {
        if (!Armed || Finished)
        {
            return;
        }
        _elapsed += delta;
        if (_elapsed > TimeoutSeconds)
        {
            Finished = true;
            GD.PushError($"[SmokeTest] TIMEOUT after {TimeoutSeconds}s");
            ((SceneTree)Engine.GetMainLoop()).Quit(1);
        }
    }

    private static double _elapsed;

    public static void ResetForTests()
    {
        Armed = false;
        Finished = false;
        _elapsed = 0;
    }
}
