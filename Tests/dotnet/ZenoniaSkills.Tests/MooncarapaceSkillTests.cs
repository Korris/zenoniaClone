using Xunit;
using ZenoniaProto.Rpg;

/// <summary>
/// Mooncarapace, the Lunar Reef Temple boss (05/12/2026; user: a map / dungeon boss gets exactly 2 skills): Lunar Undertow (a circle round it) + Moonclaw Eclipse (TWIN fans
/// either side of its facing with a safe corridor straight ahead, WantedSkillDef.TwinGapDeg), no phase, no enrage.
/// </summary>
public class MooncarapaceSkillTests
{
    const float U = WantedSkillArea.TileUnits;

    [Fact]
    public void ExactlyTwoSkillsNoPhaseNoEnrage()
    {
        WantedSkillDef[] t = WantedSkillTable.For("canMooncarapace");
        Assert.NotNull(t);
        Assert.Equal(2, t.Length);
        Assert.Equal(WantedAreaShape.Circle, t[0].Shape);
        Assert.Equal(WantedAreaShape.Cone, t[1].Shape);
        foreach (WantedSkillDef s in t) { Assert.False(s.Enrage); Assert.Equal(0f, s.UnlockHpFraction); Assert.InRange(s.TelegraphMs, 1000, 1800); Assert.True(s.CooldownMs >= s.TelegraphMs * 6); }
    }

    [Fact]
    public void MoonclawEclipseHitsBothSidesButNotTheCorridorAheadOrBehind()
    {
        WantedSkillDef eclipse = WantedSkillTable.Mooncarapace[1];
        var shape = new WantedShapeInstance { OriginX = 0f, OriginY = 0f, DirDeg = 0f };   // facing +x
        Assert.False(WantedSkillArea.Hits(eclipse, shape, 4f * U, 0f));            // straight ahead: the safe corridor
        Assert.False(WantedSkillArea.Hits(eclipse, shape, 4f * U, 0.6f * U));      // still inside the 26 deg corridor
        Assert.False(WantedSkillArea.Hits(eclipse, shape, -4f * U, 0f));           // behind it
        Assert.True(WantedSkillArea.Hits(eclipse, shape, 0f, 4f * U));             // its left (90 deg)
        Assert.True(WantedSkillArea.Hits(eclipse, shape, 0f, -4f * U));            // its right
        Assert.True(WantedSkillArea.Hits(eclipse, shape, 3f * U, 3f * U));         // 45 deg, inside a fan
        Assert.False(WantedSkillArea.Hits(eclipse, shape, 0f, 8f * U));            // out of reach (7 tiles)
    }

    [Fact]
    public void LunarUndertowIsAPlainCircleRoundTheBoss()
    {
        WantedSkillDef u = WantedSkillTable.Mooncarapace[0];
        var shape = new WantedShapeInstance { OriginX = 0f, OriginY = 0f, DirDeg = 0f };
        Assert.True(WantedSkillArea.Hits(u, shape, 0f, 5f * U));
        Assert.False(WantedSkillArea.Hits(u, shape, 0f, 6f * U));
    }
}
