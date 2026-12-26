using System;
using System.IO;
using System.Linq;
using Xunit;
using ZenoniaProto.Rpg;

// Offline saves per character slot (SaveStore, zenonia-save-slot<N>.json): several heroes of one class live side by side, and a new hero's name follows the online rules and must be free on the device.
// Every test runs on its own temp folder through SaveStore.RootOverride (never the player's saves). One class = run one after another (static store).
public class OfflineSaveSlotsTests : IDisposable
{
    readonly string root = Path.Combine(Path.GetTempPath(), "zenonia-slots-" + Guid.NewGuid().ToString("N"));

    public OfflineSaveSlotsTests()
    {
        Directory.CreateDirectory(root);
        SaveStore.RootOverride = root;
        SaveStore.Enabled = true;
    }

    public void Dispose()
    {
        SaveStore.RootOverride = null;
        try { Directory.Delete(root, true); } catch (IOException) { }
    }

    static SaveData Hero(string classId, int level, string name = null)
    {
        PlayerState p = PlayerState.NewGame(classId);
        p.Level = level;
        p.Gold = level * 100;
        SaveData d = SaveSerializer.Capture(p, true, 120f, 64f, false, 1, "oakhavenVillage");
        d.name = name;
        return d;
    }

    [Fact]
    public void TwoHeroesOfTheSameClassKeepTheirOwnSaves()
    {
        Assert.True(SaveStore.Write(Hero("warrior", 10, "Aldo"), 0));
        Assert.True(SaveStore.Write(Hero("warrior", 25, "Brann"), 4));

        var all = SaveStore.LoadAll();
        Assert.Equal(2, all.Count);
        Assert.All(all, e => Assert.Equal("warrior", e.Value.classId));
        Assert.Equal("Aldo", SaveStore.Load(0).name);
        Assert.Equal(10, SaveStore.Load(0).level);
        Assert.Equal("Brann", SaveStore.Load(4).name);
        Assert.Equal(25, SaveStore.Load(4).level);
        Assert.Equal(0, SaveStore.SlotOfClass("warrior"));
        Assert.Equal(1, SaveStore.FirstFreeSlot());

        SaveData brann = SaveStore.Load(4);
        brann.level = 26;
        SaveStore.Write(brann, 4);
        Assert.Equal(10, SaveStore.Load(0).level); // writing one never touches the other

        SaveStore.Delete(0);
        Assert.Null(SaveStore.Load(0));
        Assert.Equal(26, SaveStore.Load(4).level);
    }

    [Fact]
    public void NewNamesFollowTheOnlineRulesAndMustBeFreeOnTheDevice()
    {
        SaveStore.Write(Hero("wizard", 3, "Merlin"), 1);
        SaveStore.Write(Hero("cleric", 8), 2); // unnamed: holds "Cleric"

        Assert.Null(SaveStore.NameProblem("Rowan"));
        Assert.Null(SaveStore.NameProblem("  Rowan_2  "));
        Assert.Equal(HeroNameRules.TakenText, SaveStore.NameProblem("merlin"));
        Assert.Equal(HeroNameRules.TakenText, SaveStore.NameProblem("CLERIC"));
        Assert.Equal(HeroNameRules.RuleText, SaveStore.NameProblem("Ro"));
        Assert.Equal(HeroNameRules.RuleText, SaveStore.NameProblem("Seventeen_letters"));
        Assert.Equal(HeroNameRules.RuleText, SaveStore.NameProblem("Bad name"));
        Assert.Equal(HeroNameRules.RuleText, SaveStore.NameProblem("Tên"));
        Assert.Equal(HeroNameRules.RuleText, SaveStore.NameProblem(""));
    }

    [Fact]
    public void TheNameSurvivesASaveRoundTripAndABrokenOneFallsBack()
    {
        SaveData d = SaveSerializer.Parse(SaveSerializer.ToJson(Hero("archer", 4, "Kalen")));
        Assert.Equal("Kalen", d.name);
        SaveData bad = SaveSerializer.Parse(SaveSerializer.ToJson(Hero("archer", 4, "<b>x</b>")));
        Assert.Equal("", bad.name);
        Assert.Equal("Archer", SaveStore.DisplayName(bad));
    }

    [Fact]
    public void SavesOffTouchNothing()
    {
        SaveStore.Enabled = false;
        try
        {
            Assert.False(SaveStore.Write(Hero("warrior", 5, "Aldo"), 0));
            Assert.Empty(SaveStore.LoadAll());
            Assert.False(File.Exists(SaveStore.PathForSlot(0)));
        }
        finally { SaveStore.Enabled = true; }
    }
}
