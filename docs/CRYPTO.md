# Security & Release Checklist (`CRYPTO`)

For engineers handling security, signing, and release readiness. Covers save encryption, manifest signing, 3-tier key delivery, PCK encryption, and the pre-release checklist.

## Positioning

The security features in this template are designed to **prevent casual tampering and accidental mis-deployments**, not to stop determined reverse engineering. Any key or public key shipped inside a client binary can eventually be extracted.

## Save Encryption (Optional, Disabled by Default)

- **Algorithm**: AES-256-CBC (PKCS7) with a random IV; key derived from the passphrase via PBKDF2-HMAC-SHA256 (10,000 iterations, salt = `GodotGameTemplate.Save`).
- **Format**: `GTS1` (4B magic) + `IV` (16B) + `ciphertext`. Files without the magic header are treated as plaintext JSON.
- **Enable**: `SaveSystem.SetEncryptionKey(passphrase)` (typically fed from 3-tier key delivery in `Bootstrap`).
- **Compatibility**: Affects only **new writes**; legacy plaintext saves remain readable and upgrade to encrypted on the next save. Corrupted primary files recover from `.bak`.
- **Self-check**: `SaveSystemTests.Encryption_RoundTrips`.

## Manifest Signing (RSA-SHA256)

- **Generate keys**: Editor menu **Generate Signing Keypair** → creates `tools/signing/private.pem` (PKCS#8, gitignored) and `public.pem`. The public key is written into `hot_update_config.json`.
- **Payload**: Manifest JSON with the `signature` field removed (System.Text.Json source-generated serialization with fixed property order).
- **Policies** (`hot_update_config.json` → `policy`):
  | Policy | Behavior |
  |---|---|
  | `Off` | Skip verification (local dev only) |
  | `Warn` | Default; logs a warning and continues |
  | `Enforce` | Rejects invalid remote manifests and falls back to the bundled manifest |
- **CLI signing**: `python tools/deploy.py --sign-key tools/signing/private.pem --apply` (requires `pip install cryptography`) or via the editor menu.

## 3-Tier Key Delivery

| Tier | Source | Best For |
|---|---|---|
| 1. Server | `{server}/crypto.key` | Instant rotation |
| 2. Manifest | `games.json` → `crypto_key` | Distributed alongside manifests |
| 3. Embedded | Config `embedded_crypto_key` | Offline fallback |

`CryptoKeyFetcher` uses the highest available tier and returns `null` if all are missing (saves stay plaintext). Fetch failures never block startup.

## PCK Encryption (Hot-Update Packs)

- **Algorithm**: Godot export-level AES-256 (`PckPacker` per-file encryption).
- **Key file**: `game/configs/pck_encryption_key.txt` (64 hex chars, **gitignored**). Generate via the editor menu.
- **Important constraint**: The decryption key is baked into the exported base engine binary (`encryption/encryption_key` in `project.godot` is read once at boot; runtime injection does not work):
  1. `ci.sh export` automatically injects the key into `project.godot` → exports → restores the file.
  2. `ci.sh pcks` encrypts hot-update PCKs using the same key file.
  3. **Rotating the key requires republishing the base binary.**

## Release Checklist

**Environment**
- [ ] Godot 4.8 .NET edition + .NET 10 SDK installed
- [ ] `prod` `BaseUrl` configured
- [ ] `tools/ci.sh all` is green

**Manifest**
- [ ] `games.json` parses cleanly and every entry scene exists
- [ ] Server manifest entries include `pck`, `md5`, and `size`
- [ ] Server manifest `version` updated to the release timestamp

**Local Cache**
- [ ] No partial PCK warnings in Diagnostics
- [ ] Leftover `staging`/`prev` files cleared

**Pre-release**
- [ ] Signature policy ≥ `Warn`; public key set when `Enforce`
- [ ] Server manifest signed (`signature` non-empty)
- [ ] `maintenance = false`
- [ ] `min_app_version` configured (or intentionally blank)
- [ ] At least one key delivery tier configured if save encryption is required
