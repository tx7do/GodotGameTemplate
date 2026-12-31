# GodotGameTemplate（Godot 4 .NET ゲーム開発テンプレート）

[English](README.md) | [简体中文](README.zh-CN.md) | **日本語**

**Godot 4.8 + C#（.NET 10）** をベースにした、すぐに開発を始められるゲームフレームワークテンプレートです。ロビー、トランザクショナル PCK ホットアップデート、暗号化マルチスロットセーブ、多言語対応、オーディオ、診断ツール、エディタプラグイン、CI スクリプト、**GoWind UBA 分析 SDK** を標準搭載しています。

> **コンテナモデル**：1 つのコードベースで「単一ゲーム」と「マルチゲームマトリクス」の両方に対応します。`game/configs/games.json` のエントリ数を変えるだけで切り替わり、コード変更は不要です。

---

## 目次

- [クイックスタート](#クイックスタート)
- [主な収録機能](#主な収録機能)
- [ディレクトリ構成](#ディレクトリ構成)
- [シングルゲーム vs マルチゲーム](#シングルゲーム-vs-マルチゲーム)
- [ドキュメント](#ドキュメント)
- [動作要件](#動作要件)
- [ライセンス](#ライセンス)

---

## クイックスタート

```bash
dotnet build          # または tools/ci.sh build
tools/ci.sh all       # ビルド + ロジックテスト + スモークテスト
```

1. **Godot 4.8 (.NET 版)** と **.NET 10 SDK** をインストール。
2. 本ディレクトリを Godot で開き、**F5** でサンプルゲームを起動。
3. 新規ゲームは **Project → Tools → New Game…** または `python tools/new_game.py racing "Speed Racing"`。

---

## 主な収録機能

| カテゴリ | 機能 | 主なファイル |
|---|---|---|
| **ブート & マニフェスト** | 起動フロー、`games.json`、トランザクショナル PCK 更新 | `game/boot/Bootstrap.cs`, `game/common/Games/` |
| **セキュリティ** | RSA-SHA256 署名検証、3 段階鍵配信、PCK 暗号化 | `game/common/Crypto/`, `PckBuilder.cs` |
| **セーブ / 設定 / 多言語** | AES-256-CBC セーブ（`0..99`）、原子書込、`zh`/`en` | `Storage/`, `Settings/`, `Localization/` |
| **UI & ゲーム基盤** | ロビー、設定、システムメニュー（`Esc`）、EventBus、GameScope、Audio | `game/home/`, `game/common/` |
| **プラットフォーム & UBA** | プラットフォーム抽象 + GoWind UBA C# SDK | `game/common/Platform/Uba/` |
| **ツール & テスト** | エディタプラグイン、CLI ツール、gdUnit4（16 ファイル） | `addons/game_template/`, `tools/`, `Tests/` |

---

## ディレクトリ構成

```text
├── addons/game_template/     # エディタプラグイン
├── game/
│   ├── boot/                 # Bootstrap
│   ├── common/               # フレームワーク & UBA
│   ├── home/                 # ロビー / シェル UI
│   ├── configs/              # games.json / hot_update_config.json
│   └── games/main/           # サンプルゲーム（削除可）
├── docs/                     # ドキュメント
├── tools/                    # CLI スクリプト
└── Tests/                    # gdUnit4 テスト（16 ファイル）
```

---

## シングルゲーム vs マルチゲーム

| モード | `games.json` エントリ数 | 動作 |
|---|---|---|
| シングルゲーム | `1` | 直接開始 |
| マルチゲーム | `≥ 2` | ロビー一覧を表示 |

---

## ドキュメント

インデックス：[docs/README.md](docs/README.md)

- [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md)
- [docs/GAME_DEV.md](docs/GAME_DEV.md)
- [docs/HOTUPDATE_GUIDE.md](docs/HOTUPDATE_GUIDE.md)
- [docs/CRYPTO.md](docs/CRYPTO.md)
- [docs/UBA_GUIDE.md](docs/UBA_GUIDE.md)

---

## 動作要件

- **Godot 4.8 (.NET 版)** + **mono エクスポートテンプレート**
- **.NET 10 SDK**
- **Python 3**（任意）

## ライセンス

MIT — [LICENSE](LICENSE) を参照してください。
