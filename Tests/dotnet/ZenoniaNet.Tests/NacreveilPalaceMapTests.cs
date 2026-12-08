using System.Collections.Generic;
using System.IO;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Nacreveil Palace (05/12/2026, the Cancer mermaid palace village on the sea floor): a safe live TEST map (Pearlharbor, whose harbour leads down to it, is not built:
/// MapRegistry.UnlinkedTestMaps, the south tidal gate painted but blocked), no monsters / boss, every walkable tile connected to the arrival, the east shell gate leading to
/// Lunar Reef Temple's arrival, and every reserved NPC spot on open ground with room around it.
/// </summary>
[Collection("MapRegistry")]
public class NacreveilPalaceMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(NacreveilPalaceMap.MapId); } }

    static HashSet<int> Reach(IGameMap map, int sx, int sy)
    {
        var seen = new HashSet<int>(); var open = new Stack<int>();
        open.Push(sy * map.Width + sx);
        while (open.Count > 0)
        {
            int i = open.Pop(); int x = i % map.Width, y = i / map.Width;
            if (x < 0 || y < 0 || x >= map.Width || y >= map.Height || map.IsSolidTile(x, y) || !seen.Add(i)) continue;
            open.Push(i + 1); open.Push(i - 1); open.Push(i + map.Width); open.Push(i - map.Width);
        }
        return seen;
    }

    [Fact]
    public void IsASafeLiveTestVillage()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == NacreveilPalaceMap.MapId);
        Assert.Contains(NacreveilPalaceMap.MapId, MapRegistry.UnlinkedTestMaps);
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
        Assert.False(Map.Hostile);
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("public const string NacreveilPalaceId = \"nacreveilPalace\";", spawn);
        Assert.Contains("case NacreveilPalaceId: return NoZones;", spawn);   // no monsters (MapSpawnTable needs Unity: read as text)
        Assert.Contains("case NacreveilPalaceId: return null;", spawn);      // no boss
    }

    [Fact]
    public void EveryWalkableTileReachesTheArrival()
    {
        IGameMap map = Map;
        HashSet<int> seen = Reach(map, NacreveilPalaceMap.GateArrivalTx, NacreveilPalaceMap.GateArrivalTy);
        Assert.Contains(NacreveilPalaceMap.ReefArrivalTy * map.Width + NacreveilPalaceMap.ReefArrivalTx, seen);
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (!map.IsSolidTile(x, y)) Assert.True(seen.Contains(y * map.Width + x), "walkable tile " + x + "," + y + " cannot be reached");
        for (int y = map.Height - 3; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++) Assert.True(map.IsSolidTile(x, y), "HUD row tile " + x + "," + y + " must be solid");
    }

    [Fact]
    public void TheEastShellGateLeadsToLunarReefTemple_AndThePearlharborGateIsBlocked()
    {
        Assert.NotEmpty(Map.Portals);
        Assert.All(Map.Portals, p =>
        {
            Assert.Equal(LunarReefTempleMap.MapId, p.TargetMapId);
            Assert.Equal(LunarReefTempleMap.GateArrivalTx, p.TargetTx); Assert.Equal(LunarReefTempleMap.GateArrivalTy, p.TargetTy);
            Assert.InRange(p.Tx, 64, 70); Assert.InRange(p.Ty, 26, 31);   // the east shell gate's doorway
            Assert.True(TaurusMapTests.Dist(p.Tx, p.Ty, NacreveilPalaceMap.ReefArrivalTx, NacreveilPalaceMap.ReefArrivalTy) >= 2, "arrival from Lunar Reef too close to the portal");
        });
        for (int x = 33; x <= 40; x++) Assert.True(Map.IsSolidTile(x, 36), "the south tidal gate must stay blocked until Pearlharbor exists (" + x + ",36)");
        Assert.True(TaurusMapTests.Dist(36, 36, NacreveilPalaceMap.GateArrivalTx, NacreveilPalaceMap.GateArrivalTy) <= 6);   // arrival stands just north of that gate
    }

    [Fact]
    public void EveryNpcSpotStandsOnOpenGroundWithRoomAround()
    {
        IGameMap map = Map;
        HashSet<int> seen = Reach(map, NacreveilPalaceMap.GateArrivalTx, NacreveilPalaceMap.GateArrivalTy);
        Assert.True(NacreveilPalaceMap.NpcSpots.Length >= 9);   // shop, smith, storage, quest board, waystone + Cancer NPCs
        foreach (var s in NacreveilPalaceMap.NpcSpots)
        {
            Assert.True(seen.Contains(s.y * map.Width + s.x), "NPC spot " + s + " is not reachable open ground");
            int open = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if ((dx != 0 || dy != 0) && !map.IsSolidTile(s.x + dx, s.y + dy)) open++;
            Assert.True(open >= 3, "NPC spot " + s + " has only " + open + " open neighbours");
            Assert.False(s.x == NacreveilPalaceMap.GateArrivalTx && s.y == NacreveilPalaceMap.GateArrivalTy);
        }
    }
}
