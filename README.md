# 游戏工程模板（Godot 4 .NET）

基于 Godot 4.8 + C#（.NET 10）的**可直接开工**游戏框架。拿到手就是一个能进大厅、能进游戏、能玩的项目；`game/games/<gameId>/` 里全是你的游戏代码。

> 核心卖点：**单游戏与多游戏矩阵共用同一份代码**——形态只由 `game/configs/games.json` 的条目数决定，条目数变化零代码改动。资源与关卡走 Godot 官方 PCK 机制热更，主包只是壳。

## 30 秒开始

1. 装好 Godot 4.8 **.NET 版** 与 .NET 10 SDK（详见 [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md)）
2. 用 Godot 打开本目录（首次会自动构建 C# 工程）
3. F5——自动进入示例游戏：加分、自动存档、切关、返回大厅

```bash
dotnet build          # 或 tools/ci.sh build
tools/ci.sh all       # 构建 + 纯逻辑测试 + 全链路冒烟
```

## 框架给了什么

| 能力 | 位置 |
|---|---|
| 引导流程（清单→验签→门禁→进大厅/游戏） | `game/boot/Bootstrap.cs` |
| 游戏清单（三份角色：定义/服务器/内置兜底） | `game/configs/games.json` + `game/common/Games/GameRegistry.cs` |
| PCK 事务化下载（staging→prev→换名，state 最后写） | `game/common/Games/GameUpdateManager.cs` |
| 清单 RSA-SHA256 验签（Off/Warn/Enforce） | `game/common/Crypto/RegistrySignature.cs` |
| 密钥三级下发（服务器→清单→内嵌） | `game/common/Crypto/CryptoKeyFetcher.cs` |
| 矩阵大厅 UI（代码构建，零预制体） | `game/home/GameHallUI.cs` |
| 补丁进度/强更/维护阻断 UI | `game/home/PatchUI.cs` |
| 设置面板（音效/震动/帧率/语言/缓存清理） | `game/home/SettingsPanel.cs` |
| 系统菜单（Esc 呼出，继续/设置/退出二次确认） | `game/home/SystemMenu.cs` |
| 加密存档（AES-256-CBC + PBKDF2，多槽位 0..99，版本迁移） | `game/common/Storage/SaveSystem.cs` |
| 原子写文件（.tmp+.bak，损坏自动恢复） | `game/common/Utilities/AtomicFile.cs` |
| 玩家设置（单一数据源 + Changed 事件） | `game/common/Settings/PlayerSettings.cs` |
| 本地化（表+兜底+事件+key 回显，zh/en 预置） | `game/common/Localization/` |
| 事件总线（类型安全，快照遍历） | `game/common/Events/EventBus.cs` |
| 退出清场作用域 | `game/common/Scopes/GameScope.cs` |
| 关卡流程（Additive 换关 + epoch 防竞态） | `game/common/Games/GameFlow.cs` |
| 音频（BGM 淡入淡出/SFX/音量持久化） | `game/common/Audio/AudioManager.cs` |
| UI 代码构建器（中文字体/面板/进度条/安全区） | `game/common/UI/UiBuilder.cs` |
| 平台抽象层（登录/支付/埋点，Stub/Android/Steam 空实现） | `game/common/Platform/` |
| 结算面板样板（胜利/失败 + 重开/下一关/回大厅） | `game/home/ResultPanel.cs` |
| 多游戏 PCK 批量导出（`--build-pcks`，游戏模式跑） | `game/common/Debug/PckBuilder.cs` |
| 热更 PCK 加密（密钥固化进主包，客户端自动解密） | `PckBuilder` + `ci.sh export` 密钥注入 |
| 本地化热更（strings.<lang>.json 随 PCK 注入） | `game/common/Localization/LocalizationFiles.cs` |
| 虚拟列表（固定行高，万行流畅） | `game/common/UI/VirtualList.cs` |
| 性能演示（对象池压力 200 节点 / 万行列表） | `game/games/main/scripts/PerfDemoPanel.cs` |
| 示例音频（代码生成的 BGM/点击音 + 音频总线布局） | `game/games/main/audio/` |
| 编辑器工具（诊断台/本地服/脚手架/签名/切环境/冒烟） | `addons/game_template/` |
| CLI 工具（CI/部署/新建游戏/出包冒烟/本地服） | `tools/` |
| 单元测试（纯逻辑 38 项 + 运行时套） | `Tests/` |

## 多游戏矩阵

| 形态 | 条件 | 行为 |
|---|---|---|
| 单游戏 | `games` 只有 1 条 | 启动后自动直进该游戏（当前即此形态） |
| 矩阵大厅 | `games` ≥ 2 条 | 进大厅列表：名称/版本/待下载/可更新/已就绪，点击进入 |

三条约定：每个游戏入口场景固定 `scenes/game.tscn`；**游戏 id = `game/games/` 目录名 = 清单 `id` 字段**；删掉 `main` 示例游戏时同步清理清单条目（或直接 `tools/new_game.py` 新建第一个正式游戏）。

新建游戏两种方式：编辑器菜单 Project → Tools → 「新建游戏…」，或 `python tools/new_game.py <id> "名字"`。

## 更新/热更

主包（含 C# 逻辑）整体更新；**资源/关卡/配置走 PCK 热更**：客户端启动拉远程清单 → 按 MD5 事务化下载 PCK → `LoadResourcePack` 挂载 → 加载游戏场景即新版资源。验签、强更门禁、停服维护、离线兜底全套内建。运维细节见 [docs/HOTUPDATE_GUIDE.md](docs/HOTUPDATE_GUIDE.md)。

## 目录约定

```
├── addons/game_template/     # 内嵌编辑器插件（诊断台/服务器/脚手架/签名）
├── game/
│   ├── boot/                 # 引导场景 + Bootstrap(autoload)
│   ├── common/               # 框架层：设置/本地化/存档/更新/UI/事件/清场
│   ├── home/                 # 大厅与主包 UI（PatchUI/SettingsPanel/SystemMenu）
│   ├── configs/              # games.json(定义) + hot_update_config.json(部署配置)
│   └── games/
│       └── main/             # 示例游戏（可删）：scenes/ + scripts/
├── docs/                     # 四份按读者分的文档
├── tools/                    # CLI：ci.sh / deploy.py / new_game.py / player_smoke.py / serve_hotupdate.py
├── Tests/                    # gdUnit4 测试（纯逻辑/运行时两套）
└── ServerOutput/             # 部署产物（gitignore）
```

## 文档

| 文档 | 面向 |
|---|---|
| [GETTING_STARTED](docs/GETTING_STARTED.md) | 第一次跑通（10 分钟） |
| [GAME_DEV](docs/GAME_DEV.md) | 玩法程序员（放哪、怎么拼、坑在哪） |
| [HOTUPDATE_GUIDE](docs/HOTUPDATE_GUIDE.md) | 构建/运维（打包、部署、验证热更） |
| [CRYPTO](docs/CRYPTO.md) | 安全/上线（加密、签名、密钥、自检表） |

## 路线图

| 优先级 | 项 | 说明 |
|---|---|---|
| P1 | Android/iOS 导出模板与真机验证 | C# 导出官方支持桌面稳定，移动端实验性 |
| P2 | ~~PCK 加密~~ 已完成（密钥固化进主包；轮换密钥需重发主包） | 完成 |
| P3 | 游戏内壳层（暂停/结算/失败重开 prefab 化） | 当前 SystemMenu 已有暂停/继续 |
| P4 | ~~CI（GitHub Actions）~~ 已有 `.github/workflows/ci.yml`（push 跑 build+测试+冒烟；导出产物手动触发） | 完成 |
| P5 | 运行时测试套在 Godot 4.8 上恢复 | 受上游 headless 编辑器 bug 影响（见 Tests/README.md） |

## 已知边界（当前版本）

- **C# 逻辑不参与热更**：PCK 只覆盖资源/关卡/配置；改 C# 需重新出主包（Godot 官方无 C# 程序集热更支持，这是引擎边界不是模板缺失）
- 占位资源：示例游戏零图片/音频资产（纯代码 UI），正式项目替换成自己的
- 运行时测试套在本机 Godot 4.8 上被上游 headless 编辑器 bug 挡住（详见 Tests/README.md），纯逻辑套 + 冒烟不受影响
- 出包注意：导出模板必须装 **mono 版**（`Godot_v4.8-stable_mono_export_templates.tpz`，标准版模板跑不了 C#）；headless 导出会触发 Godot 4.8 上游段错误，用窗口模式或 CI（见 Tests/README.md）

## License

MIT — 详见 [LICENSE](LICENSE)
