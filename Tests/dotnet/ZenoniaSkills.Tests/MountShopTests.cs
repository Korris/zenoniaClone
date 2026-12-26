using System.Collections.Generic;
using System.Linq;
using Xunit;
using ZenoniaProto.Rpg;

/// <summary>
/// Mount ownership (AccountMounts, PlayerState.Mounts; cut to one mount 24/12/2026): ownership is ACCOUNT data, the pick is per hero. The live table is only the free
/// Aurora Unicorn, so every hero owns it from the start. Old ids (boar, galebeak, stag, premium ones) are unknown now: they cannot be bought, selected or kept.
/// The gold-buy rule itself stays in AccountMounts, so it is still tested on the Legacy defs (MountRules.Legacy), the way a rollback would use it.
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

    /// <summary>Live mount, or a legacy def (rule tests only: the table no longer lists it).</summary>
    static MountDef AnyDef(string id) { return MountRules.Get(id) ?? MountRules.Legacy.FirstOrDefault(m => m.Id == id); }

    static AccountPets.Outcome BuyWithGold(AccountState a, string id, int gold) { return AccountMounts.Buy(a, AnyDef(id), gold); }

    [Fact]
    public void AuroraIsOwnedFromTheStart()
    {
        PlayerState p = Hero(0);
        Assert.True(p.OwnsMount("aurora"));
        Assert.Equal(MountRules.DefaultId, p.MountPick);
        Assert.Equal("aurora", p.PickedMount.Id);
    }

    [Fact]
    public void OldIdsAreNotOwnedByAnyone()
    {
        PlayerState p = Hero(0);
        foreach (string id in new[] { "boar", "galebeak", "stag", "leon", "drake", "nope" }) Assert.False(p.OwnsMount(id), id);
        Assert.False(AccountMounts.Owns(new AccountState { mounts = new List<string> { "stag" } }, "stag"));
    }

    [Fact]
    public void GoldMountRuleStillWorksOnLegacyDefs()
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
    public void NothingLeftInTheShopCanBeBoughtWithGold()
    {
        var a = new AccountState();
        // the live table has no gold mount; the legacy premium ones and the free aurora are all refused, whatever the gold
        foreach (string id in new[] { "aurora", "leon", "frostfang", "drake", "kirin" })
        {
            AccountPets.Outcome o = BuyWithGold(a, id, 100_000_000);
            Assert.False(o.Result.Ok, id);
            Assert.Equal(0, o.GoldDelta);
        }
        Assert.False(BuyWithGold(a, "dragonite", 1_000_000).Result.Ok);
        Assert.False(AccountMounts.Buy(a, null, 1_000_000).Result.Ok);
        Assert.Empty(a.mounts);
    }

    [Fact]
    public void SelectOnlyOwned()
    {
        var a = new AccountState();
        PlayerState p = Hero(0, a);
        Assert.True(p.SelectMount("aurora").Ok);
        Assert.False(p.SelectMount("drake").Ok);  // unknown now
        Assert.False(p.SelectMount("stag").Ok);   // unknown now, even if an old account still lists it
        a.mounts.Add("stag");
        Assert.False(p.SelectMount("stag").Ok);
        Assert.Equal("aurora", p.MountPick);
    }

    [Fact]
    public void CycleStaysOnTheOnlyMount()
    {
        var a = new AccountState();
        a.mounts.Add("drake"); // an old premium id the account still holds: ignored, not ridden
        PlayerState p = Hero(0, a);
        var seen = new List<string>();
        for (int i = 0; i < 4; i++) seen.Add(p.CycleMount().Id);
        Assert.Equal(new[] { "aurora", "aurora", "aurora", "aurora" }, seen);
    }

    [Fact]
    public void PickSurvivesTheSaveButAnUnknownOldPickFallsBackToAurora()
    {
        var a = new AccountState();
        PlayerState p = Hero(0, a);
        Assert.True(p.SelectMount("aurora").Ok);
        SaveData saved = SaveSerializer.Parse(SaveSerializer.ToJson(SaveSerializer.Capture(p, false, 0f, 0f, false, 1)));
        Assert.Equal("aurora", saved.mountPick);
        PlayerState back = SaveSerializer.Restore(saved);
        back.AttachAccount(a);
        Assert.Equal("aurora", back.MountPick);

        // a save from before the cut still points at galebeak: the hero rides aurora
        saved.mountPick = "galebeak";
        PlayerState old = SaveSerializer.Restore(saved);
        old.AttachAccount(new AccountState { mounts = new List<string> { "galebeak" } });
        Assert.Equal(MountRules.DefaultId, old.MountPick);
    }

    [Fact]
    public void TamperedSaveAndAccountAreSanitised()
    {
        SaveData d = SaveSerializer.Capture(Hero(0), false, 0f, 0f, false, 1);
        d.mountPick = "unicorn";
        Assert.Equal(MountRules.DefaultId, SaveSerializer.Parse(SaveSerializer.ToJson(d)).mountPick);
        // only live NON-free ids survive; none exist now, so the owned list is empty (aurora is free: never listed)
        var raw = new AccountState { mounts = new List<string> { "kirin", "kirin", "boar", "unicorn", "stag", "aurora" }, gemPaid = -5, gemFree = 3 };
        AccountState clean = AccountState.Sanitize(raw);
        Assert.Empty(clean.mounts);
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
