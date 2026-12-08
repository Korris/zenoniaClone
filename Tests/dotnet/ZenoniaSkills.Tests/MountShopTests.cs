using System.Collections.Generic;
using Xunit;
using ZenoniaProto.Rpg;

/// <summary>
/// Mount ownership and the gold buy (AccountMounts, PlayerState.Mounts, 06/12/2026): ownership is ACCOUNT data, the pick is per hero; the boar is free, Galebeak / Stag cost 50,000 G
/// once per account, premium mounts can NOT be bought with gold (only server-api's Star Gem shop adds them).
/// </summary>
public class MountShopTests
{
    static PlayerState Hero(int gold, AccountState account = null)
    {
        var p = PlayerState.NewGame("warrior");
        p.Gold = gold;
        p.AttachAccount(account ?? new AccountState());
        return p;
    }

    static AccountPets.Outcome BuyWithGold(AccountState a, string id, int gold) { return AccountMounts.Buy(a, MountRules.Get(id), gold); }

    [Fact]
    public void OnlyTheBoarIsOwnedAtFirst()
    {
        PlayerState p = Hero(0);
        foreach (MountDef m in MountRules.All) Assert.Equal(m.Currency == MountCurrency.Free, p.OwnsMount(m.Id));
        Assert.False(p.OwnsMount("nope"));
        Assert.Equal(MountRules.DefaultId, p.MountPick);
    }

    [Fact]
    public void GaleAndStagCost50kGoldPaidOnceAndOwnedByTheAccount()
    {
        var a = new AccountState();
        AccountPets.Outcome o = BuyWithGold(a, "galebeak", 50005);
        Assert.True(o.Result.Ok, o.Result.Text);
        Assert.Equal(-50000, o.GoldDelta);
        Assert.Contains("galebeak", a.mounts);
        PlayerState a1 = Hero(0, a), a2 = Hero(0, a); // two heroes of the same account both own it
        Assert.True(a1.OwnsMount("galebeak") && a2.OwnsMount("galebeak"));
        AccountPets.Outcome again = BuyWithGold(a, "galebeak", 999999);
        Assert.False(again.Result.Ok);
        Assert.Equal(0, again.GoldDelta);
        Assert.Single(a.mounts);
    }

    [Fact]
    public void ShortOfGoldFailsCleanly()
    {
        var a = new AccountState();
        AccountPets.Outcome o = BuyWithGold(a, "stag", 49999);
        Assert.False(o.Result.Ok);
        Assert.Contains("Not enough gold", o.Result.Text);
        Assert.Empty(a.mounts);
    }

    [Fact]
    public void PremiumMountsCannotBeBoughtWithGold()
    {
        var a = new AccountState();
        foreach (string id in new[] { "leon", "frostfang", "drake", "kirin" })
        {
            AccountPets.Outcome o = BuyWithGold(a, id, 100_000_000);
            Assert.False(o.Result.Ok, id);
            Assert.Equal(0, o.GoldDelta);
        }
        Assert.Empty(a.mounts);
    }

    [Fact]
    public void FreeOrUnknownMountsCannotBeBought()
    {
        var a = new AccountState();
        Assert.False(BuyWithGold(a, "boar", 1_000_000).Result.Ok);
        Assert.False(BuyWithGold(a, "dragonite", 1_000_000).Result.Ok);
        Assert.False(AccountMounts.Buy(a, null, 1_000_000).Result.Ok);
        Assert.Empty(a.mounts);
    }

    [Fact]
    public void SelectOnlyOwned()
    {
        var a = new AccountState();
        PlayerState p = Hero(0, a);
        Assert.False(p.SelectMount("drake").Ok);
        Assert.False(p.SelectMount("stag").Ok); // not bought yet
        Assert.Equal(MountRules.DefaultId, p.MountPick);
        a.mounts.Add("stag");
        Assert.True(p.SelectMount("stag").Ok);
        Assert.Equal("stag", p.MountPick);
    }

    [Fact]
    public void CycleSkipsMountsNotOwned()
    {
        var a = new AccountState();
        a.mounts.Add("drake"); // a premium one (as server-api would have added it)
        PlayerState p = Hero(0, a);
        var seen = new List<string>();
        for (int i = 0; i < 4; i++) seen.Add(p.CycleMount().Id);
        Assert.Equal(new[] { "drake", "boar", "drake", "boar" }, seen);
    }

    [Fact]
    public void PickSurvivesTheSaveButAPickTheAccountLostFallsBack()
    {
        var a = new AccountState();
        a.mounts.Add("galebeak");
        PlayerState p = Hero(0, a);
        Assert.True(p.SelectMount("galebeak").Ok);
        SaveData saved = SaveSerializer.Parse(SaveSerializer.ToJson(SaveSerializer.Capture(p, false, 0f, 0f, false, 1)));
        Assert.Equal("galebeak", saved.mountPick);
        PlayerState back = SaveSerializer.Restore(saved);
        back.AttachAccount(a);
        Assert.Equal("galebeak", back.MountPick);
        PlayerState other = SaveSerializer.Restore(saved);
        other.AttachAccount(new AccountState()); // an account that does not own it (edited save, other account)
        Assert.Equal(MountRules.DefaultId, other.MountPick);
    }

    [Fact]
    public void TamperedSaveAndAccountAreSanitised()
    {
        SaveData d = SaveSerializer.Capture(Hero(0), false, 0f, 0f, false, 1);
        d.mountPick = "unicorn";
        Assert.Equal(MountRules.DefaultId, SaveSerializer.Parse(SaveSerializer.ToJson(d)).mountPick);
        var raw = new AccountState { mounts = new List<string> { "kirin", "kirin", "boar", "unicorn", "stag" }, gemPaid = -5, gemFree = 3 };
        AccountState clean = AccountState.Sanitize(raw);
        Assert.Equal(new[] { "kirin", "stag" }, clean.mounts);
        Assert.Equal(0, clean.gemPaid);
        Assert.Equal(3, clean.Gems);
    }

    [Fact]
    public void AccountCopyKeepsMountsAndGems()
    {
        var a = new AccountState { gemFree = 10, gemPaid = 5 };
        a.mounts.Add("leon");
        AccountState c = a.Clone();
        c.mounts.Add("kirin");
        Assert.Single(a.mounts); // a deep copy
        var live = new AccountState();
        live.CopyFrom(c);
        Assert.Equal(new[] { "leon", "kirin" }, live.mounts);
        Assert.Equal(15, live.Gems);
    }

    [Fact]
    public void OldSaveWithoutMountPickLoadsDefaults()
    {
        string json = SaveSerializer.ToJson(SaveSerializer.Capture(Hero(0), false, 0f, 0f, false, 1)).Replace("\"mountPick\"", "\"oldPick\"");
        PlayerState back = SaveSerializer.Restore(SaveSerializer.Parse(json));
        Assert.Equal(MountRules.DefaultId, back.MountPick);
    }
}
