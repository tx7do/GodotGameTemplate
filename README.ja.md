# GodotGameTemplate（Godot 4 .NET ゲーム開発テンプレート）

[English](README.md) | [简体中文](README.zh-CN.md) | **日本語**

**Godot 4.8 + C#（.NET 10）** をベースにした、すぐに開発を始められるゲームフレームワークテンプレートです。ロビー、ゲーム進行、セーブ、オーディオ、多言語対応、PCK ホットアップデート、診断ツール、CI スクリプトを標準搭載しています。

> **コンテナモデル**：1 つのコードベースで「単一ゲーム」と「マルチゲームマトリクス」の両方に対応します。`game/configs/games.json` のエントリ数を変えるだけで切り替わり、コード変更は不要です。

## クイックスタート（30 秒）

1. **Godot 4.8 (.NET 版)** と **.NET 10 SDK** をインストール（[docs/GETTING_STARTED.md](docs/GETTING_STARTED.md) 参照）
2. Godot で本ディレクトリを開く（初回は C# プロジェクトを自動ビルド）
3. **F5** でサンプルゲームを起動（スコア・自動セーブ・ステージ切替・ロビー復帰）

```bash
dotnet build          # または tools/ci.sh build
tools/ci.sh all       # ビルド + ロジックテスト + スモークテスト
```

## 主な収録機能

| 機能 | 場所 |
|---|---|
| ブートストラップ（マニフェスト→署名検証→ゲート→ロビー/ゲーム） | `game/boot/Bootstrap.cs` |
| ゲームマニフェスト & トランザクショナル PCK ダウンローダ | `game/common/Games/` |
| RSA-SHA256 署名検証 & 3 段階鍵配信 | `game/common/Crypto/` |
| ロビー / パッチ進捗 / 設定パネル / システムメニュー（`Esc`） | `game/home/` |
| AES-256-CBC 暗号化セーブ（`0..99` スロット）& アトミック書込 | `game/common/Storage/`, `AtomicFile.cs` |
| プレイヤー設定 / 多言語（`zh`/`en`、PCK ホットアップデート可） | `Settings/`, `Localization/` |
| イベントバス / スコープ / `GameFlow` / オーディオ / UI ビルダー | `game/common/` |
| PCK バッチ出力 & 暗号化 / エディタプラグイン / CLI ツール | `PckBuilder.cs`, `addons/game_template/`, `tools/` |
| gdUnit4 単体テスト | `Tests/` |

## ドキュメント

インデックス：[docs/README.md](docs/README.md)

- [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md) — 環境構築と初回起動
- [docs/GAME_DEV.md](docs/GAME_DEV.md) — 開発規約と注意点
- [docs/HOTUPDATE_GUIDE.md](docs/HOTUPDATE_GUIDE.md) — PCK パッケージングとデプロイ
- [docs/CRYPTO.md](docs/CRYPTO.md) — 暗号化・署名・鍵管理

## 注意点

- **C# ロジック自体は PCK ホットアップデート対象外**です（アセット・シーン・設定のみ）。
- エクスポートテンプレートは必ず **mono (.NET) 版**を使用してください。

## ライセンス

MIT — [LICENSE](LICENSE) を参照してください。
