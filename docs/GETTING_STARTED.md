# GETTING_STARTED —— 第一次跑通（10 分钟）

面向第一次拿到这个工程的人。目标：跑起来、看懂启动链路、能开始写自己的游戏。

## 0. 环境（一次性）

| 依赖 | 版本 | 说明 |
|---|---|---|
| Godot | **4.8 stable .NET 版**（mono 构建） | 标准版跑不了 C#；scoop: `scoop install godot-mono` |
| .NET SDK | **10.0+**（`dotnet --list-sdks` 确认） | Godot 4.8 强制 net10 |
| Python 3 | 任意较新版本 | 仅 tools/ 需要（标准库即可，签名可选装 cryptography） |

> ⚠ 已知上游 bug：Godot 4.8 的 **headless 编辑器**（`--headless --editor`）在部分环境段错误（最小工程可复现）。带窗口的编辑器与游戏运行（含 headless 跑游戏）都不受影响。CI/自动化请用 `--headless -- --smoke-test`（游戏模式）而不是编辑器模式。

## 1. 打开工程

用 Godot 项目管理器导入本目录（选 `project.godot`）。首次打开：

1. Godot 检测到 C# 工程 → 提示构建 → 点「Build」（或菜单 Project → Tools → C# → Build）
2. 构建成功 = `bin/Debug/net10.0/GameTemplate.dll` 生成

命令行等价：`dotnet build`。

## 2. 跑起来

编辑器 F5（主场景 `game/boot/boot.tscn`）。预期流程：

```
[Bootstrap] pck applied…（若有缓存补丁）
[Bootstrap] entered game: main@1.0.0     ← 单游戏形态自动直进
```

进入示例游戏（`game/games/main/`）：加分按钮（自动存档）、上一关/下一关（GameFlow 换关）、存档槽 0/1/2（多槽位切档）、退出游戏（Esc → 二次确认 → 回大厅）。右上角「设置」可调音效/帧率/语言/清缓存。

## 3. 认识启动链路（六步）

`Bootstrap.RunFlow`（`game/boot/Bootstrap.cs`）：

```
① 配置加载（hot_update_config.json：环境/验签策略/密钥）
② 清单获取：内置 games.json → 远程 games.json（10s 超时静默回落）
   + RSA 验签（Off/Warn/Enforce）+ 密钥三级下发
③ 停服维护阻断（registry.maintenance）
④ 强更门禁（minAppVersion）→「去更新」按钮
⑤ 资源就绪（本地补丁已在 _EnterTree 挂载；远程游戏按需事务下载 PCK）
⑥ 分形态：1 个游戏自动直进 / ≥2 个进矩阵大厅
```

**当前没有服务器也能跑**：清单定义无 md5 字段 = 本地开发模式，场景直接从包内加载。

## 4. 连一次本地热更服务器（可选，5 分钟）

```bash
python tools/deploy.py --apply      # 生成 ServerOutput/games.json
python tools/serve_hotupdate.py     # serve 在 http://127.0.0.1:8080
```

dev 环境默认指向 `http://127.0.0.1:8080`。有清单但游戏 PCK 未导出时，游戏仍按本地模式进（清单条目无 md5）。

## 5. 新建你的第一个游戏

```bash
python tools/new_game.py my_game "我的游戏"
```

或编辑器菜单 Project → Tools → 「新建游戏…」。生成 `game/games/my_game/`（入口+关卡场景+脚本）并登记清单。单游戏形态下它会取代 main 成为启动游戏；矩阵形态出现在大厅列表。

## 6. 出包（Windows）

导出预设已提交（`export_presets.cfg`，Windows + Android 占位）。三步：

1. 装 **mono 版导出模板**：编辑器 → Editor → Manage Export Templates → Download and Edit（标准版模板跑不了 C#）
2. 一条龙：`tools/ci.sh export`（导出 + 自动冒烟判定）；产物 `Build/Windows/`（exe + pck + .NET 运行时目录，整体分发）
3. 或手动：编辑器导出窗口 → Windows Desktop → Export Project

> ⚠ headless 导出（`--headless --export-release`）会触发 Godot 4.8 上游段错误，用编辑器窗口模式或 GitHub Actions（CI 里同样以窗口进程跑导出）。

## 7. 上线前清单

- [ ] `tools/ci.sh all` 全绿（build 零警告 + 纯逻辑测试 + 冒烟）
- [ ] 诊断台四分区体检无 Error（编辑器菜单「热更诊断台…」）
- [ ] 验签策略 ≥ Warn 且公钥已内嵌（「签名：生成密钥对」）
- [ ] 服务器清单已签名且 maintenance=false
- [ ] 强更地址（app_update_url）与最低版本门禁（min_app_version）按需配置

## 下一步

- 玩法开发 → [GAME_DEV.md](GAME_DEV.md)
- 打包部署热更 → [HOTUPDATE_GUIDE.md](HOTUPDATE_GUIDE.md)
- 加密与签名细节 → [CRYPTO.md](CRYPTO.md)
