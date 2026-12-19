# CRYPTO —— 安全与上线自检

面向负责安全、上线验收的人。覆盖：存档加密、清单签名、密钥三级下发、自检表。

## 定位（先想清楚再开）

模板内建的安全项定位是**防篡改与防随手改档**，不是对抗逆向。密钥/公钥随包分发，决意的逆向者拿得到——这是所有客户端方案的共同边界。

## 存档加密（可选，默认关闭）

- 算法：AES-256-CBC（PKCS7）+ 随机 IV；密钥由口令经 PBKDF2-HMAC-SHA256（10000 轮，salt=`GodotGameTemplate.Save`）派生
- 密文文件格式：`GTS1`(4B magic) + `IV`(16B) + `密文`；无 magic 前缀 = 明文 JSON
- 开启方式：`SaveSystem.SetEncryptionKey(passphrase)`（Bootstrap 里接密钥三级下发的结果）
- 语义：开启后只影响**新写入**；老明文档仍可读，下次保存自动转密文。目标文件写坏自动走 .bak 恢复
- 建议：passphrase 不要硬编码进代码——用密钥三级下发（见下）

自检：诊断台「上线预检」分区显示内嵌密钥状态；单测 `SaveSystemTests.Encryption_RoundTrips` 锁了格式契约（magic 存在 + 明文不泄漏 + 明文老档兼容）。

## 清单签名（RSA-SHA256）

- 生成：编辑器菜单「签名：生成密钥对」→ `tools/signing/private.pem`（PKCS#8，gitignore 绝不入库）+ `public.pem`；公钥自动写进 `hot_update_config.json` 随包分发
- 签名对象：清单去掉 `signature` 字段后的 JSON（STJ 源生成序列化，属性顺序固定——客户端与服务端签名工具构造同一 payload）
- 校验策略（`hot_update_config.json` → `policy`）：
  | 策略 | 行为 |
  |---|---|
  | `Off` | 不验（仅本地开发） |
  | `Warn` | 默认；验不过打警告继续跑 |
  | `Enforce` | 验不过拒载远程清单，回落内置清单 |
- CLI 签名：`python tools/deploy.py --sign-key tools/signing/private.pem --apply`（需 `pip install cryptography`）或编辑器菜单「签名：签名服务器清单」

自检：单测 `RegistrySignatureTests` 覆盖签名通过/篡改拒验/缺签拒验/payload 与 signature 字段无关/三策略矩阵。

## 密钥三级下发

| 级 | 来源 | 适用 |
|---|---|---|
| 1 服务器 | `{server}/crypto.key` | 可随时轮换，最灵活 |
| 2 清单 | games.json `crypto_key` | 随清单走 |
| 3 内嵌 | 配置 `embedded_crypto_key` | 离线兜底 |

`CryptoKeyFetcher`：前级有效用前级；全缺失返回 null（存档退化为不加密）。拉取失败不阻断启动。单测 `CryptoKeyFetcherTests` 锁优先级与回落契约。

## 上线自检表（对应诊断台四分区）

**环境**
- [ ] Godot 4.8 .NET 版 + .NET 10 SDK 版本正确
- [ ] 配置环境列表齐全，prod BaseUrl 非空
- [ ] `tools/ci.sh all` 全绿

**清单**
- [ ] `games.json` 定义可解析，每游戏入口场景存在
- [ ] 服务器清单每游戏都有 pck/md5/size（无"本地直连"形态残留）
- [ ] 服务器清单 version 为本次时间戳

**本地缓存**
- [ ] 诊断台本地缓存分区无 Warn（无半截 PCK）
- [ ] staging/prev 残留已清

**上线预检**
- [ ] 验签策略 ≥ Warn；Enforce 时公钥非空
- [ ] 服务器清单已签名（signature 非空）
- [ ] maintenance=false
- [ ] min_app_version 按发版计划设置（或留空）
- [ ] 密钥三级至少配一级（否则存档不加密——确认这是有意的）

## PCK 加密（热更包）

- 算法：Godot 导出级 AES-256（PckPacker 逐文件加密）
- 密钥：`game/configs/pck_encryption_key.txt`（64 位 hex，**gitignore 不入库**）；菜单「PCK 加密：生成密钥」生成
- **关键约束**：解密密钥在导出主包时固化进引擎（启动时读一次 project.godot 的 `encryption/encryption_key`，运行时注入无效）——所以：
  1. 导出主包前必须注入密钥（`ci.sh export` 自动完成：注入 project.godot → 导出 → 还原）
  2. 热更 PCK 用同一密钥加密（`ci.sh pcks` 读密钥文件）
  3. **轮换密钥 = 重发主包**
- 未设置密钥时全程明文（现状默认），开启后：`ci.sh pcks` 重出 PCK → deploy → 客户端下载即解密挂载

自检：诊断台「上线预检」显示密钥文件状态；端到端验证=清客户端缓存 → 起本地服 → 跑成品 exe 冒烟（下载加密 PCK 并解密进入）。

## 明确不做的

- 代码混淆/PE 头擦除/反调试——C# 随主包分发，Godot 生态无对应成熟方案，见 README 已知边界
