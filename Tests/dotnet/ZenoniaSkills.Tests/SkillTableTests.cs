using System.Linq;
using Xunit;
using ZenoniaProto.Rpg;

public class SkillTableTests
{
    [Fact]
    public void EightSkillsPerClassWithUniqueIndicesAndIds()
    {
        int expected = RpgClasses.Ids.Length * SkillDef.PerClass; // 6 classes x 8 since the Archer (2026-11-26)
        Assert.Equal(48, expected);
        Assert.Equal(expected, SkillTable.All.Count);
        Assert.Equal(expected, SkillTable.All.Select(s => s.Id).Distinct().Count());
        foreach (string c in RpgClasses.Ids)
        {
            SkillDef[] l = SkillTable.ForClass(c);
            Assert.Equal(8, l.Length);
            for (int i = 0; i < 8; i++) { Assert.Equal(i, l[i].Index); Assert.Equal(c, l[i].Class); Assert.Same(l[i], SkillTable.ById(l[i].Id)); }
        }
        Assert.Empty(SkillTable.ForClass("nobody"));
        Assert.Null(SkillTable.Get("wizard", 8));
    }

    [Fact]
    public void PrereqsPointToEarlierSkillsOfTheSameClassWithLegalRanks()
    {
        foreach (SkillDef s in SkillTable.All)
        {
            Assert.InRange(s.UnlockLevel, 1, 60);
            Assert.True(s.Mp > 0 && s.BaseCooldownMs > 0 && s.CooldownMs >= 0 && s.CastLockMs > 0, s.Id);
            foreach (SkillReq r in s.Prereqs)
            {
                Assert.InRange(r.Index, 0, 7);
                Assert.InRange(r.Rank, 1, SkillDef.MaxRank);
                Assert.True(SkillTable.Get(s.Class, r.Index).UnlockLevel < s.UnlockLevel, s.Id + " prereq must unlock earlier"); // also rules out cycles
            }
        }
    }

    [Fact]
    public void EveryClassHasAFreeFirstSkillAndAnUltimateAtLevel50()
    {
        foreach (string c in RpgClasses.Ids)
        {
            SkillDef[] l = SkillTable.ForClass(c);
            Assert.Equal(1, l[0].UnlockLevel); Assert.Empty(l[0].Prereqs);
            Assert.Equal(50, l[7].UnlockLevel); Assert.Equal(SkillTier.Ultimate, l[7].Tier);
            Assert.Equal(2, l[7].Prereqs.Length);
        }
    }

    [Fact]
    public void KnownRowsMatchTheDesign()
    {
        SkillDef ice = SkillTable.Get("wizard", 2); // Astral Kin BM03 Frost Nova (22/12/2026 board: MP 24, CD 10 s, 150 %, 2.8 m, freeze 1.5 s)
        Assert.Equal("Frost Nova", ice.Name); Assert.Equal(24, ice.Mp); Assert.Equal(10000, ice.BaseCooldownMs); Assert.Equal(150f, ice.Effects[0].Pct);
        Assert.Equal(StatusKind.Freeze, ice.Effects[0].Status.Kind); Assert.Equal(1500, ice.Effects[0].Status.Ms);
        SkillDef barrage = SkillTable.Get("wizard", 6); // BM07: magic circle, 6 ticks x 90 %, radius 3.5, from 1000 ms every 180 ms
        Assert.Equal(EffectKind.Strike, barrage.Effects[0].Kind); Assert.Equal(6, barrage.Effects[0].Hits); Assert.Equal(90f, barrage.Effects[0].Pct);
        Assert.Equal(3.5f, barrage.Effects[0].Radius); Assert.Equal(1000, barrage.Effects[0].AtMs); Assert.Equal(180, barrage.Effects[0].IntervalMs);
        SkillDef eclipse = SkillTable.Get("wizard", 7); // BM08: 100 % launching tick + 4 plain ticks 120 ms apart = 500 %
        Assert.Equal(StatusKind.Launch, eclipse.Effects[0].Status.Kind); Assert.Equal(4, eclipse.Effects[1].Hits); Assert.Equal(120, eclipse.Effects[1].IntervalMs);
        Assert.Equal(500f, eclipse.StrikeTotalPct);
        SkillDef ward = SkillTable.Get("wizard", 5); // BM06: 20 % max HP shield for 4 s, then the 80 % pulse
        Assert.True(ward.Effects[0].OfMaxHp); Assert.Equal(20f, ward.Effects[0].Buff.Value); Assert.Equal(4000, ward.Effects[0].Buff.Ms); Assert.Equal(80f, ward.Effects[1].Pct);
        Assert.Equal(LegacySkill.EarthBreak, SkillTable.Get("warrior", 2).Legacy);
        SkillDef cyclone = SkillTable.Get("warrior", 5);
        Assert.Equal("warrior.blade-cyclone", cyclone.Id); Assert.Equal(40, cyclone.Mp); Assert.Equal(12000, cyclone.BaseCooldownMs); Assert.Equal(LegacySkill.BladeCyclone, cyclone.Legacy);
        Assert.Contains("18 hits, 1080% ATK in total, within 3.5 tiles", SkillDescribe.Description(cyclone, 1));
        Assert.Contains("KNOCKBACK", SkillDescribe.StatusLines(cyclone));
        SkillDef coil = SkillTable.Get("mechanic", 1);
        Assert.Equal("mechanic.arc-coil", coil.Id); Assert.Equal(8, coil.UnlockLevel); Assert.Equal(18, coil.Mp); Assert.Equal(5000, coil.CooldownMs);
        Assert.Equal(5f, coil.TargetRange); Assert.Equal(StatusKind.Stun, coil.Effects[0].Status.Kind);
        SkillDef repair = SkillTable.Get("mechanic", 2);
        Assert.Equal("mechanic.repair-field", repair.Id); Assert.Equal(15, repair.UnlockLevel); Assert.Equal(30, repair.Mp); Assert.Equal(18000, repair.CooldownMs);
        Assert.Equal(EffectKind.Heal, repair.Effects[0].Kind); Assert.True(repair.Effects[0].Ally);
        SkillDef press = SkillTable.Get("mechanic", 7);
        Assert.Equal(50, press.UnlockLevel); Assert.Equal(60, press.Mp); Assert.Equal(40000, press.CooldownMs);
        Assert.Equal(4f, press.Effects[0].Radius); Assert.Equal(480f, press.Effects[0].Pct); Assert.Equal(StatusKind.Launch, press.Effects[0].Status.Kind);
        Assert.Equal("wizard.astral-lance", SkillTable.Get("wizard", 1).Id);
        SkillDef step = SkillTable.Get("assassin", 1);
        Assert.Equal(SkillTargeting.NearestEnemy, step.Targeting); Assert.Equal(30f, step.Effects[1].BehindBonusPct);
        Assert.Equal(220f, SkillTable.Get("cleric", 0).Effects[0].Pct);
        Assert.Equal(6, RpgClasses.WireId("archer"));
        Assert.Equal("archer", RpgClasses.FromWire(6));
        Assert.Null(RpgClasses.FromWire(5));
    }

    [Fact]
    public void LegacySkillsHaveNoEffectsAndEveryOtherSkillHasAtLeastOne()
    {
        foreach (SkillDef s in SkillTable.All)
            if (s.Legacy != LegacySkill.None) Assert.Empty(s.Effects); else Assert.NotEmpty(s.Effects);
    }

    [Fact]
    public void ScalingIsLinearInRankAndMpIsMonotonic()
    {
        SkillDef s = SkillTable.Get("warrior", 0);
        Assert.Equal(1f, s.DamageMul(1));
        Assert.Equal(1f + 9 * s.DamageGrowth, s.DamageMul(10), 4);
        Assert.Equal(55f, s.PctAt(s.Effects[0], 1));
        foreach (SkillDef d in SkillTable.All)
            for (int r = 1; r < SkillDef.MaxRank; r++) Assert.True(d.MpAt(r + 1) > d.MpAt(r), d.Id);
        Assert.Equal(27, SkillTable.Get("warrior", 1).MpAt(10)); // Whirlwind: basic tier, +1 MP per rank
        Assert.Equal(60 + 45, SkillTable.Get("mechanic", 7).MpAt(10)); // ultimate: +5 MP per rank
    }

    [Fact]
    public void TextShowsCurrentAndNextRank()
    {
        SkillDef fireball = SkillTable.Get("wizard", 1); // Astral Kin BM02 Astral Lance
        Assert.Equal("MP 20 -> 21", SkillText.Mp(fireball, 1));
        Assert.Contains("Damage 220% -> 246%", SkillText.RankLines(fireball, 1));
        Assert.Equal("MP 20", SkillText.Mp(fireball, 0));
        Assert.Equal("MP " + fireball.MpAt(10), SkillText.Mp(fireball, 10));
        Assert.Equal(6000, fireball.BaseCooldownMs);
        Assert.Equal("Cooldown 6s", SkillText.Cooldown(fireball)); // Astral Kin sets keep the boards' cooldowns (FarmSkillRules)
        Assert.Equal("No cooldown", SkillText.Cooldown(SkillTable.Get("assassin", 1)));
    }

    [Fact]
    public void AfterCastDelayRunsUntilTheBuffFxEnds()
    {
        Assert.Equal(2850, SkillTable.Get("cleric", 1).AfterCastMs);  // Spirit Blessing: cast FX length
        Assert.Equal(2850, SkillTable.Get("cleric", 2).AfterCastMs);  // Divine Aegis
        Assert.Equal(SkillTable.Get("warrior", 2).BaseCastLockMs, SkillTable.Get("warrior", 2).AfterCastMs); // default: the designed lock
    }

    [Fact]
    public void CastLockIsCappedButMovesFinish()
    {
        foreach (string cls in new[] { "warrior", "wizard", "mechanic", "assassin", "cleric", "archer" })
            for (int i = 0; i < SkillDef.PerClass; i++)
            {
                SkillDef s = SkillTable.Get(cls, i);
                int moveEnd = 0;
                foreach (SkillEffect e in s.Effects) if (e.Kind == EffectKind.Motion) moveEnd = System.Math.Max(moveEnd, e.AtMs + e.DurationMs);
                Assert.True(s.CastLockMs <= System.Math.Max(SkillTable.MaxCastLockMs, moveEnd), s.Id);
                Assert.True(s.CastLockMs >= System.Math.Min(s.BaseCastLockMs, moveEnd), s.Id);
            }
        Assert.Equal(650, SkillTable.Get("warrior", 2).BaseCastLockMs);
        Assert.Equal(SkillTable.MaxCastLockMs, SkillTable.Get("warrior", 2).CastLockMs);
    }
}
