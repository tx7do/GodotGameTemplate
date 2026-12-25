using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GameTemplate.Common;

/// <summary>
/// 清单签名：RSA-SHA256（PKCS#1 v1.5）。
/// payload = 清单去掉 signature 字段后的 JSON（STJ 源生成 + 原始 UTF-8 无转义，属性顺序固定，与 Python ensure_ascii=False 一致）。
/// 公钥 PEM 放配置（第三级），私钥只在打包机（tools/signing/，gitignore）。
/// </summary>
public static class RegistrySignature
{
    private static readonly JsonSerializerOptions PayloadOptions = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        TypeInfoResolver = TemplateJsonContext.Default,
    };

    /// <summary>构造待签名 payload：Signature 临时置空后序列化。</summary>
    public static string BuildPayload(GameRegistry registry)
    {
        var saved = registry.Signature;
        registry.Signature = null;
        try
        {
            return JsonSerializer.Serialize(registry, PayloadOptions);
        }
        finally
        {
            registry.Signature = saved;
        }
    }

    public static string Sign(GameRegistry registry, string privateKeyPem)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem);
        var payload = Encoding.UTF8.GetBytes(BuildPayload(registry));
        var sig = rsa.SignData(payload, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return Convert.ToBase64String(sig);
    }

    public static bool Verify(GameRegistry registry, string publicKeyPem)
    {
        if (string.IsNullOrEmpty(registry.Signature) || string.IsNullOrEmpty(publicKeyPem))
        {
            return false;
        }
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(publicKeyPem);
            var payload = Encoding.UTF8.GetBytes(BuildPayload(registry));
            var sig = Convert.FromBase64String(registry.Signature);
            return rsa.VerifyData(payload, sig, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// 按配置策略执行验签；返回 (通过, 是否需要警告)。Off 恒通过；Enforce 失败即拒载。
    /// 注意：参数用基本类型而非 HotUpdateConfig（Resource 派生类不能脱离 Godot 引擎构造，
    /// 纯逻辑测试无法触碰它）。
    /// </summary>
    public static (bool Ok, bool Warn) CheckByPolicy(GameRegistry registry, int policy, string publicKey)
    {
        return policy switch
        {
            (int)HotUpdateConfig.SignaturePolicy.Off => (true, false),
            (int)HotUpdateConfig.SignaturePolicy.Warn => (true, !Verify(registry, publicKey)),
            _ => (Verify(registry, publicKey), false),
        };
    }
}
