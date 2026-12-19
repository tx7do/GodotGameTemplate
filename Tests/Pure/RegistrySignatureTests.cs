using System.Security.Cryptography;
using GdUnit4;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Pure;

[TestSuite]
public sealed class RegistrySignatureTests
{
    private static GameRegistry SampleRegistry() => new()
    {
        Version = "100",
        MinAppVersion = "1.0.0",
        Games =
        [
            new GameInfo { Id = "main", Name = "m", Version = "1.0.0", Scene = "res://a.tscn", Pck = "main.pck", Md5 = "aa", Size = 3 },
        ],
    };

    [TestCase]
    public void SignThenVerify_Passes()
    {
        using var rsa = RSA.Create(2048);
        var registry = SampleRegistry();
        registry.Signature = RegistrySignature.Sign(registry, rsa.ExportPkcs8PrivateKeyPem());
        AssertThat(RegistrySignature.Verify(registry, rsa.ExportSubjectPublicKeyInfoPem())).IsTrue();
    }

    [TestCase]
    public void TamperedPayload_FailsVerify()
    {
        using var rsa = RSA.Create(2048);
        var registry = SampleRegistry();
        registry.Signature = RegistrySignature.Sign(registry, rsa.ExportPkcs8PrivateKeyPem());
        registry.Games[0].Md5 = "hacked"; // 篡改
        AssertThat(RegistrySignature.Verify(registry, rsa.ExportSubjectPublicKeyInfoPem())).IsFalse();
    }

    [TestCase]
    public void MissingSignature_FailsVerify()
    {
        using var rsa = RSA.Create(2048);
        var registry = SampleRegistry();
        registry.Signature = null;
        AssertThat(RegistrySignature.Verify(registry, rsa.ExportSubjectPublicKeyInfoPem())).IsFalse();
        registry.Signature = "";
        AssertThat(RegistrySignature.Verify(registry, rsa.ExportSubjectPublicKeyInfoPem())).IsFalse();
    }

    [TestCase]
    public void BuildPayload_IgnoresSignatureField()
    {
        // payload 与 signature 字段取值无关（置 null 后序列化）
        var a = SampleRegistry();
        a.Signature = "whatever";
        var b = SampleRegistry();
        b.Signature = null;
        AssertThat(RegistrySignature.BuildPayload(a)).IsEqual(RegistrySignature.BuildPayload(b));
    }

    [TestCase]
    public void CheckByPolicy_Matrix()
    {
        using var rsa = RSA.Create(2048);
        var publicPem = rsa.ExportSubjectPublicKeyInfoPem();

        var signed = SampleRegistry();
        signed.Signature = RegistrySignature.Sign(signed, rsa.ExportPkcs8PrivateKeyPem());
        var unsigned = SampleRegistry();

        var off = (int)HotUpdateConfig.SignaturePolicy.Off;
        var warn = (int)HotUpdateConfig.SignaturePolicy.Warn;
        var enforce = (int)HotUpdateConfig.SignaturePolicy.Enforce;

        // Off：恒通过
        AssertThat(RegistrySignature.CheckByPolicy(unsigned, off, publicPem).Ok).IsTrue();
        // Warn：恒通过但无签名会警告
        AssertThat(RegistrySignature.CheckByPolicy(signed, warn, publicPem).Ok).IsTrue();
        AssertThat(RegistrySignature.CheckByPolicy(signed, warn, publicPem).Warn).IsFalse();
        AssertThat(RegistrySignature.CheckByPolicy(unsigned, warn, publicPem).Ok).IsTrue();
        AssertThat(RegistrySignature.CheckByPolicy(unsigned, warn, publicPem).Warn).IsTrue();
        // Enforce：签名通过放行、缺失拒载
        AssertThat(RegistrySignature.CheckByPolicy(signed, enforce, publicPem).Ok).IsTrue();
        AssertThat(RegistrySignature.CheckByPolicy(unsigned, enforce, publicPem).Ok).IsFalse();
    }
}
