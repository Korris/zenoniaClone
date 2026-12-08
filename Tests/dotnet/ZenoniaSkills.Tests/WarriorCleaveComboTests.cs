using System.Collections.Generic;
using Xunit;
using ZenoniaProto;
using ZenoniaProto.Rpg;

/// <summary>Warrior 4-hit cleave combo (2026-12-07, docs/reference/combat/basic-combo-design-chatgpt.txt): timing, damage, fan pick, cap, dedupe, skill bonus.</summary>
public class WarriorCleaveComboTests
{
    static ComboHit[] W => ComboConfigs.WarriorHits;

    [Fact]
    public void ChainIsFourHitsOf320_320_360_600Ms()
    {
        Assert.Equal(4, W.Length);
        float[] total = { 320f, 320f, 360f, 600f };
        float sum = 0f;
        for (int i = 0; i < 4; i++) { Assert.Equal(total[i], W[i].TotalMs, 3); sum += W[i].TotalMs; }
        Assert.Equal(1600f, sum, 3);
    }

    [Fact]
    public void BlowLandsOnTheImpactFrameAt30Percent()
    {
        // WarriorSlashFeel's 8-frame table puts the impact frame f4 at 120 / 400 = 30 % of the swing, scaled to every step
        foreach (ComboHit h in W) Assert.InRange(h.WindupMs / h.TotalMs, 0.299f, 0.301f);
    }

    [Fact]
    public void ArcsRadiiHitStopMatchTheDesign()
    {
        float[] arc = { 100f, 120f, 100f, 160f }, radius = { 24f, 24f, 26f, 32f }, stop = { 35f, 40f, 45f, 75f };
        for (int i = 0; i < 4; i++)
        {
            CleaveDef c = W[i].Cleave;
            Assert.NotNull(c);
            Assert.Equal(arc[i], c.ArcDeg);
            Assert.Equal(radius[i], c.Radius);
            Assert.Equal(stop[i], c.HitStopMs);
            Assert.InRange(c.SideMult, 0.6f, 0.8f);
            Assert.InRange(c.MaxTargets, 4, 6);
            Assert.True(c.HitStopMs < W[i].ActiveMs + W[i].RecoverMs); // the hold fits inside the step (no extra cycle time)
        }
    }

    [Fact]
    public void SingleTargetDpsEqualsTheOldSingleSlash()
    {
        // old: one 400 ms slash at 1.75x = 4.375x per second
        float mult = 0f, ms = 0f;
        foreach (ComboHit h in W) { mult += h.Mult; ms += h.TotalMs; }
        Assert.Equal(7.0f, mult, 3); // 1.4 + 1.4 + 1.75 + 2.45
        Assert.Equal(1.75f / 400f, mult / ms, 5);
        Assert.Equal(2.5f, 4f / (ms / 1000f), 3); // hits per second unchanged too (defence is taken per hit)
        Assert.Equal(new[] { 1.4f, 1.4f, 1.75f, 2.45f }, new[] { W[0].Mult, W[1].Mult, W[2].Mult, W[3].Mult });
    }

    [Fact]
    public void ChainRunsOneToFourThenRestartsAtOne()
    {
        var combo = new ComboSystem(W, CleaveRules.WarriorChainWindowMs, CleaveRules.WarriorInputBufferMs);
        var ev = new List<ComboEvent>();
        var steps = new List<int>();
        for (int t = 0; t < 2000; t += 10) // attack held: pressed every 10 ms tick
        {
            combo.PressAttack();
            ev.Clear();
            combo.Update(10f, ev);
            foreach (ComboEvent e in ev) if (e.Type == ComboEventType.Hit) steps.Add(e.Step);
        }
        Assert.True(steps.Count >= 5);
        Assert.Equal(new[] { 1, 2, 3, 4, 1 }, steps.GetRange(0, 5).ToArray());
    }

    [Fact]
    public void PauseLongerThanTheChainWindowRestartsAtHitOne()
    {
        var combo = new ComboSystem(W, CleaveRules.WarriorChainWindowMs, CleaveRules.WarriorInputBufferMs);
        var ev = new List<ComboEvent>();
        combo.PressAttack();
        combo.Update(400f, ev); // hit 1 done
        Assert.False(combo.IsAttacking);
        combo.Update(800f, ev); // inside 900 ms
        combo.PressAttack();
        Assert.Equal(2, combo.Step);
        combo.Update(400f, ev);
        combo.Update(1000f, ev); // past 900 ms
        combo.PressAttack();
        Assert.Equal(1, combo.Step);
    }

    [Fact]
    public void InputBufferOnlyKeepsPressesNearTheSwingEnd()
    {
        var combo = new ComboSystem(W, CleaveRules.WarriorChainWindowMs, CleaveRules.WarriorInputBufferMs);
        var ev = new List<ComboEvent>();
        combo.PressAttack();
        combo.Update(50f, ev);
        combo.PressAttack(); // 270 ms left > 180: dropped
        combo.Update(300f, ev);
        Assert.False(combo.IsAttacking); // no next hit started
        combo.Reset();
        combo.PressAttack();
        combo.Update(200f, ev);
        combo.PressAttack(); // 120 ms left: buffered
        combo.Update(130f, ev);
        Assert.True(combo.IsAttacking);
        Assert.Equal(2, combo.Step);
    }

    [Fact]
    public void SkillResetsTheChainToHitOne()
    {
        var combo = new ComboSystem(W, CleaveRules.WarriorChainWindowMs, CleaveRules.WarriorInputBufferMs);
        var ev = new List<ComboEvent>();
        combo.PressAttack();
        combo.Update(400f, ev);
        combo.PressAttack();
        Assert.Equal(2, combo.Step);
        combo.Reset(); // HeroController.TryCastSkill
        combo.PressAttack();
        Assert.Equal(1, combo.Step);
    }

    static CleaveBody Box(float cx, float cy, float half = 4f, bool alive = true) => new CleaveBody(cx - half, cy - half, cx + half, cy + half, alive);

    [Fact]
    public void FanPicksPrimaryFirstThenMonstersInsideTheArc()
    {
        var bodies = new List<CleaveBody>
        {
            Box(14f, 0f),     // 0 primary, right
            Box(18f, 12f),    // 1 in the fan (~34 deg up), edge ~ 16
            Box(-20f, 0f),    // 2 behind: outside a 100 deg fan
            Box(60f, 0f),     // 3 too far
            Box(10f, -14f, 4f, false), // 4 dead
            Box(16f, -10f),   // 5 in the fan, below
        };
        var picks = new List<int>();
        CleaveRules.Select(0f, 0f, 0f, 100f, 24f, bodies, 0, 6, picks);
        Assert.Equal(0, picks[0]);
        Assert.Contains(1, picks);
        Assert.Contains(5, picks);
        Assert.DoesNotContain(2, picks);
        Assert.DoesNotContain(3, picks);
        Assert.DoesNotContain(4, picks);
        // the wide finisher (160 deg, r32) reaches further but still not straight behind
        CleaveRules.Select(0f, 0f, 0f, 160f, 32f, bodies, 0, 6, picks);
        Assert.DoesNotContain(2, picks);
    }

    [Fact]
    public void NoLockedMonsterHitsNothing()
    {
        var bodies = new List<CleaveBody> { Box(10f, 0f) };
        var picks = new List<int>();
        CleaveRules.Select(0f, 0f, 0f, 160f, 32f, bodies, -1, 6, picks);
        Assert.Empty(picks);
    }

    [Fact]
    public void CapKeepsTheNearestAndThePrimary()
    {
        var bodies = new List<CleaveBody>();
        for (int i = 0; i < 12; i++) bodies.Add(Box(8f + i * 1.5f, (i % 3 - 1) * 4f, 2f));
        int primary = 11; // the farthest one is locked: still hit
        var picks = new List<int>();
        CleaveRules.Select(0f, 0f, 0f, 160f, 32f, bodies, primary, 6, picks);
        Assert.Equal(6, picks.Count);
        Assert.Equal(primary, picks[0]);
        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, picks.GetRange(1, 5).ToArray());
    }

    [Fact]
    public void DamageSplitIsFullOnTheLockedAndSideShareOnOthers()
    {
        CleaveDef c = W[3].Cleave;
        Assert.Equal(1f, CleaveRules.Share(true, c.SideMult));
        Assert.Equal(0.75f, CleaveRules.Share(false, c.SideMult));
    }

    [Fact]
    public void LedgerPaysEachAttackHitTargetOnce()
    {
        var l = new CleaveHitLedger();
        Assert.True(l.TryClaim(7, 1, 100));
        Assert.False(l.TryClaim(7, 1, 100));
        Assert.True(l.TryClaim(7, 1, 101));
        Assert.True(l.TryClaim(7, 2, 100));
        Assert.True(l.TryClaim(8, 1, 100)); // a new attack
    }

    [Fact]
    public void FinisherBonusIsOnceAndOnlyWithinTwoSeconds()
    {
        var b = new FinisherSkillBonusState();
        Assert.False(b.OnSkillCast(100f, 500f)); // never armed
        Assert.Equal(1f, b.SkillMul(200f));
        b.Arm(1000f);
        Assert.True(b.OnSkillCast(2900f, 500f));
        Assert.Equal(1.1f, b.SkillMul(3000f), 4);
        Assert.Equal(1f, b.SkillMul(3500f));
        Assert.False(b.OnSkillCast(3600f, 500f)); // used up: no stacking
        b.Arm(5000f);
        Assert.False(b.OnSkillCast(7100f, 500f)); // too late
    }
}
