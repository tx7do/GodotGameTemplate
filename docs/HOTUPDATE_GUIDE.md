# HOTUPDATE_GUIDE —— 构建与运维手册

面向负责打包、部署、验证热更的人。

## 架构一页图

```
            ┌─ 主包（exe + pck 内嵌资源 + GameTemplate.dll）──────────────┐
 客户端启动 │ Bootstrap(_EnterTree: 挂载本地补丁 PCK)                      │
            │   └→ RunFlow: 拉远程清单 → 验签 → 维护/强更门禁              │
            │        → 需要更新? 事务下载 PCK → LoadResourcePack → 进游戏  │
            └──────────────┬───────────────────────────────────────────────┘
                           │ HTTP（dev=http://127.0.0.1:8080）
                    ┌──────▼───────────────────────────┐
      服务器(CDN)   │ /games.json   清单（版本/MD5/签名）│
                    │ /pcks/<id>.pck 每游戏资源补丁      │
                    │ /crypto.key    密钥（第三级下发）   │
                    └──────────────────────────────────┘
```

## 四个版本号，别混

| 版本 | 在哪 | 谁改 |
|---|---|---|
| App 版本 | `project.godot` → `config/version`（当前 1.0.0） | 出主包时 |
| 清单版本 | 服务器 games.json `version`（UTC 时间戳） | 每次 deploy 自动生成 |
| 每游戏版本 | 清单条目 `version` | PCK 内容有变即变（清单定义里手改） |
| 最低 App 版本 | 服务器清单 `min_app_version` | 想强更时设置，空=不启用 |

## 三份 games.json

| 位置 | 角色 | 谁写 |
|---|---|---|
| `game/configs/games.json` | 定义（手写，兼离线兜底）：id/name/version/scene | 开发者 |
| `ServerOutput/games.json` | 服务器版：+清单 version/minAppVersion/md5/size/signature/maintenance | `tools/deploy.py` |
| `game/configs/games.builtin.json` | 内置兜底（gitignore，出主包前拷进包） | `tools/deploy.py` 生成后拷入 |

## 首次准备

1. 配导出 preset（Project → Export → Windows Desktop），确认导出模板已装
2. `python tools/deploy.py --apply`（dry-run 先看一眼清单内容）
3. 起本地服 `python tools/serve_hotupdate.py`；客户端 dev 环境连 `127.0.0.1:8080`
4. 编辑器菜单「热更诊断台…」四分区体检，清掉所有 Error

## 日常热更流程（改了资源/关卡后）

```
① 改游戏内容（场景/关卡/配置——不动 C#）
② 改清单定义里的该游戏 version（如 1.0.0 → 1.0.1）
③ 批量导出 PCK：`tools/ci.sh pcks`（游戏模式跑 PckBuilder，绕开 headless 编辑器 bug；
   逐游戏把 game/games/<id>/ 打进 ServerOutput/pcks/<id>.pck 并打印 md5/size）
④ python tools/deploy.py --apply [--min-app-version x.y.z] [--sign-key tools/signing/private.pem]
⑤ 先上传 PCK，最后上传 games.json（清单存在 = 完整可加载）
⑥ 验证：客户端重启 → 补丁 UI 显示下载 → 进游戏确认为新内容
```

**C# 改动不走 PCK**：改了任何 .cs 都要重新出主包并发布新 App 版本（引擎边界，见 README 已知边界）。

## 验证热更（端到端）

1. 本地服在跑，清单里 main 的 PCK 就位（有 md5）
2. 跑游戏：日志应出现 `remote registry: <ts>, N games` → `pck applied: main@<ver>`
3. 冒烟：`tools/ci.sh smoke`（退出码 0 = 更新后链路完整可走）
4. 中断场景自愈：下载中途杀进程 → 重启 → 诊断台「本地缓存」分区报半截文件（无 state 登记不挂载）；清缓存后可重新下载

## 矩阵扩编

新增游戏 = `tools/new_game.py <id> "名字"`（或编辑器菜单）→ 导出其 PCK → 重新 deploy。条目 ≥2 自动切矩阵大厅形态，客户端零改动。

## 命令一览（编辑器菜单 Project → Tools）

| 菜单 | 用途 |
|---|---|
| 热更诊断台… | 四分区体检：环境/清单/本地缓存/上线预检（Ok/Info/Warn/Error+修复建议） |
| 本地热更服务器… | 纯 C# HttpListener serve ServerOutput/，请求日志 |
| 新建游戏… | 脚手架 |
| 签名：生成密钥对 / 签名服务器清单 | RSA-2048；私钥 tools/signing/（gitignore），公钥回写配置 |
| 切换环境 → dev/prod | 写回 hot_update_config.json（重启游戏生效） |
| 打开存档/缓存/部署产物目录 | 目录直达 |
| 清空热更缓存 | 清 user://cache（存档不受影响） |
| 运行冒烟测试 | 自动起本地服 + `--smoke-test` 跑当前项目并报退出码 |

## 常见问题

- **游戏进不去，补丁 UI 报更新失败**：看本地服请求日志是否 404 → PCK 未导出或没放到 `ServerOutput/pcks/`；MD5 mismatch → 清单是旧的，重新 deploy
- **签名校验失败（Warn 日志）**：清单被改过但没重新签名，或客户端公钥不是同一对密钥
- **客户端一直本地模式**：dev 环境 URL 为空或远程清单 10s 内没回来（检查本地服）
- **运行时测试报 import 段错误**：Godot 4.8 headless 编辑器上游 bug，见 Tests/README.md
