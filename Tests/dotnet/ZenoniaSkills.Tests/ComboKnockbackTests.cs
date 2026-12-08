using Xunit;
using ZenoniaProto;
using ZenoniaProto.Rpg;

/// <summary>
/// 2026-11-15 (docs/reference/combo-knockback-chatgpt.md): only the combo finisher pushes a monster (four-step chains; the Warrior and, since 2026-12-03, the Assassin are one step that never pushes). Hits 1-3 of every class carry no knockback,
/// so they never pause the monster's AI nor stretch its windup; the finisher's slide (knockback x 1.35 over 170 ms, Monster.TakeHit with FX on)
/// matches the distances chosen with ChatGPT, and a push during a windup costs the monster that strike plus a 300 ms recovery.
/// </summary>
public class ComboKnockbackTests
{
    const float SlideSeconds = 0.17f, FxKnockMultiplier = 1.35f; // FeelConfig.KnockbackMs, FeelConfig.KnockbackMultiplier

    public static TheoryData<string, float> Finishers()
    {
        return new TheoryData<string, float>
        {
            { "fighter", 22f }, { "wizard", 18f }, { "mechanic", 20f }, { "cleric", 16f },
        };
    }

    static ComboHit[] HitsOf(string cls)
    {
        switch (cls)
        {
            case "fighter": return ComboConfigs.FighterHits;
            case "wizard": return ComboConfigs.WizardHits;
            case "mechanic": return ComboConfigs.MechanicHits;
            default: return ComboConfigs.ClericHits;
        }
    }

    [Theory]
    [MemberData(nameof(Finishers))]
    public void OnlyTheFinisherPushes(string cls, float finisherUnits)
    {
        ComboHit[] h = HitsOf(cls);
        Assert.Equal(4, h.Length);
        for (int i = 0; i < 3; i++) Assert.Equal(0f, h[i].Knockback);
        float slide = h[3].Knockback * FxKnockMultiplier * SlideSeconds;
        Assert.InRange(slide, finisherUnits * 0.9f, finisherUnits * 1.1f);
    }

    [Fact]
    public void MultiStabStepPushesOnlyWithItsLastStab()
    {
        // the two-stab rule stays in ComboHit (the Assassin finisher that used it became one slash on 2026-12-03)
        var fin = new ComboHit(80f, 110f, 180f, 2f, 30f, 30f, 61f, 0f, 1f, null, 2);
        Assert.Equal(0f, fin.KnockbackFor(false)); // first stab: keeps the monster in reach, no windup cancel
        Assert.Equal(fin.Knockback, fin.KnockbackFor(true));
        ComboHit single = ComboConfigs.FighterHits[3]; // one-stab steps push with their only hit
        Assert.Equal(single.Knockback, single.KnockbackFor(false));
    }

    [Fact]
    public void AssassinIsOneSlashInPlace()
    {
        // 2026-12-03 (user: "chỉ đánh 1 cái và ko cần di chuyển tới như bản cũ"): one melee slash, no step forward, no push, one stab
        ComboHit h = Assert.Single(ComboConfigs.AssassinHits);
        Assert.Null(h.Bolt);
        Assert.Equal(0f, h.StepPx);
        Assert.Equal(0f, h.Knockback);
        Assert.Equal(1, h.Stabs);
        Assert.Equal(2, (int)(h.WindupMs / h.TotalMs * 8f)); // lands on frame index 2 (F3) of the 8-frame attack body
        // same damage per second as the old 4-step chain at level 1 (0.98 + 1.1 + 1.24 + 2.08 over 1040 ms), within 3 %
        Assert.InRange(h.Mult / h.TotalMs, 5.40f / 1040f * 0.97f, 5.40f / 1040f * 1.03f);
        // locked on one monster like the Warrior (HeroClassDef.LockTargetMelee): reach = chest to the body edge, a dagger no longer than the sword
        Assert.InRange(h.Reach + LockTargetRules.ReachSlack, 8f, ComboConfigs.WarriorHits[0].Reach + LockTargetRules.ReachSlack);
    }

    [Theory]
    [InlineData("assassin")] // the Warrior was one step too until 2026-12-07 (now the 4-hit cleave combo, WarriorCleaveComboTests)
    public void OneStepChainsDealTheirFlatMultiplierEverySlash(string cls)
    {
        // user 03/12 on the Assassin bonus: "như các nhân vật khác giống warrior". The game resolves every hit with MultiplierFor(step, 1)
        // (HeroController.Combat / LockTarget), so a one-step chain deals its flat Mult on every slash, the same for both classes
        ComboHit[] hits = cls == "warrior" ? ComboConfigs.WarriorHits : ComboConfigs.AssassinHits;
        var combo = new ComboSystem(hits, 400f);
        Assert.Equal(1, combo.HitCount);
        Assert.Equal(hits[0].Mult, combo.MultiplierFor(1, 1));
    }

    [Fact]
    public void WarriorComboNeverPushes()
    {
        // 2026-11-20: no push (the locked monster stays in reach); 2026-12-08 combo feel pass: only hit 4 pushes, short (<= 8 units after
        // FeelConfig's x1.35 over 0.17 s) so the monster stays inside the next chain's reach
        Assert.Equal(4, ComboConfigs.WarriorHits.Length);
        for (int i = 0; i < 3; i++) Assert.Equal(0f, ComboConfigs.WarriorHits[i].Knockback);
        float push = ComboConfigs.WarriorHits[3].Knockback * 1.35f * 0.17f;
        Assert.InRange(push, 3f, 8f);
        foreach (ComboHit h in ComboConfigs.WarriorHits) Assert.Null(h.Bolt);
    }

    [Fact]
    public void OnlyARealDisableDropsThePendingStab()
    {
        Assert.False(StatusRules.CancelsPendingStab(StatusKind.None, 0f)); // plain hit: the committed second stab still lands
        Assert.False(StatusRules.CancelsPendingStab(StatusKind.Slow, 0f));
        Assert.False(StatusRules.CancelsPendingStab(StatusKind.Poison, 0f));
        Assert.True(StatusRules.CancelsPendingStab(StatusKind.Freeze, 0f));
        Assert.True(StatusRules.CancelsPendingStab(StatusKind.Stun, 0f));
        Assert.True(StatusRules.CancelsPendingStab(StatusKind.None, 1f)); // shoved
    }

    [Fact]
    public void PushedWindupRecoversBriefly()
    {
        Assert.Equal(300f, StatusRules.KnockInterruptRecoverMs);
    }
}
