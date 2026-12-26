using System.Linq;
using Xunit;
using ZenoniaProto.Rpg;

public class SkillDescribeTests
{
    [Fact]
    public void EverySkillHasADescriptionAndARankBlockAtEveryRank()
    {
        foreach (SkillDef d in SkillTable.All)
            for (int r = 0; r <= SkillDef.MaxRank; r++)
            {
                string text = SkillDescribe.Description(d, r);
                Assert.True(text.Length > 10 && text.EndsWith("."), d.Id + " rank " + r + ": " + text);
                Assert.True(text.Length <= 140, d.Id + " does not fit the pane: " + text);
                Assert.NotNull(SkillDescribe.RankHeader(r));
                if (r < SkillDef.MaxRank) Assert.NotEmpty(SkillDescribe.RankLines(d, r));
            }
    }

    [Fact]
    public void DescriptionFollowsTheRankAndUnlearnedShowsRankOne()
    {
        SkillDef nova = SkillTable.ById("wizard.frost-nova"); // Astral Kin BM03 (22/12/2026): one ring round the hero, 150%, freeze 1.5 s
        Assert.StartsWith("Hit enemies within 2.8 tiles for 150% ATK", SkillDescribe.Description(nova, 0));
        Assert.Equal(SkillDescribe.Description(nova, 1), SkillDescribe.Description(nova, 0));
        Assert.Contains((int)System.Math.Round(nova.PctAt(nova.Effects[0], 5)) + "% ATK", SkillDescribe.Description(nova, 5));
    }

    [Fact]
    public void StatusLinesComeFromTheDataWithBossExceptions()
    {
        string nova = SkillDescribe.StatusLines(SkillTable.ById("wizard.frost-nova"));
        Assert.Contains("FREEZE", nova);
        Assert.Contains("Boss: 50% slow instead", nova);
        Assert.DoesNotContain("Boss", SkillDescribe.StatusLines(SkillTable.ById("wizard.astral-lance")));
        Assert.Contains("Boss: immune", SkillDescribe.StatusLines(SkillTable.ById("mechanic.magnet-vortex")));
        Assert.Contains("BACKSTAB", SkillDescribe.StatusLines(SkillTable.ById("assassin.shadow-step")));
    }

    [Fact]
    public void RepeatedEffectsCountOnceInTextAndRankLines()
    {
        SkillDef rush = SkillTable.ById("assassin.phantom-rush");
        Assert.Contains("Repeats 3 times.", SkillDescribe.Description(rush, 1));
        Assert.Single(SkillDescribe.RankLines(rush, 1).Where(l => l.StartsWith("Damage")));
    }

    [Fact]
    public void RankLinesShowTheGainOrSayThereIsNone()
    {
        Assert.Contains("Damage 220% -> 246%", SkillDescribe.RankLines(SkillTable.ById("wizard.astral-lance"), 1));
        Assert.Contains("Ranks only raise the MP cost", SkillDescribe.RankLines(SkillTable.ById("warrior.berserker-awakening"), 1));
        Assert.Equal("MAX RANK", SkillDescribe.RankHeader(SkillDef.MaxRank));
        Assert.DoesNotContain(SkillDescribe.RankLines(SkillTable.ById("wizard.astral-lance"), SkillDef.MaxRank), l => l.Contains("->"));
    }

    [Fact]
    public void LegacySkillsDescribeTheirSharedNumbers()
    {
        Assert.Contains("10 hits, 880% ATK in total", SkillDescribe.Description(SkillTable.ById("warrior.earth-break"), 1));
        Assert.Contains("Boss: immune", SkillDescribe.StatusLines(SkillTable.ById("warrior.earth-break")));
        Assert.Contains("90% ATK", SkillDescribe.Description(SkillTable.ById("wizard.celestial-barrage"), 1)); // Astral Kin BM07: 5 stars of 90%
        Assert.Contains("3 targets", SkillDescribe.Description(SkillTable.ById("mechanic.arc-coil"), 1));
        Assert.Contains("150% ATK each", SkillDescribe.Description(SkillTable.ById("mechanic.arc-coil"), 1));
    }
}
