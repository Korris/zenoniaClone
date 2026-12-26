using System.Linq;
using Xunit;
using ZenoniaProto.Rpg;

/// <summary>
/// Mounts (MountRules, 05/12/2026; cut to one mount 24/12/2026): the live table is only the free Aurora Unicorn; the old lineup sits in MountRules.Legacy.
/// Covers 4-direction view snapping, sheet rows, speed while riding, what ends a ride.
/// </summary>
public class MountRulesTests
{
    [Fact]
    public void OnlyTheAuroraUnicornIsListed()
    {
        Assert.Equal(new[] { "aurora" }, System.Array.ConvertAll(MountRules.All, m => m.Id));
        Assert.Equal("aurora", MountRules.DefaultId);
        Assert.Same(MountRules.All[0], MountRules.At(8));
        Assert.Same(MountRules.All[0], MountRules.At(-1));
        Assert.Equal(0, MountRules.IndexOf("aurora"));
    }

    [Fact]
    public void AuroraIsFreeAndNotPremium()
    {
        MountDef aurora = MountRules.Get("aurora");
        Assert.NotNull(aurora);
        Assert.Equal("Aurora Unicorn", aurora.Name);
        Assert.Equal("aurora-unicorn", aurora.Folder);
        Assert.Equal(MountCurrency.Free, aurora.Currency);
        Assert.Equal(0, aurora.Price);
        Assert.False(aurora.IsPremium);
    }

    [Fact]
    public void OldIdsAreNoLongerLookedUp()
    {
        foreach (string id in new[] { "boar", "galebeak", "stag", "leon", "frostfang", "drake", "kirin", "dragonite", "" })
        {
            Assert.Null(MountRules.Get(id));
            Assert.Equal(-1, MountRules.IndexOf(id));
        }
        Assert.Null(MountRules.Get(null));
    }

    [Fact]
    public void LegacyTableKeepsTheOldLineupForReference()
    {
        Assert.Equal(new[] { "boar", "galebeak", "stag", "leon", "frostfang", "drake", "kirin" }, System.Array.ConvertAll(MountRules.Legacy, m => m.Id));
        Assert.Equal(MountCurrency.Free, MountRules.Legacy[0].Currency);
        Assert.Equal(MountCurrency.Gold, MountRules.Legacy[1].Currency);
        Assert.Equal(MountRules.GoldMountPrice, MountRules.Legacy[1].Price);
        foreach (MountDef m in MountRules.Legacy.Where(x => x.Currency == MountCurrency.StarGem))
        {
            Assert.True(m.IsPremium, m.Id);
            Assert.Equal(990, m.Price);
        }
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
    public void AuroraIsTheNormalThirtyPercentMount()
    {
        // Free mount = normal bonus (+30 %); the +40 % premium bonus is only for Star Gem mounts
        Assert.Equal(1.30, MountRules.SpeedMul(MountRules.Get("aurora")), 6);
    }

    [Fact]
    public void PremiumIsOnlyAFewPercentFasterThanNormal()
    {
        // legacy premium vs legacy free boar: still the designed gap (06/12 user: "nhanh hơn một chút")
        double edge = MountRules.SpeedMul(MountRules.Legacy[3]) / MountRules.SpeedMul(MountRules.Legacy[0]) - 1.0;
        Assert.Equal(1.40, MountRules.SpeedMul(MountRules.Legacy[3]), 6);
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
