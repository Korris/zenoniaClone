using Xunit;
using ZenoniaProto.Rpg;

/// <summary>
/// The 2-skill field bosses (05/12/2026, user: "tạm thời boss map 2 skill"; ChatGPT boss-skill-count-chatgpt.txt: one AOE that forces a dodge + one signature skill):
/// Clockwork Juggernaut (Piston Quake ring round the body + Furnace Beam line) and Tempest Chieftain (Gale Prison ring with a calm eye + Stampede charge).
/// </summary>
public class FieldBossTwoSkillTests
{
    static readonly WantedSkillDef[] Jug = WantedSkillTable.ClockworkJuggernaut;
    static readonly WantedSkillDef[] Chf = WantedSkillTable.TempestChieftain;
    const float U = WantedSkillArea.TileUnits;

    [Theory]
    [InlineData("libClockworkJuggernaut")]
    [InlineData("sagTempestChieftain")]
    public void ExactlyTwoSkillsFromTheStartNoPhaseNoEnrage(string boss)
    {
        WantedSkillDef[] t = WantedSkillTable.For(boss);
        Assert.NotNull(t);
        Assert.Equal(2, t.Length);
        for (int i = 0; i < t.Length; i++)
        {
            Assert.Equal(i, t[i].Id);
            Assert.False(t[i].Enrage); Assert.False(t[i].Transition); Assert.Equal(0f, t[i].UnlockHpFraction);
            Assert.EndsWith(".", t[i].Hint); Assert.InRange(t[i].Hint.Length, 10, 80);
            Assert.InRange(t[i].TelegraphMs, 1000, 1800);
            Assert.True(t[i].CooldownMs >= t[i].TelegraphMs * 6, t[i].Name + " comes back too soon");
            Assert.InRange(t[i].DamageMult, 1.2f, 1.8f);
        }
        // both skills are in the pool at full HP and at 10 % HP (no phase gates)
        foreach (float hp in new[] { 1f, 0.1f })
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int k = 0; k < 16; k++) seen.Add(WantedSkillPicker.Pick(t, new WantedSkillClock(), hp, (k + 0.5f) / 16f));
            Assert.Equal(new System.Collections.Generic.HashSet<int> { 0, 1 }, seen);
        }
    }

    [Fact]
    public void EachBossHasOneDodgeAoeAndOneSignatureAndTheyDifferFromEachOther()
    {
        Assert.Equal(new[] { "Piston Quake", "Furnace Beam" }, System.Array.ConvertAll(Jug, s => s.Name));
        Assert.Equal(new[] { "Gale Prison", "Stampede" }, System.Array.ConvertAll(Chf, s => s.Name));
        // the AOEs: Juggernaut's is a full circle (get OUT), Chieftain's a ring (get IN to the calm eye)
        Assert.Equal(WantedAreaShape.Circle, Jug[0].Shape); Assert.Equal(0f, Jug[0].InnerSafeTiles);
        Assert.Equal(WantedAreaShape.Circle, Chf[0].Shape); Assert.True(Chf[0].InnerSafeTiles >= 2f && Chf[0].InnerSafeTiles < Chf[0].RadiusTiles * 0.5f);
        // the signatures: a burning beam vs a real charge down a 3-tile corridor (design)
        Assert.Equal(WantedAreaShape.Line, Jug[1].Shape); Assert.Equal(0, Jug[1].ChargeMs); Assert.Equal(StatusKind.Burn, Jug[1].StatusKind);
        Assert.Equal(WantedAreaShape.Line, Chf[1].Shape); Assert.True(Chf[1].ChargeMs > 0); Assert.Equal(3f, Chf[1].WidthTiles);
        Assert.InRange(WantedChargeRules.SpeedUnitsPerSec(Chf[1]), 150f, 300f); // a fast but readable dash
        // not the Aegis Arbiter's numbers
        foreach (WantedSkillDef s in Jug) Assert.DoesNotContain(WantedSkillTable.AegisArbiter, a => a.Name == s.Name);
        foreach (WantedSkillDef s in Chf) Assert.DoesNotContain(WantedSkillTable.AegisArbiter, a => a.Name == s.Name);
    }

    [Fact]
    public void GalePrisonSparesTheCalmEyeAndHitsTheBand()
    {
        WantedSkillDef g = Chf[0];
        var shape = new WantedShapeInstance { OriginX = 100f, OriginY = 100f };
        Assert.False(WantedSkillArea.Hits(g, shape, 100f, 100f));                                 // on the boss's feet
        Assert.False(WantedSkillArea.Hits(g, shape, 100f + g.InnerSafeTiles * U, 100f));          // right on the eye's edge: the margin forgives
        Assert.True(WantedSkillArea.Hits(g, shape, 100f + (g.InnerSafeTiles + 1f) * U, 100f));    // in the wind band
        Assert.True(WantedSkillArea.Hits(g, shape, 100f, 100f - (g.RadiusTiles - 0.5f) * U));
        Assert.False(WantedSkillArea.Hits(g, shape, 100f + (g.RadiusTiles + 0.1f) * U, 100f));   // outside the rim
        // a plain circle is unchanged: Piston Quake hits right under the boss
        Assert.True(WantedSkillArea.Hits(Jug[0], shape, 100f, 100f));
    }

    [Fact]
    public void FurnaceBeamAndStampedeCoverTheirLineOnly()
    {
        var shape = new WantedShapeInstance { OriginX = 0f, OriginY = 0f, DirDeg = 0f };
        Assert.True(WantedSkillArea.Hits(Jug[1], shape, 10f * U, 0f));
        Assert.False(WantedSkillArea.Hits(Jug[1], shape, 5f * U, 1.5f * U));   // beside the 2.4-wide beam
        Assert.False(WantedSkillArea.Hits(Jug[1], shape, -2f * U, 0f));        // behind the boss
        Assert.True(WantedSkillArea.Hits(Chf[1], shape, 4f * U, 1.2f * U));    // inside the 3-wide corridor
        Assert.False(WantedSkillArea.Hits(Chf[1], shape, 4f * U, 1.8f * U));
        // the charge reaches the end of the corridor exactly when its ChargeMs runs out (the FX wake uses the same clock)
        Assert.Equal(Chf[1].LengthTiles * U, WantedChargeRules.Travelled(Chf[1], Chf[1].ChargeMs), 3);
        Assert.Equal(Chf[1].LengthTiles * U * 0.5f, WantedChargeRules.Travelled(Chf[1], Chf[1].ChargeMs * 0.5f), 3);
    }
}
