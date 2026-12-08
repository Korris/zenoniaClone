using Xunit;
using ZenoniaProto.Rpg;

/// <summary>Mounts (MountRules, 05/12/2026): 4-direction view snapping, sheet rows, speed while riding, what ends a ride.</summary>
public class MountRulesTests
{
    [Fact]
    public void FreeMountsThenShopMounts()
    {
        Assert.Equal(new[] { "boar", "galebeak", "stag", "leon", "frostfang", "drake", "kirin" }, System.Array.ConvertAll(MountRules.All, m => m.Id));
        Assert.Same(MountRules.All[0], MountRules.At(7));
        Assert.Same(MountRules.All[6], MountRules.At(-1));
    }

    [Fact]
    public void BoarIsFreeGaleAndStagCostGoldTheFourPremiumCostStarGem()
    {
        foreach (MountDef m in MountRules.All)
        {
            MountCurrency want = m.Id == "boar" ? MountCurrency.Free : m.Id == "galebeak" || m.Id == "stag" ? MountCurrency.Gold : MountCurrency.StarGem;
            Assert.Equal(want, m.Currency);
            Assert.Equal(m.Currency == MountCurrency.StarGem, m.IsPremium);
        }
        Assert.Equal(0, MountRules.Get("boar").Price);
        Assert.Equal(50000, MountRules.Get("galebeak").Price);
        Assert.Equal(50000, MountRules.Get("stag").Price);
        foreach (string id in new[] { "leon", "frostfang", "drake", "kirin" }) Assert.Equal(990, MountRules.Get(id).Price);
    }

    [Fact]
    public void CardinalsStay()
    {
        foreach (int d in new[] { 0, 2, 4, 6 }) Assert.Equal(d, MountRules.SnapDir8(d, 0));
    }

    [Fact]
    public void DiagonalKeepsPreviousCardinalWhenItIsOneOfItsAxes()
    {
        Assert.Equal(0, MountRules.SnapDir8(1, 0)); // down-right after down: stays down
        Assert.Equal(2, MountRules.SnapDir8(1, 2)); // down-right after right: stays right
        Assert.Equal(4, MountRules.SnapDir8(5, 4)); // up-left after up: stays up
        Assert.Equal(6, MountRules.SnapDir8(7, 6));
    }

    [Fact]
    public void DiagonalFromElsewhereTakesTheSideView()
    {
        Assert.Equal(2, MountRules.SnapDir8(1, 6)); // down-right after left -> right
        Assert.Equal(2, MountRules.SnapDir8(3, 0)); // up-right after down -> right
        Assert.Equal(6, MountRules.SnapDir8(5, 0)); // up-left after down -> left
        Assert.Equal(6, MountRules.SnapDir8(7, 2)); // down-left after right -> left
        Assert.Equal(6, MountRules.SnapDir8(-1, 2)); // wraps
    }

    [Fact]
    public void SheetRowsAreDownUpLeftRight()
    {
        Assert.Equal(0, MountRules.SheetRow(0));
        Assert.Equal(1, MountRules.SheetRow(4));
        Assert.Equal(2, MountRules.SheetRow(6));
        Assert.Equal(3, MountRules.SheetRow(2));
    }

    [Fact]
    public void SpeedBonusOnlyWhileRiding()
    {
        Assert.Equal(1.0, MountRules.SpeedMul(null));
        foreach (MountDef m in MountRules.All) Assert.True(MountRules.SpeedMul(m) > 1.0);
    }

    [Fact]
    public void NormalMountsAreThirtyPercentPremiumFortyPercent()
    {
        foreach (string id in new[] { "boar", "galebeak", "stag" }) Assert.Equal(1.30, MountRules.SpeedMul(MountRules.Get(id)), 6);
        foreach (string id in new[] { "leon", "frostfang", "drake", "kirin" }) Assert.Equal(1.40, MountRules.SpeedMul(MountRules.Get(id)), 6);
        double edge = MountRules.SpeedMul(MountRules.Get("leon")) / MountRules.SpeedMul(MountRules.Get("boar")) - 1.0; // premium is only a little faster
        Assert.InRange(edge, 0.05, 0.10);
    }

    [Fact]
    public void AnyCombatEventEndsTheRide()
    {
        Assert.False(MountRules.BreaksRide(false, false, false, false, false));
        Assert.True(MountRules.BreaksRide(true, false, false, false, false));
        Assert.True(MountRules.BreaksRide(false, true, false, false, false));
        Assert.True(MountRules.BreaksRide(false, false, true, false, false));
        Assert.True(MountRules.BreaksRide(false, false, false, true, false));
        Assert.True(MountRules.BreaksRide(false, false, false, false, true));
    }
}
