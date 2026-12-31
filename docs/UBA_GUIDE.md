# GoWind UBA Analytics Guide

This template integrates the **GoWind UBA** C# SDK under `game/common/Platform/Uba/` and wires it through `PlatformService`.

## Key Files

- `game/common/Platform/Uba/UbaAnalytics.cs` — analytics facade
- `game/common/Platform/Uba/GodotUbaContextProvider.cs` — Godot runtime context provider
- `game/common/Platform/Uba/Client.cs`, `Batcher.cs`, `Config.cs`, `Transport.cs` — pure C# core

## Usage

Initialize `UbaAnalytics` with your collector endpoint, `appId`, and `appSecret` (keep production secrets out of source control). When unconfigured, tracking safely no-ops.

```csharp
UbaAnalytics.Track("level_pass", new Dictionary<string, string> { { "stage", "1-1" } });
```
