using Godot;

namespace GameTemplate.Common;

/// <summary>环境条目：一个名字对应一个服务器根地址。（独立文件：Godot C# 要求类名与文件名一致）</summary>
public partial class EnvironmentEntry : Resource
{
    [Export] public string Name { get; set; } = "";
    [Export] public string BaseUrl { get; set; } = "";
}
