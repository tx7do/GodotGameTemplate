using GdUnit4;
using GameTemplate.Common;
using static GdUnit4.Assertions;

namespace GameTemplate.Tests.Pure;

[TestSuite]
public sealed class GameRegistryTests
{
    [TestCase]
    public void Parse_ValidJson_WithSnakeCaseFields()
    {
        var json = """
{
  "version": "1734600000",
  "min_app_version": "1.0.0",
  "maintenance": false,
  "signature": "abc",
  "app_update_url": "https://example.com",
  "games": [
    { "id": "main", "name": "示例", "version": "1.0.1", "scene": "res://x.tscn", "pck": "main.pck", "md5": "aabb", "size": 123 }
  ]
}
""";
        var registry = GameRegistry.Parse(json);
        AssertThat(registry).IsNotNull();
        AssertThat(registry!.Version).IsEqual("1734600000");
        AssertThat(registry.MinAppVersion).IsEqual("1.0.0");
        AssertThat(registry.Maintenance).IsFalse();
        AssertThat(registry.Signature).IsEqual("abc");
        AssertThat(registry.Games).HasSize(1);
        var game = registry.Games[0];
        AssertThat(game.Id).IsEqual("main");
        AssertThat(game.Md5).IsEqual("aabb");
        AssertThat(game.Size).IsEqual(123);
        AssertThat(game.IsLocal).IsFalse();
    }

    [TestCase]
    public void Parse_InvalidJson_ReturnsNull()
    {
        AssertThat(GameRegistry.Parse("{not json")).IsNull();
    }

    [TestCase]
    public void Parse_EmptyObject_HasNoGames()
    {
        var registry = GameRegistry.Parse("{}");
        AssertThat(registry).IsNotNull();
        AssertThat(registry!.Games).IsEmpty();
        AssertThat(registry.IsLocalDefinition).IsFalse(); // 空不算本地定义
    }

    [TestCase]
    public void IsLocalDefinition_OnlyWhenNoMd5AtAll()
    {
        var local = GameRegistry.Parse("""{"games":[{"id":"main","name":"m","version":"1.0.0","scene":"res://a.tscn"}]}""");
        AssertThat(local!.IsLocalDefinition).IsTrue();

        var remote = GameRegistry.Parse("""{"games":[{"id":"main","name":"m","version":"1.0.0","scene":"res://a.tscn","md5":"x"}]}""");
        AssertThat(remote!.IsLocalDefinition).IsFalse();
    }

    [TestCase]
    public void RoundTrip_KeepsPayloadStable()
    {
        // 签名 payload 稳定性：解析→序列化→再解析 得到相同数据
        var json = """{"version":"1","min_app_version":"","maintenance":true,"crypto_key":"k","games":[{"id":"a","name":"A","version":"0.1","scene":"s","pck":"a.pck","md5":"m","size":1}]}""";
        var first = GameRegistry.Parse(json)!;
        var serialized = System.Text.Json.JsonSerializer.Serialize(first, TemplateJsonContext.Default.GameRegistry);
        var second = GameRegistry.Parse(serialized)!;
        AssertThat(second.Version).IsEqual(first.Version);
        AssertThat(second.Maintenance).IsTrue();
        AssertThat(second.CryptoKey).IsEqual("k");
        AssertThat(second.Games[0].Md5).IsEqual("m");
    }
}
