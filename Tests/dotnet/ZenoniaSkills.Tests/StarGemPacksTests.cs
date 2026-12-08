using Xunit;
using ZenoniaProto.Rpg;

// Star Gem Center packs (phase 03): the ChatGPT-approved table, the first-purchase rule (base doubled, regular bonus does not stack)
// and the price label (store string when phase 02 provides it, else the VND fallback).
public class StarGemPacksTests
{
    [Fact]
    public void Table_matches_the_approved_mockup()
    {
        int[] baseGems = { 200, 500, 1000, 2000, 5000 }, bonus = { 0, 25, 100, 300, 1000 }, vnd = { 20000, 50000, 100000, 200000, 500000 };
        Assert.Equal(5, StarGemPacks.All.Length);
        for (int i = 0; i < 5; i++)
        {
            StarGemPack p = StarGemPacks.All[i];
            Assert.Equal(baseGems[i], p.BaseGems);
            Assert.Equal(bonus[i], p.Bonus);
            Assert.Equal(vnd[i], p.FallbackVnd);
            Assert.Equal(baseGems[i] + bonus[i], p.RegularTotal);
            Assert.Equal(baseGems[i] * 2, p.FirstPurchaseTotal);
        }
    }

    [Fact]
    public void Price_label_prefers_the_store_string()
    {
        StarGemPack p = StarGemPacks.All[0];
        var old = StarGemPacks.StorePrice;
        try
        {
            StarGemPacks.StorePrice = null;
            Assert.Equal("20,000 VND", StarGemPacks.PriceLabel(p));
            StarGemPacks.StorePrice = sku => sku == p.Sku ? "$0.99" : null;
            Assert.Equal("$0.99", StarGemPacks.PriceLabel(p));
            Assert.Equal("50,000 VND", StarGemPacks.PriceLabel(StarGemPacks.All[1]));
        }
        finally { StarGemPacks.StorePrice = old; }
    }

    [Fact]
    public void First_purchase_flag_comes_from_the_server()
    {
        StarGemPack p = StarGemPacks.All[2];
        StarGemPacks.FirstPurchaseUsed.Clear();
        Assert.True(StarGemPacks.FirstBonusAvailable(p));
        StarGemPacks.FirstPurchaseUsed.Add(p.Sku);
        Assert.False(StarGemPacks.FirstBonusAvailable(p));
        StarGemPacks.FirstPurchaseUsed.Clear();
    }
}
