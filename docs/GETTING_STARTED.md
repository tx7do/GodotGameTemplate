# Getting Started (10 Minutes)

A quick walkthrough to get **GodotGameTemplate** running, understand the boot sequence, and start building your game.

## 0. Prerequisites (One-Time)

| Dependency | Version | Notes |
|---|---|---|
| Godot | **4.8 stable .NET edition** (mono) | Standard edition cannot run C# (`scoop install godot-mono`) |
| .NET SDK | **10.0+** (`dotnet --list-sdks`) | Required by Godot 4.8 |
| Python 3 | Any recent version | Used only by `tools/` (`cryptography` optional for RSA signing) |

> **Known upstream bug**: Godot 4.8's headless editor (`--headless --editor`) segfaults in some environments. Windowed editor and game mode (including `--headless -- --smoke-test`) are unaffected.

## 1. Open & Build

Import `project.godot` in Godot Project Manager:
1. Godot detects the C# project → click **Build** (or **Project → Tools → C# → Build**).
2. Output: `bin/Debug/net10.0/GameTemplate.dll`.

CLI equivalent: `dotnet build`.

## 2. Run

Press **F5** (main scene `game/boot/boot.tscn`). You will enter the sample game (`game/games/main/`):
- Score button (auto-saves), Previous/Next level (`GameFlow`), Save slots `0/1/2`, System Menu (`Esc` → confirm return to hall), and Settings (SFX / FPS / language / clear cache).

## 3. Boot Sequence (`Bootstrap.RunFlow`)

```text
1. Load config (hot_update_config.json: env, signature policy, keys)
2. Load manifest: bundled games.json → remote games.json (10s timeout fallback)
   + RSA signature verification (Off / Warn / Enforce) + 3-tier key delivery
3. Maintenance gate (registry.maintenance)
4. Force-update gate (minAppVersion)
5. Mount ready PCK patches (done in _EnterTree; remote games download on demand)
6. Enter directly (1 game) or show Matrix Hall (≥ 2 games)
```

## 4. Test a Local Hot-Update Server (Optional)

```bash
python tools/deploy.py --apply      # Generates ServerOutput/games.json
python tools/serve_hotupdate.py     # Serves http://127.0.0.1:8080
```

## 5. Create Your First Game

```bash
python tools/new_game.py my_game "My Game"
```

Or via editor menu **Project → Tools → New Game…**.

## 6. Export (Windows)

1. Install **mono export templates**: **Editor → Manage Export Templates**.
2. Run `tools/ci.sh export` (exports to `Build/Windows/` and runs smoke test), or export manually from **Project → Export**.

> Avoid `--headless --export-release` due to the Godot 4.8 upstream segfault; use windowed mode or CI.

## 7. Pre-Release Checklist

- [ ] `tools/ci.sh all` is green
- [ ] Diagnostics report no errors
- [ ] Signature policy ≥ `Warn` and public key embedded
- [ ] Server manifest signed and `maintenance = false`
- [ ] `app_update_url` and `min_app_version` configured as needed

## Next Steps

- Gameplay → [GAME_DEV.md](GAME_DEV.md)
- PCK hot-updates & deployment → [HOTUPDATE_GUIDE.md](HOTUPDATE_GUIDE.md)
- Security & encryption → [CRYPTO.md](CRYPTO.md)
- GoWind UBA analytics → [UBA_GUIDE.md](UBA_GUIDE.md)
