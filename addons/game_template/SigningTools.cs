using System.Security.Cryptography;
using Godot;
using GameTemplate.Common;

namespace GameTemplate.EditorTools;

/// <summary>
/// 清单签名工具：RSA-2048 密钥对生成 / 服务器清单签名。
/// 私钥写 tools/signing/（gitignore，绝不入库）；公钥回写 hot_update_config.tres（随包分发）。
/// </summary>
[Tool]
public static class SigningTools
{
    public const string SigningDir = "res://tools/signing";

    /// <summary>生成密钥对并写公钥进配置。成功返回 null，失败返回错误说明。</summary>
    public static string? GenerateKeyPair()
    {
        try
        {
            var dir = ProjectSettings.GlobalizePath(SigningDir);
            Directory.CreateDirectory(dir);

            using var rsa = RSA.Create(2048);
            var privatePem = rsa.ExportPkcs8PrivateKeyPem();
            var publicPem = rsa.ExportSubjectPublicKeyInfoPem();
            File.WriteAllText(Path.Combine(dir, "private.pem"), privatePem);
            File.WriteAllText(Path.Combine(dir, "public.pem"), publicPem);

            WritePublicKeyToConfig(publicPem);
            return null;
        }
        catch (Exception e)
        {
            return e.Message;
        }
    }

    /// <summary>签名 ServerOutput/games.json（signature 字段回写）。成功返回 null。</summary>
    public static string? SignServerRegistry()
    {
        try
        {
            var serverPath = ProjectSettings.GlobalizePath("res://ServerOutput/games.json");
            if (!File.Exists(serverPath))
            {
                return "ServerOutput/games.json 不存在——先导出 PCK 并跑 tools/deploy.py";
            }
            var privatePath = Path.Combine(ProjectSettings.GlobalizePath(SigningDir), "private.pem");
            if (!File.Exists(privatePath))
            {
                return "私钥不存在——先执行「签名：生成密钥对」";
            }

            var registry = GameRegistry.Parse(File.ReadAllText(serverPath));
            if (registry == null)
            {
                return "ServerOutput/games.json 解析失败";
            }
            registry.Signature = RegistrySignature.Sign(registry, File.ReadAllText(privatePath));
            File.WriteAllText(
                serverPath,
                System.Text.Json.JsonSerializer.Serialize(registry, TemplateJsonContext.Default.GameRegistry));

            // 公钥一并写入配置（生成密钥对时已写；这里兜底再写一次）
            var publicPem = File.ReadAllText(Path.Combine(ProjectSettings.GlobalizePath(SigningDir), "public.pem"));
            WritePublicKeyToConfig(publicPem);
            return null;
        }
        catch (Exception e)
        {
            return e.Message;
        }
    }

    private static void WritePublicKeyToConfig(string publicPem)
    {
        var config = HotUpdateConfig.Load();
        config.EmbeddedPublicKey = publicPem;
        ResourceSaver.Save(config, HotUpdateConfig.ConfigPath);
    }
}
