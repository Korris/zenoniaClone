using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;
using ZenoniaProto.Rpg;

// server-api charges from its own catalog (server-api/src/rpg/gem-shop-catalog.json); the client only shows StarGemCatalog / MountRules prices. This test keeps them equal.
// A mismatch fails with the command that rewrites the json from the C# table.
public class StarGemCatalogTests
{
    const string WriteVariable = "ZENONIA_WRITE_GEM_CATALOG";

    static string JsonPath()
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null && !Directory.Exists(Path.Combine(dir, "server-api"))) dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        return Path.Combine(dir, "server-api", "src", "rpg", "gem-shop-catalog.json");
    }

    static string Expected()
    {
        var arr = new JsonArray();
        foreach (string id in StarGemCatalog.MountIds) arr.Add(new JsonObject { ["sku"] = StarGemCatalog.Sku(id), ["mountId"] = id, ["price"] = StarGemCatalog.PriceOf(id) });
        return arr.ToJsonString(new JsonSerializerOptions { WriteIndented = true }).Replace("\r\n", "\n") + "\n";
    }

    [Fact]
    public void ServerApiCatalogMatchesTheClientTable()
    {
        string path = JsonPath();
        if (Environment.GetEnvironmentVariable(WriteVariable) == "1") File.WriteAllText(path, Expected());
        Assert.True(File.Exists(path), "missing " + path);
        // compare as data (the hand-written json keeps one entry per line)
        var actual = JsonNode.Parse(File.ReadAllText(path)).AsArray().Select(n => (n["sku"].GetValue<string>(), n["mountId"].GetValue<string>(), n["price"].GetValue<int>())).ToArray();
        var expected = JsonNode.Parse(Expected()).AsArray().Select(n => (n["sku"].GetValue<string>(), n["mountId"].GetValue<string>(), n["price"].GetValue<int>())).ToArray();
        Assert.True(actual.SequenceEqual(expected), "server-api gem-shop-catalog.json differs from StarGemCatalog / MountRules. Rewrite it with:  " + WriteVariable + "=1 dotnet test Tests/dotnet/ZenoniaSkills.Tests --filter StarGemCatalogTests");
    }

    [Fact]
    public void CatalogKeepsTheLegacyPremiumIdsAndAurora()
    {
        // 24/12/2026: the client table is only aurora (free), but server-api still sells the old premium ids and aurora so existing accounts stay valid
        Assert.Equal(new[] { "leon", "frostfang", "drake", "kirin", "aurora" }, StarGemCatalog.MountIds);
        Assert.Equal(StarGemCatalog.MountIds, MountRules.Legacy.Where(m => m.IsPremium).Select(m => m.Id).Concat(new[] { "aurora" }));
        Assert.Empty(MountRules.All.Where(m => m.IsPremium));
        Assert.All(StarGemCatalog.MountIds, id => Assert.True(StarGemCatalog.PriceOf(id) > 0));
    }

    [Fact]
    public void GoldMountOwnershipNeverAddsGems()
    {
        var a = new AccountState { gemFree = 100 };
        AccountMounts.Buy(a, MountRules.Legacy.First(m => m.Id == "stag"), 50000);
        Assert.Equal(100, a.Gems);
    }
}
