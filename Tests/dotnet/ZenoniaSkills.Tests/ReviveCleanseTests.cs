using System.Linq;
using Xunit;
using ZenoniaProto.Rpg;

/// <summary>Cleric Divine Ascension (Revive + Heal, no strike) and Purification (Cleanse, no strike), 19/12/2026, and the engine-free rules behind them.</summary>
public class ReviveCleanseTests
{
    [Fact]
    public void EffectKindsWereAppendedNotRenumbered()
    {
        Assert.Equal(8, (int)EffectKind.Turret); // existing numbers stay put
        Assert.Equal(9, (int)EffectKind.Revive);
        Assert.Equal(10, (int)EffectKind.Cleanse);
    }

    [Fact]
    public void DivineAscensionIsHealPlusReviveAndNoStrike()
    {
        SkillDef d = SkillTable.Get("cleric", 7);
        Assert.Equal("Divine Ascension", d.Name);
        Assert.Equal(SkillTargeting.AroundSelf, d.Targeting);
        Assert.Equal(900, d.BaseCastLockMs); // lockMs unchanged
        Assert.DoesNotContain(d.Effects, e => e.Kind == EffectKind.Strike);
        Assert.False(SkillHitSplit.Damages(d));
        Assert.Equal(2, d.Effects.Length);
        SkillEffect heal = d.Effects.Single(e => e.Kind == EffectKind.Heal), revive = d.Effects.Single(e => e.Kind == EffectKind.Revive);
        Assert.Equal(450f, heal.Pct); Assert.Equal(5f, heal.Radius); Assert.True(heal.Ally);
        Assert.Equal(5f, revive.Radius); Assert.True(revive.Ally); Assert.Equal(AreaShape.Circle, revive.Shape);
        // Heal first: it skips the dead, so a hero revived in the same step stays at its 50 %
        SkillStep[] steps = SkillSchedule.Build(d.Effects);
        Assert.Equal(EffectKind.Heal, d.Effects[steps[0].EffectIndex].Kind);
        Assert.Equal(EffectKind.Revive, d.Effects[steps[1].EffectIndex].Kind);
        Assert.All(steps, s => Assert.Equal(0, s.AtMs));
    }

    [Fact]
    public void PurificationIsCleanseAndNoStrike()
    {
        SkillDef d = SkillTable.Get("cleric", 6);
        Assert.Equal("Purification", d.Name);
        Assert.Equal(SkillTargeting.AroundSelf, d.Targeting);
        SkillEffect e = Assert.Single(d.Effects);
        Assert.Equal(EffectKind.Cleanse, e.Kind);
        Assert.Equal(3f, e.Radius); Assert.True(e.Ally); Assert.Equal(AreaShape.Circle, e.Shape);
        Assert.Equal(0f, e.Pct);
        Assert.False(SkillHitSplit.Damages(d));
        Assert.False(SkillHitSplit.Has(d.Id)); // no damage numbers to split
    }

    [Fact]
    public void TheTooltipsTellWhatTheSkillsDoAndNoDamage()
    {
        string asc = SkillDescribe.Description(SkillTable.Get("cleric", 7), 3), pur = SkillDescribe.Description(SkillTable.Get("cleric", 6), 3);
        Assert.Contains("Revive", asc); Assert.Contains("50%", asc); Assert.Contains("Heal", asc);
        Assert.DoesNotContain("550%", asc); Assert.DoesNotContain("hit enemies", asc);
        Assert.Contains("debuff", pur); Assert.Contains("3s", pur);
        Assert.DoesNotContain("350%", pur); Assert.DoesNotContain("hit enemies", pur);
        Assert.DoesNotContain(SkillText.RankLines(SkillTable.Get("cleric", 6), 3), l => l.StartsWith("Damage"));
    }

    [Fact]
    public void AllyReviveGivesHalfHpAndMpAndKeepsTheExp()
    {
        PlayerState p = PlayerState.NewGame("cleric");
        p.Exp = 500; p.Hp = 0f; p.Mp = 0f;
        int exp = p.Exp;
        ReviveCleanseRules.ApplyAllyRevive(p);
        Assert.Equal(System.Math.Round(p.MaxHp * 0.5), p.Hp, 0);
        Assert.Equal(System.Math.Round(p.MaxMp * 0.5), p.Mp, 0);
        Assert.Equal(exp, p.Exp); // unlike the return to town (PlayerState.Revive: -10 % EXP, full HP / MP)
        PlayerState q = PlayerState.NewGame("cleric");
        q.Exp = 500; q.Hp = 0f;
        int lost = q.Revive();
        Assert.True(lost > 0); Assert.Equal(q.MaxHp, q.Hp); Assert.Equal(500 - lost, q.Exp);
    }

    [Fact]
    public void ReviveReachesOnlyDeadAlliesInsideTheCircle()
    {
        Assert.True(ReviveCleanseRules.InReviveRange(true, true, 25f, 5f));
        Assert.True(ReviveCleanseRules.InReviveRange(true, true, 25f, 5f)); // exactly on the edge counts
        Assert.False(ReviveCleanseRules.InReviveRange(true, true, 26f, 5f));
        Assert.False(ReviveCleanseRules.InReviveRange(false, true, 1f, 5f)); // alive: Heal's job
        Assert.False(ReviveCleanseRules.InReviveRange(true, false, 1f, 5f)); // not a party ally
    }

    [Fact]
    public void ReviveUsesOneAndAHalfSecondsOfInvulnerabilityAndCleanseThreeSecondsOfImmunity()
    {
        Assert.Equal(1500f, ReviveCleanseRules.ReviveInvulnMs);
        Assert.Equal(3000f, ReviveCleanseRules.CleanseImmunityMs);
        Assert.True(ReviveCleanseRules.ReturnMinDeadMs < ReviveCleanseRules.ReturnPromptMs); // the server accepts the request before the client button shows
    }

    [Fact]
    public void ImmunityBlocksNewDebuffsForItsWholeTimeThenEnds()
    {
        var im = new DebuffImmunity();
        Assert.False(im.Blocks);
        im.Grant(ReviveCleanseRules.CleanseImmunityMs);
        Assert.True(im.Blocks);
        im.Tick(2900f); Assert.True(im.Blocks);
        im.Tick(100f); Assert.False(im.Blocks);
        im.Tick(500f); Assert.Equal(0f, im.LeftMs); // never negative
    }

    [Fact]
    public void ANewGrantNeverShortensARunningImmunity()
    {
        var im = new DebuffImmunity();
        im.Grant(3000f); im.Tick(1000f);
        im.Grant(500f);
        Assert.Equal(2000f, im.LeftMs);
        im.Grant(3000f);
        Assert.Equal(3000f, im.LeftMs); // a fresh Purification restarts the full 3 s
        im.Clear();
        Assert.False(im.Blocks);
    }

    [Fact]
    public void CleansingTheStatusCarrierRemovesEverySlowPoisonFreezeAndMark()
    {
        var s = new MonsterStatus();
        s.Apply(new StatusSpec(StatusKind.Slow, 40f, 5000), null, false, 1f);
        s.Apply(new StatusSpec(StatusKind.Poison, 0.2f, 5000), null, false, 100f);
        s.Apply(new StatusSpec(StatusKind.Freeze, 0f, 2000), null, false, 1f);
        Assert.True(s.Has(StatusKind.Slow) && s.Has(StatusKind.Poison) && s.Has(StatusKind.Freeze));
        s.Clear(); // what HeroController.Cleanse does to the hero's wantedStatus
        Assert.Equal(StatusKind.None, s.Dominant);
        Assert.Equal(0, s.Mask);
        Assert.Equal(1f, s.SpeedFactor);
        Assert.Equal(0f, s.DotMsLeft(StatusKind.Poison));
    }
}
