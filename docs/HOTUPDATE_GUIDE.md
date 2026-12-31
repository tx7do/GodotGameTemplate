# Hot-Update & Operations Guide

For engineers handling PCK packaging, deployment, and hot-update verification.

## Architecture Overview

```text
            ┌─ Base Package (exe + base pck + GameTemplate.dll) ───────────┐
 Client     │ Bootstrap (_EnterTree: mounts cached patch PCKs)             │
            │   └→ RunFlow: fetch manifest → verify → maintenance/minApp   │
            │        → download PCK transactionally → LoadResourcePack     │
            └──────────────┬───────────────────────────────────────────────┘
                           │ HTTP (dev = http://127.0.0.1:8080)
                    ┌──────▼───────────────────────────┐
 Server / CDN       │ /games.json   manifest + sig     │
                    │ /pcks/<id>.pck per-game PCK      │
                    │ /crypto.key   key delivery T1    │
                    └──────────────────────────────────┘
```

## Four Version Numbers

| Version | Location | Updated By |
|---|---|---|
| App version | `project.godot` → `config/version` | Base binary release |
| Manifest version | Server `games.json` → `version` (UTC timestamp) | `tools/deploy.py` |
| Game version | Entry `version` | Developer when PCK content changes |
| Minimum App version | Server manifest `min_app_version` | Force-update gate (empty = disabled) |

## Three `games.json` Roles

| Path | Role | Maintained By |
|---|---|---|
| `game/configs/games.json` | Definition & local dev fallback | Developers |
| `ServerOutput/games.json` | Server manifest (adds version, md5, size, signature, maintenance) | `tools/deploy.py` |
| `game/configs/games.builtin.json` | Bundled fallback (gitignored, copied before export) | `tools/deploy.py` |

## Everyday Hot-Update Workflow (Assets / Scenes / Configs)

1. Update content under `game/games/<id>/` (without changing C#).
2. Bump the game's `version` in `game/configs/games.json`.
3. Export PCKs: `tools/ci.sh pcks` (writes `ServerOutput/pcks/<id>.pck` with MD5/size).
4. Generate & sign manifest:
   ```bash
   python tools/deploy.py --apply [--min-app-version x.y.z] [--sign-key tools/signing/private.pem]
   ```
5. Upload **PCKs first**, then upload **`games.json` last**.
6. Restart the client to verify download and mounting.

> **C# changes never go into PCKs** — ship a new base binary whenever `.cs` files change.

## Editor Menu (`Project → Tools`)

| Item | Purpose |
|---|---|
| Diagnostics | 4-section check: Environment / Manifest / Local Cache / Pre-release |
| Local HotUpdate Server | Built-in C# `HttpListener` serving `ServerOutput/` |
| New Game… | Scaffolds a new game entry |
| Signing: Generate Keypair / Sign Manifest | RSA-2048 (`tools/signing/`, gitignored) |
| Switch Env → `dev` / `prod` | Updates `hot_update_config.json` |
| Clear HotUpdate Cache | Clears `user://cache` (preserves saves) |
| Run Smoke Test | Starts local server + runs `--smoke-test` |

## Troubleshooting

- **Patch UI fails to download**: Check for 404s (missing PCK in `ServerOutput/pcks/`) or MD5 mismatch (re-run `deploy.py`).
- **Signature warning**: Manifest was modified without re-signing, or public/private keys do not match.
- **Stuck in local mode**: Ensure the local server is running and `dev` URL is reachable within 10 seconds.
