# GodotGameTemplate

**English** | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

A production-ready game engineering template built with **Godot 4.8 + C# (.NET 10)**, featuring a code-built lobby, transactional PCK hot-updates, encrypted multi-slot saves, localization, audio, diagnostics, editor tools, CI scripts, and the **GoWind UBA Analytics SDK**.

> **Container Model**: One codebase powers both **single-game** and **multi-game matrix** deployments. Switch modes simply by changing the number of entries in `game/configs/games.json` — zero code changes required. Assets, scenes, and configs hot-update via Godot's official **PCK** system.

---

## Table of Contents

- [Quick Start](#quick-start)
- [What's Included](#whats-included)
- [Directory Structure](#directory-structure)
- [Single-Game vs Multi-Game Mode](#single-game-vs-multi-game-mode)
- [Commands & Tools](#commands--tools)
- [Documentation](#documentation)
- [Requirements](#requirements)
- [Known Boundaries](#known-boundaries)
- [License](#license)

---

## Quick Start

### 1. Build & Verify

```bash
dotnet build          # or tools/ci.sh build
tools/ci.sh all       # build + pure logic tests + full smoke test
```

### 2. Open & Run in Godot

1. Install **Godot 4.8 (.NET edition)** and **.NET 10 SDK** (see [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md)).
2. Open this folder in Godot (first open builds the C# project automatically).
3. Press **F5** to enter the sample game (score, auto-save, level switch, return to hall).

### 3. Add a New Game Entry

Via editor menu **Project → Tools → New Game…**, or:

```bash
python tools/new_game.py racing "Speed Racing"
```

---

## What's Included

| Category | Capability | Key Files |
|---|---|---|
| **Bootstrap** | Manifest → signature → version gate → hall/game flow | `game/boot/Bootstrap.cs` |
| **Game Registry** | `games.json` definition, server manifest, and bundled fallback | `game/configs/games.json`, `game/common/Games/GameRegistry.cs` |
| **PCK Hot-Update** | Transactional download (staging → prev → swap), batch export (`--build-pcks`), PCK encryption | `game/common/Games/GameUpdateManager.cs`, `game/common/Debug/PckBuilder.cs` |
| **Security & Crypto** | RSA-SHA256 manifest verification (`Off`/`Warn`/`Enforce`), 3-tier key delivery | `game/common/Crypto/RegistrySignature.cs`, `CryptoKeyFetcher.cs` |
| **Save System** | AES-256-CBC + PBKDF2 encrypted saves, slots `0..99`, atomic `.tmp`+`.bak` recovery, migration | `game/common/Storage/SaveSystem.cs`, `Utilities/AtomicFile.cs` |
| **Settings & Localization** | Single-source `PlayerSettings`, hot-updatable `strings.<lang>.json` (`zh`/`en` built in) | `game/common/Settings/PlayerSettings.cs`, `game/common/Localization/` |
| **Gameplay Helpers** | EventBus (snapshot-safe), GameScope, additive GameFlow (epoch guard), AudioManager | `game/common/Events/`, `Scopes/`, `Games/GameFlow.cs`, `Audio/` |
| **Code-Built UI** | Game Hall, Patch UI, Settings Panel, System Menu (`Esc`), Result Panel, Virtual List, SafeArea | `game/home/`, `game/common/UI/` |
| **Platform & UBA** | Platform stubs (login/pay/analytics) + integrated GoWind UBA C# SDK | `game/common/Platform/`, `game/common/Platform/Uba/` |
| **Editor & CLI Tools** | Diagnostics, local server, scaffold, signing, env switcher, smoke test, CI | `addons/game_template/`, `tools/` |
| **Tests** | gdUnit4 pure logic + runtime suites (16 test files) | `Tests/` |

---

## Directory Structure

```text
├── addons/game_template/     # Embedded editor plugin (diagnostics, server, scaffold, signing)
├── game/
│   ├── boot/                 # Boot scene + Bootstrap autoload
│   ├── common/               # Framework: settings, l10n, save, update, UI, events, scope, UBA
│   ├── home/                 # Hall & shell UI (PatchUI, SettingsPanel, SystemMenu, ResultPanel)
│   ├── configs/              # games.json + hot_update_config.json
│   └── games/
│       └── main/             # Sample game (removable): scenes/ + scripts/ + audio/
├── docs/                     # Guides organized by reader role
├── tools/                    # CLI: ci.sh / deploy.py / new_game.py / player_smoke.py / serve_hotupdate.py
├── Tests/                    # gdUnit4 tests (16 files)
└── ServerOutput/             # Staged deploy output (gitignored)
```

---

## Single-Game vs Multi-Game Mode

| Mode | Entries in `games.json` | Behavior |
|---|---|---|
| Single-Game | `1` | Enters the game directly on startup |
| Matrix Hall | `≥ 2` | Shows hall list with version & download status |

---

## Commands & Tools

| Command | Purpose |
|---|---|
| `tools/ci.sh build` | Build C# solution |
| `tools/ci.sh all` | Build + logic tests + smoke test |
| `python tools/new_game.py <id> "Name"` | Scaffold a new game entry |
| `python tools/deploy.py` | Stage/upload PCK & manifest artifacts |
| `python tools/serve_hotupdate.py` | Local static HTTP server |

---

## Documentation

Full index: [docs/README.md](docs/README.md)

- [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md) — First run (10 minutes)
- [docs/GAME_DEV.md](docs/GAME_DEV.md) — Gameplay conventions and pitfalls
- [docs/HOTUPDATE_GUIDE.md](docs/HOTUPDATE_GUIDE.md) — PCK packaging, deployment, and hot-update verification
- [docs/CRYPTO.md](docs/CRYPTO.md) — PCK encryption, RSA-SHA256 signing, key delivery, and release checklist
- [docs/UBA_GUIDE.md](docs/UBA_GUIDE.md) — GoWind UBA SDK integration and usage

---

## Requirements

- **Godot 4.8 (.NET edition)** + **mono export templates** (`Godot_v4.8-stable_mono_export_templates.tpz`)
- **.NET 10 SDK**
- **Python 3** (optional, for CLI tools in `tools/`)

---

## Known Boundaries

- **C# logic is not hot-updated via PCK**: PCKs cover assets, scenes, and configs only. Updating C# requires shipping a new base binary (Godot engine limitation).

## License

MIT — see [LICENSE](LICENSE).
