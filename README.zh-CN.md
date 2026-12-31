# GodotGameTemplate（Godot 4 .NET 游戏工程模板）

[English](README.md) | **简体中文** | [日本語](README.ja.md)

基于 **Godot 4.8 + C#（.NET 10）** 的可直接开工的游戏工程模板，内置代码构建大厅、事务化 PCK 热更、加密多槽存档、多语言、音频、诊断台、编辑器工具、CI 脚本以及 **GoWind UBA 埋点 SDK**。

> **容器模型**：单游戏与多游戏矩阵共用同一份代码，形态只由 `game/configs/games.json` 的条目数决定，零代码改动。资源与关卡走 Godot 官方 **PCK** 机制热更。

---

## 目录

- [快速开始](#快速开始)
- [内置能力一览](#内置能力一览)
- [目录结构](#目录结构)
- [单游戏 vs 多游戏模式](#单游戏-vs-多游戏模式)
- [常用命令](#常用命令)
- [文档导航](#文档导航)
- [环境要求](#环境要求)
- [已知边界](#已知边界)
- [许可](#许可)

---

## 快速开始

### 1. 构建与验证

```bash
dotnet build          # 或 tools/ci.sh build
tools/ci.sh all       # 构建 + 纯逻辑测试 + 全链路冒烟
```

### 2. 打开并运行

1. 安装 **Godot 4.8（.NET 版）** 与 **.NET 10 SDK**（见 [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md)）。
2. 用 Godot 打开本目录（首次自动构建 C# 工程）。
3. 按 **F5** 进入示例游戏（加分、自动存档、切关、返回大厅）。

### 3. 新建子游戏

编辑器菜单 **Project → Tools → 新建游戏…**，或命令行：

```bash
python tools/new_game.py racing "极速赛车"
```

---

## 内置能力一览

| 分类 | 能力 | 关键文件 |
|---|---|---|
| **引导流程** | 清单 → 验签 → 门禁 → 进大厅/游戏 | `game/boot/Bootstrap.cs` |
| **游戏清单** | `games.json` 定义、服务器清单与内置兜底 | `game/configs/games.json`、`game/common/Games/GameRegistry.cs` |
| **PCK 热更** | 事务化下载（staging→prev→swap）、批量导出（`--build-pcks`）、PCK 加密 | `game/common/Games/GameUpdateManager.cs`、`game/common/Debug/PckBuilder.cs` |
| **安全与加密** | RSA-SHA256 清单验签（`Off`/`Warn`/`Enforce`）、三级密钥下发 | `game/common/Crypto/RegistrySignature.cs`、`CryptoKeyFetcher.cs` |
| **存档系统** | AES-256-CBC + PBKDF2 加密存档、槽位 `0..99`、原子写与备份恢复、版本迁移 | `game/common/Storage/SaveSystem.cs`、`Utilities/AtomicFile.cs` |
| **设置与多语言** | 单一数据源 `PlayerSettings`、可热更 `strings.<lang>.json`（预置 `zh`/`en`） | `game/common/Settings/PlayerSettings.cs`、`game/common/Localization/` |
| **玩法基础设施** | EventBus（快照遍历）、GameScope、Additive GameFlow（epoch 防竞态）、AudioManager | `game/common/Events/`、`Scopes/`、`Games/GameFlow.cs`、`Audio/` |
| **代码构建 UI** | 大厅、补丁 UI、设置面板、系统菜单（`Esc`）、结算面板、虚拟列表、安全区 | `game/home/`、`game/common/UI/` |
| **平台与 UBA** | 平台抽象（登录/支付/埋点）+ 内置 GoWind UBA C# SDK | `game/common/Platform/`、`game/common/Platform/Uba/` |
| **编辑器与 CLI** | 诊断台、本地服、脚手架、签名、切环境、冒烟、CI | `addons/game_template/`、`tools/` |
| **单元测试** | gdUnit4 纯逻辑 + 运行时套（16 个测试文件） | `Tests/` |

---

## 目录结构

```text
├── addons/game_template/     # 内嵌编辑器插件（诊断台/服务器/脚手架/签名）
├── game/
│   ├── boot/                 # 引导场景 + Bootstrap(autoload)
│   ├── common/               # 框架层：设置/本地化/存档/更新/UI/事件/清场/UBA
│   ├── home/                 # 大厅与主包 UI（PatchUI/SettingsPanel/SystemMenu/ResultPanel）
│   ├── configs/              # games.json + hot_update_config.json
│   └── games/
│       └── main/             # 示例游戏（可删）：scenes/ + scripts/ + audio/
├── docs/                     # 按读者分的文档
├── tools/                    # CLI：ci.sh / deploy.py / new_game.py / player_smoke.py / serve_hotupdate.py
├── Tests/                    # gdUnit4 测试（16 个文件）
└── ServerOutput/             # 部署产物（gitignore）
```

---

## 单游戏 vs 多游戏模式

| 模式 | `games.json` 条目数 | 行为 |
|---|---|---|
| 单游戏 | `1` | 启动后自动直进该游戏 |
| 矩阵大厅 | `≥ 2` | 显示大厅列表、版本与下载状态 |

---

## 常用命令

| 命令 | 说明 |
|---|---|
| `tools/ci.sh build` | 构建 C# 工程 |
| `tools/ci.sh all` | 构建 + 纯逻辑测试 + 全链路冒烟 |
| `python tools/new_game.py <id> "名字"` | 新建子游戏脚手架 |
| `python tools/deploy.py` | 暂存/部署 PCK 与清单 |
| `python tools/serve_hotupdate.py` | 本地静态 HTTP 服务器 |

---

## 文档导航

文档索引：[docs/README.md](docs/README.md)

- [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md) — 第一次跑通（10 分钟）
- [docs/GAME_DEV.md](docs/GAME_DEV.md) — 玩法开发约定与坑
- [docs/HOTUPDATE_GUIDE.md](docs/HOTUPDATE_GUIDE.md) — PCK 打包、部署与热更验证
- [docs/CRYPTO.md](docs/CRYPTO.md) — PCK 加密、RSA-SHA256 验签与密钥下发
- [docs/UBA_GUIDE.md](docs/UBA_GUIDE.md) — GoWind UBA 埋点集成与使用

---

## 环境要求

- **Godot 4.8（.NET 版）** + **mono 版导出模板**（`Godot_v4.8-stable_mono_export_templates.tpz`）
- **.NET 10 SDK**
- **Python 3**（可选，用于 `tools/` 下 CLI 工具）

---

## 已知边界

- **C# 逻辑不参与热更**：PCK 仅覆盖资源/关卡/配置；改 C# 需重发主包（Godot 引擎边界）。

## 许可

MIT — 详见 [LICENSE](LICENSE)。
