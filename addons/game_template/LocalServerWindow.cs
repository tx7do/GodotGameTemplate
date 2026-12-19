using System.Collections.Concurrent;
using Godot;
using GameTemplate.Common;

namespace GameTemplate.EditorTools;

/// <summary>
/// 本地热更服务器窗口：端口/根目录/启停按钮 + 请求日志。
/// 日志由网络线程投递到队列，_Process 刷回 UI（避免跨线程触碰节点）。
/// </summary>
[Tool]
public sealed partial class LocalServerWindow : Window
{
    private readonly HotUpdateLocalServer _server = new();
    private readonly ConcurrentQueue<string> _pendingLogs = new();

    private LineEdit _portEdit = null!;
    private Button _toggleButton = null!;
    private Label _statusLabel = null!;
    private Label _logLabel = null!;

    public LocalServerWindow()
    {
        Title = "本地热更服务器";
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

        var row = UiBuilder.CreateHBox(vbox, 8);
        UiBuilder.CreateLabel(row, "端口", 15);
        _portEdit = new LineEdit { Text = "8080", CustomMinimumSize = new Vector2(80, 0) };
        UiBuilder.CjkFontApply(_portEdit, 15);
        row.AddChild(_portEdit);
        _toggleButton = UiBuilder.CreateButton(row, "启动", 15, Toggle);
        UiBuilder.CreateLabel(row, "根目录", 15);
        var dirLabel = UiBuilder.CreateLabel(row, ProjectSettings.GlobalizePath("res://ServerOutput"), 13, UiBuilder.TextMuted);
        _ = dirLabel;

        _statusLabel = UiBuilder.CreateLabel(vbox, "未启动", 14, UiBuilder.TextMuted);

        var scroll = new ScrollContainer();
        scroll.SizeFlagsVertical = Control.SizeFlags.Expand;
        scroll.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        vbox.AddChild(scroll);
        _logLabel = UiBuilder.CreateLabel(scroll, "", 12, UiBuilder.TextMuted, autowrap: true);
        _logLabel.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        _logLabel.CustomMinimumSize = new Vector2(600, 300);
    }

    private void Toggle()
    {
        if (_server.Running)
        {
            _server.StopServer();
        }
        else
        {
            if (!int.TryParse(_portEdit.Text, out var port) || port is <= 0 or > 65535)
            {
                Log("端口无效");
                return;
            }
            var rootDir = ProjectSettings.GlobalizePath("res://ServerOutput");
            Directory.CreateDirectory(rootDir);
            _server.Start(port, rootDir, Log);
        }
        _toggleButton.Text = _server.Running ? "停止" : "启动";
        _statusLabel.Text = _server.Running
            ? $"服务中：http://127.0.0.1:{_server.Port}/（客户端环境填 dev 即可连上）"
            : "未启动";
    }

    private void Log(string message)
    {
        _pendingLogs.Enqueue($"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    public override void _Process(double delta)
    {
        while (_pendingLogs.TryDequeue(out var line))
        {
            _logLabel.Text += line + "\n";
        }
    }

    public override void _ExitTree()
    {
        _server.StopServer();
    }

    /// <summary>供冒烟流程等外部复用。</summary>
    public void StopServer() => _server.StopServer();
}
