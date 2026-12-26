using Xunit;
using ZenoniaProto.Rpg;

/// <summary>No save migration (nobody plays yet, 22/12/2026): only a save of the current SaveVersion loads.</summary>
public class SaveResetTests
{
    static string OldSave(int version)
    {
        PlayerState p = PlayerState.NewGame("wizard");
        p.Level = 30; p.Gold = 5000; p.UpgradeStone = 9;
        SaveData d = SaveSerializer.Capture(p, true, 123f, 456f, true, 77, "frostHollow", new System.Collections.Generic.List<string> { "frostHollow" });
        d.version = version; d.name = "Aria";
        return SaveSerializer.ToJson(d);
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(3)] [InlineData(6)]
    public void AnOlderSaveIsRejected(int version)
    {
        Assert.Null(SaveSerializer.Parse(OldSave(version)));
    }

    [Fact]
    public void ACurrentSaveIsLeftAlone()
    {
        SaveData d = SaveSerializer.Parse(OldSave(SaveSerializer.SaveVersion));
        Assert.Equal(30, d.level); Assert.Equal(5000, d.gold); Assert.True(d.hasPosition); Assert.Equal("frostHollow", d.mapId);
    }

    [Fact]
    public void ANewerOrBrokenSaveIsStillRejected()
    {
        Assert.Null(SaveSerializer.Parse(OldSave(SaveSerializer.SaveVersion + 1)));
        Assert.Null(SaveSerializer.Parse("not json"));
    }

    [Fact]
    public void TheStartMapIsTheTaurusVillage_AndWantedBossIsOffWithoutTheLegacyFlag()
    {
        Assert.Equal("tauWillowbrookVillage", WorldFlags.StartMapId);
        Assert.Equal(WorldFlags.LegacyEnabled, WantedBoss.Enabled);
        Assert.Equal(4 + 7 + 3, QuestCatalog.Live.Length); // Taurus: Rowan trial, Bram first upgrade, Orin first deck, Orin first duel + the 7-step meadow chain (phase 05) + the 3-step shrine chain (phase 06)
        Assert.NotEmpty(QuestCatalog.Legacy);
    }
}
