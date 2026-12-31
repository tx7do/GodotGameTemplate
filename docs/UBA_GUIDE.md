# GoWind UBA 埋点接入指南

本模板已在 `game/common/Platform/Uba/` 集成 **GoWind UBA** C# SDK，并通过 `PlatformService` 接入。

## 关键文件

- `game/common/Platform/Uba/UbaAnalytics.cs` — 埋点门面
- `game/common/Platform/Uba/GodotUbaContextProvider.cs` — Godot 运行时上下文提供器
- `game/common/Platform/Uba/Client.cs`、`Batcher.cs`、`Config.cs`、`Transport.cs` — 纯 C# 核心层

## 使用方式

使用你的 collector 地址、`appId`、`appSecret` 初始化 `UbaAnalytics`（请勿将生产密钥提交到版本库）。未配置时埋点调用自动降级为 no-op。

```csharp
UbaAnalytics.Track("level_pass", new Dictionary<string, string> { { "stage", "1-1" } });
```
