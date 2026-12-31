# Game Development Guide

A practical reference for writing gameplay code inside **GodotGameTemplate**: where code lives, how to compose framework pieces, and what pitfalls to avoid.

## Where Code Lives

```text
game/games/<your_game_id>/
├── scenes/game.tscn        # Entry scene (fixed name, registered in games.json)
├── scenes/levels/*.tscn    # Level scenes (switched via GameFlow)
└── scripts/*.cs            # Gameplay logic (C# updates ship with the base binary)
```

Create a new game via the editor menu or `python tools/new_game.py <id> "Name"`.

**Naming conventions**:
- C# class name must match the filename and be `partial` (Godot requirement).
- Namespace: `GameTemplate.Games.<PascalId>`.
- Use your own localization key prefix (e.g. `ui.mygame.*`).

## Entry & Exit Contract

- Root script of `scenes/game.tscn` is your `GameEntry` (`_Ready` starts the game).
- To exit back to the hall, **always call `GameRuntime.RequestReturnToHall()`** instead of switching scenes directly.
- Session services (audio, system menu, background watcher) are attached via `Ensure(this)`.

## Framework Quick Reference

| Need | Usage |
|---|---|
| Global events | `EventBus.Publish(new XxxEvent(...))` / `Subscribe<T>()` (snapshot-safe) |
| Switch level | `_ = GameFlow.LoadLevel("res://game/games/<id>/scenes/levels/level2.tscn")` |
| Save / load | `SaveSystem.Save<T>(key, data)` / `Load<T>(key)` / `SaveVersioned` / `LoadVersioned` |
| Save slots | `SaveSystem.SwitchSlot(1)` (`0` = default, `1..99` = `slot_N`) |
| Settings | `GameSettings.Music` etc., subscribe to `GameSettings.Changed` |
| Haptics / Back key | `Haptics.Vibrate(40)`, `BackKey.PressedThisFrame` |
| Audio | `AudioManager.Ensure(this).PlayBgm(path)` / `PlaySfx(path)` / `SetVolumes(bgm, sfx)` |
| Object pool | `new NodePool(PackedScene)` → `Get()` / `Release(node)` |
| Virtual list | `VirtualList.SetData(items, rowHeight, bind)` |
| Result panel | `ResultPanel.ShowResult(...)` |
| Code UI | `UiBuilder.CreateLabel` / `CreateButton` / `CreatePanel` / `CreateProgressBar` |
| Tween | Use Godot's built-in `CreateTween()` |
| Loading overlay | `LoadingOverlay.Ensure(parent).Show("key")` / `Hide()` |

## Saving (Source-Generated JSON)

```csharp
SaveSystem.Save("progress", new ProgressData { Score = 10 });
var p = SaveSystem.Load<ProgressData>("progress");

SaveSystem.SaveVersioned("progress", data, 2);
var p2 = SaveSystem.LoadVersioned<ProgressData>("progress", 2, (fromVersion, json) =>
    fromVersion == 1 ? UpgradeV1ToV2(json) : null);
```

Register every new POCO in `game/common/TemplateJsonContext.cs` (`[JsonSerializable(typeof(X))]`) — reflection-based JSON serialization breaks after export trimming.

## Localization

Default `zh`/`en` tables live in `DefaultLocalization.cs`. Hot-updatable strings can be placed as `strings.<lang>.json` in `game/games/<id>/i18n/` and loaded via:

```csharp
LocalizationFiles.LoadDirectory("res://game/games/<id>/i18n");
```

## Platform Abstraction

Login, payments, and analytics go through `PlatformService` (automatically selects Stub / Android / Steam):

```csharp
PlatformService.ReportEvent("level_complete", new() { ["level"] = "2" });
var uid = await PlatformService.LoginAsync();
```

## Pause & System Menu

`Esc` (or Android back) toggles `SystemMenu` (`GamePause.Pause()` pauses the scene tree and mutes the master bus). Backgrounding auto-pauses via `GamePauseWatcher`; returning to the foreground does **not** auto-resume. Set `ProcessMode = ProcessModeEnum.Always` on UI that must remain interactive while paused.

## Common Pitfalls

1. **Export trimming breaks reflection**: Use `TemplateJsonContext` source-generated JSON and explicit factories.
2. **Class name = filename and `partial`**: Required for all `GodotObject` subclasses (`GD0001`).
3. **`Call` / `CallDeferred` use `snake_case`**: Prefer typed C# APIs over string routing.
4. **Struct properties cannot be mutated in place**: Use `Position = Position with { X = 1 }`.
5. **Node lifecycle**: Use `QueueFree()` for active nodes and check `GodotObject.IsInstanceValid(n)`.
6. **Pure C# tests must never touch Godot APIs**: Inject engine paths explicitly (`GameUpdateManager.Configure(cacheRoot)`).
7. **PCK override timing**: Already-cached resources are not overwritten; patches mount before entering the game scene.
8. **Godot 4.8 headless editor segfault**: Avoid `--headless --editor` in CI; use game mode `--headless -- --smoke-test`.

## Testing

```bash
tools/ci.sh test-pure        # Fast pure-logic suite (no engine)
tools/ci.sh test-runtime     # Runtime suite (requires GODOT_BIN)
```
