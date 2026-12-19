using System.Text.Json.Serialization;

namespace GameTemplate.Common;

/// <summary>
/// JSON 源生成器上下文：所有需要序列化的 POCO 都必须在这里登记。
/// 导出构建会裁剪反射，运行时反射序列化（JsonSerializer 默认反射模式）在导出后不可用——
/// 这是 Godot C# 导出最隐蔽的坑，从第一天就强制走源生成。
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = false)]
[JsonSerializable(typeof(PlayerSettingsData))]
[JsonSerializable(typeof(GameRegistry))]
[JsonSerializable(typeof(GameInfo))]
[JsonSerializable(typeof(GameUpdateManager.GameUpdateStateData))]
[JsonSerializable(typeof(SaveEnvelope))]
[JsonSerializable(typeof(HotUpdateConfig))]
[JsonSerializable(typeof(EnvironmentEntry))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(AudioManager.AudioSettingsData))]
[JsonSerializable(typeof(Games.Main.SampleData))]
[JsonSerializable(typeof(Games.Main.SampleDataV1))]
public partial class TemplateJsonContext : JsonSerializerContext;
