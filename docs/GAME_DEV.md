# GAME_DEV —— 玩法程序员手册

面向在这个框架里写游戏的人。回答三个问题：代码放哪、框架件怎么拼、坑在哪。

## 代码放哪

```
game/games/<你的游戏id>/
├── scenes/game.tscn        # 入口场景（固定名，清单登记它）
├── scenes/levels/*.tscn    # 关卡场景（GameFlow 换关用）
└── scripts/*.cs            # 你的逻辑（PCK 热更只覆盖资源，C# 随主包更新）
```

新建游戏：编辑器菜单「新建游戏…」或 `python tools/new_game.py <id> "名字"`——生成入口/关卡模板并登记清单。

命名约定：C# 类名 = 文件名（Godot 硬性要求）、类必须 `partial`、命名空间 `GameTemplate.Games.<PascalId>`；文件/目录 snake_case 由脚手架维持。中文文案 key 用你自己的前缀（如 `ui.mygame.*`），不要污染 `ui.*` 框架段。

## 入口与退出契约

- 入口场景根节点脚本 = 你的 GameEntry（`_Ready` 即入口，参考 main 示例）
- 退出游戏：**只调 `GameRuntime.RequestReturnToHall()`**，不要自己切场景——宿主会统一 Resume → 清场 → 回大厅
- 会话件（音频/系统菜单/切后台监听）在 GameEntry 里 `Ensure(this)`；随场景生灭

## 框架件速查

| 需求 | 用法 |
|---|---|
| 全局事件 | `EventBus.Publish(new XxxEvent(...))` / `Subscribe<T>()`（快照遍历，游戏退出时框架会 Clear） |
| 换关 | `_ = GameFlow.LoadLevel("res://game/games/<id>/scenes/levels/level2.tscn")`（自动遮罩+防竞态） |
| 存档 | `SaveSystem.Save<T>(key, data)` / `Load<T>(key)`；带版本迁移用 `SaveVersioned/LoadVersioned` |
| 存档槽位 | `SaveSystem.SwitchSlot(1)`（0=默认槽，1..99=slot_N）；广播 `SaveEvents.SlotChanged` |
| 设置读取 | `GameSettings.Music` 等（只读门面）；变更订阅 `GameSettings.Changed` |
| 震动 | `Haptics.Vibrate(40)`（受设置开关约束） |
| 返回键 | `BackKey.PressedThisFrame`（Esc/Android 返回统一） |
| BGM/SFX | `AudioManager.Ensure(this).PlayBgm(path)` / `PlaySfx(path)` / `SetVolumes(bgm, sfx)`（音量自动持久化） |
| 对象池 | `new NodePool(PackedScene)` → `Get()/Release(node)`；退出时 `GameScope.OnDispose(pool.Clear)` |
| 虚拟列表 | `VirtualList.SetData(items, rowHeight, bind)`（固定行高，万行流畅；参考 PerfDemoPanel） |
| 结算面板 | `ResultPanel.ShowResult(...)`（见下节） |
| 代码构建 UI | `UiBuilder.CreateLabel/CreateButton/CreatePanel/CreateProgressBar`（自带中文字体、安全区由 SafeAreaFitter.Fit 处理） |
| 补间 | 直接用引擎内置 `CreateTween()`（框架不自研） |
| 加载遮罩 | `LoadingOverlay.Ensure(parent).Show("key")` / `Hide()`（GameFlow 自动调用） |

## 存档

```csharp
// 简单存取（POCO + STJ 源生成；类型必须登记进 TemplateJsonContext）
SaveSystem.Save("progress", new ProgressData { Score = 10 });
var p = SaveSystem.Load<ProgressData>("progress");

// 版本迁移：老档 v1 → v2 逐级升级
SaveSystem.SaveVersioned("progress", data, 2);
var p2 = SaveSystem.LoadVersioned<ProgressData>("progress", 2, (fromVersion, json) =>
    fromVersion == 1 ? UpgradeV1ToV2(json) : null);
```

新 POCO 必须登记 `game/common/TemplateJsonContext.cs`（`[JsonSerializable(typeof(X))]`）——**导出裁剪后反射序列化不可用**，忘了登记运行时直接报错。

## 多语言

框架文案 zh/en 预置（`DefaultLocalization.cs`）。你自己的文案：仿照它的字典结构 `Localization.SetTable(lang, entries)`（可从热更 PCK 里的 JSON 注入）；界面取词 `Localization.Get(key)` / 带参数 `Format(key, args)`；找不到 key 回显 key 本身（不抛异常）。切语言统一 `Localization.SetLanguage("en")`——UI 刷新靠订阅 `Localization.LanguageChanged` 重刷文本（框架各面板已接）。

**文案随 PCK 热更**：把 `strings.<lang>.json` 放进 `game/games/<id>/i18n/`，入口场景里一行注入（补丁 PCK 挂载发生在更早的 autoload 阶段，此时读到的就是热更后的文案）：

```csharp
LocalizationFiles.LoadDirectory("res://game/games/<id>/i18n");
```

示例见 `game/games/main/i18n/`（game.sample.notice 这条公告就是热更文案，主包里有内置兜底）。

## 平台抽象层

登录/支付/埋点走 `PlatformService`（Stub/Android/Steam 空实现，按运行环境自动选择）：

```csharp
PlatformService.ReportEvent("level_complete", new() { ["level"] = "2" });
var uid = await PlatformService.LoginAsync();
```

对接真实 SDK 时新增 `IPlatform` 实现（如接 Steamworks.NET 的 PlatformSteam），方法体替换、接口不动。

## 结算面板

`ResultPanel.ShowResult(...)` 一行调出胜利/失败结算（展示即暂停，选择后恢复）：

```csharp
ResultPanel.ShowResult(this, "ui.result.victory", score,
    onRestart: () => _ = GameFlow.Restart(),
    onNext: () => _ = GameFlow.LoadLevel(nextLevelPath),
    onHome: () => GameRuntime.RequestReturnToHall());
```

示例游戏在 10 分时触发（`game/games/main/scripts/LevelView.cs`），文案 key `ui.result.*`。

## 暂停与系统菜单

Esc（或 Android 返回）呼出 SystemMenu：呼出即暂停（`GamePause.Pause` = 树 Paused + 主总线静音），「继续」恢复；退出游戏带二次确认。切后台自动暂停（GamePauseWatcher），回前台不自动恢复——由玩家在菜单点继续。你的游戏内界面若要在暂停时仍可交互，设 `ProcessMode = ProcessModeEnum.Always`。

## 必须知道的坑

1. **导出裁剪 + 反射**：JsonSerializer 反射模式、`Type.GetType(string)`、`Activator.CreateInstance` 在导出后全不可用。JSON 一律走 `TemplateJsonContext` 源生成；动态构造一律显式工厂。
2. **类名=文件名、必须 partial**：所有 GodotObject 派生类（诊断 GD0001）。
3. **Call/CallDeferred 传 snake_case**：`CallDeferred("add_child")` 不是 `"AddChild"`；能用类型化 API（`AddChild` 直调、信号 +=）就别用字符串路由。
4. **结构体属性不能就地改**：`Position.X = 1` 编译报错（CS1612），写 `Position = Position with { X = 1 }` 或新 Vector2。
5. **Node 生命周期**：非 RefCounted 对象用 `QueueFree()`（帧末安全），别对在用的节点 `Dispose()`；判断有效性用 `GodotObject.IsInstanceValid(n)`。
6. **测试视角：纯 C# 静态类禁止惰性触碰 Godot API**（`ProjectSettings.GlobalizePath` 等）——在无引擎进程（纯逻辑测试/VSTest 宿主）里是**不可捕获的段错误**。引擎相关路径必须显式注入（范例：`GameUpdateManager.Configure(cacheRoot)`、`CryptoKeySources` 快照、HotUpdateConfig 用纯 POCO+JSON 而非 Resource）。
7. **PCK 覆盖语义**：已加载进缓存的资源不会被补丁覆盖；补丁在进游戏场景前挂载，场景加载即新版（框架已保证时序）。改了 C# 不会进 PCK——主包要重新出。
8. **headless 编辑器段错误**（Godot 4.8 上游 bug）：CI 里别用 `--headless --editor`；游戏模式 `--headless -- --smoke-test` 没问题（见 Tests/README.md）。

## 测试

```bash
tools/ci.sh test-pure        # 纯逻辑（快，无引擎）
tools/ci.sh test-runtime     # 运行时（需 GODOT_BIN；见 Tests/README 已知边界）
```

给框架新增静态能力时：纯逻辑放 `Tests/Pure/`（禁碰 Godot API），需要引擎的放 `Tests/Runtime/`（`[RequireGodotRuntime]`）。夹具 SetUp/TearDown 调对应类的 `ResetForTests()`。
