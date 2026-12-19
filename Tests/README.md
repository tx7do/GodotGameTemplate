# 测试组织

两套测试对齐"纯逻辑 / 运行时"分层（对应 Unity 版 EditMode / PlayMode 的组织方式）：

| 套 | 目录 | 依赖 | 跑法 |
|---|---|---|---|
| 纯逻辑 | `Tests/Pure/` | 纯 .NET（无 Godot 引擎） | `dotnet test --filter "FullyQualifiedName~Tests.Pure"` |
| 运行时 | `Tests/Runtime/` | `[RequireGodotRuntime]`（user://、场景树） | `GODOT_BIN=<godot> dotnet test --filter "FullyQualifiedName~Tests.Runtime"` |

## 约定

- 每个静态框架类提供 `ResetForTests()`，测试夹具 SetUp/TearDown 里调用。
- **纯逻辑套禁令：不得触碰任何 Godot API。** 两个硬坑：
  1. `GodotObject` 派生类（Node/Resource 等）在无引擎进程里构造 = 原生段错误（不可 catch）。
     → 引擎配置改用纯 POCO + JSON（见 HotUpdateConfig），签名策略/密钥来源等接口用基本类型传参。
  2. 框架静态方法**禁止惰性回退到 Godot API 路径**（如 `ProjectSettings.GlobalizePath`）。
     → 引擎路径必须显式注入（`GameUpdateManager.Configure(cacheRoot)`），未注入时返回空态而不是触碰引擎。
- 空闲超时契约用 `CopyWithIdleTimeoutAsync` + 永不返回数据的内存 Stream 直测，不走真 socket
  （无引擎进程里 HttpClient 取消路径与 VSTest 宿主交互会原生崩溃）。
  真 HTTP 成功/MD5 失败/事务换名仍用进程内 TcpListener 覆盖。

## 已知边界

`Tests/Runtime/` 需要适配器先做一次 headless 编辑器导入。
Godot 4.8 的 headless 编辑器存在上游段错误（最小 C# 工程即可复现，带窗口编辑器正常），
受此影响运行时套在 Godot 4.8 + 部分环境下报 "Importing the referenced Godot project ends with
exit code: -1073741819" 而全部未执行。上游修复后或换其他版本/平台即可运行，测试代码本身无需改动。

全链路冒烟不依赖本套：`tools/ci.sh smoke`（`--smoke-test` 退出码协议）覆盖
引导→清单→进游戏→进关卡的真实链路。
