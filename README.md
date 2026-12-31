# GodotGameTemplate (Godot 4 .NET)

**English** | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

A ready-to-build game engineering template built with **Godot 4.8 + C# (.NET 10)**. Out of the box you get a working lobby, game flow, saving, audio, localization, PCK hot-updates, diagnostics, and CI scripts. Put all gameplay code inside `game/games/<gameId>/`.

> **Key Idea**: One codebase powers both **single-game** and **multi-game matrix** modes — controlled solely by the number of entries in `game/configs/games.json` with zero code changes. Assets, scenes, and configs hot-update via Godot's official **PCK** system.

---

## Quick Start (30 Seconds)

1. Install **Godot 4.8 (.NET edition)** and **.NET 10 SDK** (see [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md)).
2. Open this folder in Godot (first open builds the C# project automatically).
3. Press **F5** to launch the sample game (score, auto-save, level switch, return to hall).

```bash
dotnet build          # or tools/ci.sh build
tools/ci.sh all       # build + pure logic tests + full smoke test
```

---

## What's Included

| Capability | Location |
|---|---|
| Bootstrap flow (manifest → signature → version gate → hall/game) | `game/boot/Bootstrap.cs` |
| Game registry (`games.json` + loader) | `game/configs/games.json` + `game/common/Games/GameRegistry.cs` |
| Transactional PCK downloader (staging → prev → swap) | `game/common/Games/GameUpdateManager.cs` |
| Manifest RSA-SHA256 verification (`Off` / `Warn` / `Enforce`) | `game/common/Crypto/RegistrySignature.cs` |
| 3-tier key delivery (Server → Registry → Embedded) | `game/common/Crypto/CryptoKeyFetcher.cs` |
| Code-built Game Hall UI (zero prefabs) | `game/home/GameHallUI.cs` |
| Patch progress / force-update / maintenance UI | `game/home/PatchUI.cs` |
| Settings Panel (SFX / vibration / FPS / language / cache clear) | `game/home/SettingsPanel.cs` |
| System Menu (`Esc`: Resume / Settings / Exit with confirmation) | `game/home/SystemMenu.cs` |
| Encrypted Save System (AES-256-CBC + PBKDF2, slots `0..99`, migration) | `game/common/Storage/SaveSystem.cs` |
| Atomic file write (`.tmp` + `.bak` recovery) | `game/common/Utilities/AtomicFile.cs` |
| Player Settings (single source of truth + `Changed` event) | `game/common/Settings/PlayerSettings.cs` |
| Localization (table + fallback + events, built-in `zh`/`en`, hot-updatable) | `game/common/Localization/` |
| Type-safe EventBus (snapshot-safe iteration) | `game/common/Events/EventBus.cs` |
| GameScope cleanup & additive `GameFlow` (epoch race-guard) | `game/common/Scopes/GameScope.cs`, `game/common/Games/GameFlow.cs` |
| Audio Manager (BGM fade, SFX, persistent volume) | `game/common/Audio/AudioManager.cs` |
| Code UI Builder (CJK fonts, panels, progress bar, SafeArea) | `game/common/UI/UiBuilder.cs` |
| Platform abstraction (login/pay/analytics stubs) | `game/common/Platform/` |
| Result Panel, Virtual List, Perf Demo & generated sample audio | `game/home/ResultPanel.cs`, `VirtualList.cs`, `game/games/main/` |
| Multi-game PCK batch exporter & PCK encryption | `game/common/Debug/PckBuilder.cs` |
| Editor tools plugin (Diagnostics / Server / Scaffold / Sign / Env / Smoke) | `addons/game_template/` |
| CLI tools (`ci.sh`, `deploy.py`, `new_game.py`, `player_smoke.py`, `serve_hotupdate.py`) | `tools/` |
| Unit tests (gdUnit4 pure logic + runtime suites) | `Tests/` |

---

## Multi-Game Matrix

| Mode | Condition | Behavior |
|---|---|---|
| Single-Game | 1 entry in `games` | Enters the game directly on startup |
| Matrix Hall | ≥ 2 entries in `games` | Shows hall list with version & download status |

Create a new game via **Project → Tools → New Game…** or:

```bash
python tools/new_game.py <id> "Display Name"
```

---

## Directory Layout

```text
├── addons/game_template/     # Embedded editor plugin (diagnostics, server, scaffold, signing)
├── game/
│   ├── boot/                 # Boot scene + Bootstrap autoload
│   ├── common/               # Framework: settings, l10n, save, update, UI, events, scope
│   ├── home/                 # Hall & shell UI (PatchUI, SettingsPanel, SystemMenu)
│   ├── configs/              # games.json + hot_update_config.json
│   └── games/
│       └── main/             # Sample game (removable): scenes/ + scripts/
├── docs/                     # Guides organized by reader role
├── tools/                    # CLI: ci.sh / deploy.py / new_game.py / player_smoke.py / serve_hotupdate.py
├── Tests/                    # gdUnit4 tests
└── ServerOutput/             # Staged deploy output (gitignored)
```

---

## Documentation

Full index: [docs/README.md](docs/README.md)

- [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md) — First run (10 minutes)
- [docs/GAME_DEV.md](docs/GAME_DEV.md) — Gameplay conventions and pitfalls
- [docs/HOTUPDATE_GUIDE.md](docs/HOTUPDATE_GUIDE.md) — PCK packaging, deployment, and hot-update verification
- [docs/CRYPTO.md](docs/CRYPTO.md) — Encryption, signing, keys, and release checklist

---

## Known Boundaries

- **C# logic is not hot-updated via PCK**: PCKs carry assets, scenes, and configs only. Updating C# requires shipping a new base binary (this is an engine boundary in Godot).
- Export templates must be the **mono (.NET)** variant (`Godot_v4.8-stable_mono_export_templates.tpz`).

## License

MIT — see [LICENSE](LICENSE).
