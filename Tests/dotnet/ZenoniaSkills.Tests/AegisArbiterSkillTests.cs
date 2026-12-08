using Xunit;
using ZenoniaProto.Rpg;

/// <summary>
/// Aegis Arbiter, the Hall of Judgement boss (05/12/2026): five skills in three phases (ChatGPT design hall-of-judgement-design-chatgpt.txt): The Trial (Verdict Slash +
/// Divine Sentence), The Judgement below 70 % (+ Weight of Sin, Rain of Judgement: UnlockHpFraction), The Final Verdict below 30 % (+ Final Verdict: Enrage).
/// </summary>
public class AegisArbiterSkillTests
{
    static readonly WantedSkillDef[] T = WantedSkillTable.AegisArbiter;

    [Fact]
    public void FiveSkillsWithTheirIdsAndOnlyTheLastIsTheEnrage()
    {
        Assert.Same(T, WantedSkillTable.For("libAegisArbiter"));
        Assert.Equal(5, T.Length);
        Assert.True(T.Length <= new WantedSkillClock().CooldownLeft.Length);
        for (int i = 0; i < T.Length; i++) { Assert.Equal(i, T[i].Id); Assert.Equal(i == 4, T[i].Enrage); Assert.False(T[i].Transition); }
        Assert.Equal(new[] { "Verdict Slash", "Divine Sentence", "Weight of Sin", "Rain of Judgement", "Final Verdict" }, System.Array.ConvertAll(T, s => s.Name));
        foreach (WantedSkillDef s in T) { Assert.EndsWith(".", s.Hint); Assert.InRange(s.Hint.Length, 10, 80); }
    }

    [Fact]
    public void PhasesUnlockTheSkillsAt70And30PercentHp()
    {
        int[] Pool(float hp)
        {
            var clock = new WantedSkillClock();
            var ids = new System.Collections.Generic.List<int>();
            for (int k = 0; k < 64; k++)
            {
                int pick = WantedSkillPicker.Pick(T, clock, hp, (k + 0.5f) / 64f);
                if (pick >= 0 && !ids.Contains(pick)) ids.Add(pick);
            }
            ids.Sort();
            return ids.ToArray();
        }
        Assert.Equal(new[] { 0, 1 }, Pool(1f));
        Assert.Equal(new[] { 0, 1 }, Pool(0.71f));
        Assert.Equal(new[] { 0, 1, 2, 3 }, Pool(0.69f));
        Assert.Equal(new[] { 0, 1, 2, 3 }, Pool(0.31f));
        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, Pool(0.29f));
    }

    [Fact]
    public void WarningsAreReadableAndTheBigOnesWarnLonger()
    {
        foreach (WantedSkillDef s in T)
        {
            Assert.InRange(s.TelegraphMs, 900, 2800);
            Assert.True(s.CooldownMs >= s.TelegraphMs * 4, s.Name + " comes back too soon");
            Assert.InRange(s.DamageMult, 1f, 2f);
        }
        Assert.True(T[4].TelegraphMs > T[2].TelegraphMs && T[2].TelegraphMs > T[1].TelegraphMs && T[1].TelegraphMs > T[0].TelegraphMs);
        // Weight of Sin: exactly half the hall is safe; Final Verdict: one lane about 5 tiles wide 6 tiles out (ChatGPT: "hành lang an toàn rộng 5 ô")
        Assert.Equal(180f, T[2].SafeArcDeg); Assert.Equal(1, T[2].SafeArcCount);
        float laneAt6 = 2f * 6f * (float)System.Math.Tan(T[4].SafeArcDeg * 0.5f * System.Math.PI / 180.0);
        Assert.InRange(laneAt6, 4.5f, 6f);
        // Rain of Judgement lays 5 circles even against one hero
        Assert.True(T[3].OnPlayers); Assert.Equal(5, T[3].Count); Assert.True(T[3].ScatterTiles > T[3].RadiusTiles * 2f);
    }

    [Fact]
    public void TheSafeHalfOfWeightOfSinReallyIsSafe()
    {
        var shape = new WantedShapeInstance { OriginX = 0f, OriginY = 0f, DirDeg = 0f }; // safe half faces +X
        float u = WantedSkillArea.TileUnits;
        Assert.False(WantedSkillArea.Hits(T[2], shape, 5f * u, 3f * u));
        Assert.True(WantedSkillArea.Hits(T[2], shape, -5f * u, 3f * u));
        Assert.False(WantedSkillArea.Hits(T[2], shape, -12f * u, 0f));   // outside the circle
    }
}
