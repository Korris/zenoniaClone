using System.Collections.Generic;
using Xunit;
using ZenoniaProto;

/// <summary>Sunshore Beach (12/12/2026): registered as a live test map, 72x48 with 2x2 ground chunks, every painted way (bridge, ruins stairs, pier) reachable
/// from the start, palms block only their trunk, no monster camps until the beach monsters have sprites.</summary>
public class SunshoreBeachMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(SunshoreBeachMap.MapId); } }

    [Fact]
    public void IsALiveUnlinkedTestMapOf72x48WithFourGroundChunks()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == SunshoreBeachMap.MapId);
        Assert.Contains(SunshoreBeachMap.MapId, MapRegistry.UnlinkedTestMaps);
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
        Assert.Equal(2, Map.GroundChunkCols); Assert.Equal(2, Map.GroundChunkRows);
        Assert.True(Map.Hostile);
    }

    [Fact]
    public void BridgeRuinsStairsAndPierAreReachableFromTheStart()
    {
        IGameMap map = Map;
        Assert.False(map.IsSolidTile(SunshoreBeachMap.StartTx, SunshoreBeachMap.StartTy));
        HashSet<int> seen = NamelessSanctuaryMapTests.Reach(map, SunshoreBeachMap.StartTx, SunshoreBeachMap.StartTy);
        // Vivid repaint (12/12 night): bridge deck (west / middle / east), west mesa stairs + top, ruins stairs, temple plateau, under the arch,
        // behind pillar A, pier deck, behind the pier stall, east beach
        foreach (var t in new[] { (28, 24), (32, 25), (36, 23), (9, 19), (9, 16), (51, 12), (52, 7), (40, 5), (49, 4), (44, 3), (58, 37), (64, 38), (59, 30), (45, 30) })
            Assert.Contains(t.Item2 * map.Width + t.Item1, seen);
    }

    [Fact]
    public void BottomHudRowsAreSolid()
    {
        for (int ty = 45; ty < 48; ty++)
            for (int tx = 0; tx < 72; tx++) Assert.True(Map.IsSolidTile(tx, ty), tx + "," + ty);
    }

    [Fact]
    public void HasNoMonsterCampsYet()
    {
        // MapSpawnTable is not compiled into this project: read its source (like GildedDunesMapTests)
        string src = System.IO.File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("public static readonly FrostHollowMap.Zone[] SunshoreBeach = NoZones;", src);
        Assert.Contains("case SunshoreBeachId: return SunshoreBeach;", src);
        Assert.Contains("SunshoreBeachId = \"" + SunshoreBeachMap.MapId + "\"", src);
    }
}
