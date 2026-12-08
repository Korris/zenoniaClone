using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Nameless Sanctuary (06/12/2026, the XIII Ophiuchus endgame town): a safe live TEST map (Reverie Shoals in Pisces, whose Memory gate leads up to it, is not built:
/// MapRegistry.UnlinkedTestMaps, the south Memory Gate painted but blocked), no monsters / boss, every walkable tile connected to the arrival, the East Passage
/// leading to Ruins of the First World's west entrance and back, and every reserved NPC spot on open ground with room around it.
/// </summary>
[Collection("MapRegistry")]
public class NamelessSanctuaryMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(NamelessSanctuaryMap.MapId); } }

    internal static HashSet<int> Reach(IGameMap map, int sx, int sy)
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
    public void IsASafeLiveTestTown()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == NamelessSanctuaryMap.MapId);
        Assert.Contains(NamelessSanctuaryMap.MapId, MapRegistry.UnlinkedTestMaps);
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
        Assert.False(Map.Hostile);
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("public const string NamelessSanctuaryId = \"namelessSanctuary\";", spawn);
        Assert.Contains("case NamelessSanctuaryId: return NoZones;", spawn);
        Assert.Contains("case NamelessSanctuaryId: return null;", spawn);
    }

    [Fact]
    public void EveryWalkableTileReachesTheArrival()
    {
        IGameMap map = Map;
        HashSet<int> seen = Reach(map, NamelessSanctuaryMap.GateArrivalTx, NamelessSanctuaryMap.GateArrivalTy);
        Assert.Contains(NamelessSanctuaryMap.PlazaTy * map.Width + NamelessSanctuaryMap.PlazaTx, seen);
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (!map.IsSolidTile(x, y)) Assert.True(seen.Contains(y * map.Width + x), "walkable tile " + x + "," + y + " cannot be reached");
        for (int y = map.Height - 3; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++) Assert.True(map.IsSolidTile(x, y), "HUD row tile " + x + "," + y + " must be solid");
    }

    [Fact]
    public void TheEastPassageLinksBothWaysWithTheRuins_AndTheMemoryGateIsBlocked()
    {
        Assert.NotEmpty(Map.Portals);
        Assert.All(Map.Portals, p =>
        {
            Assert.Equal(RuinsOfTheFirstWorldMap.MapId, p.TargetMapId);
            Assert.Equal(RuinsOfTheFirstWorldMap.GateArrivalTx, p.TargetTx); Assert.Equal(RuinsOfTheFirstWorldMap.GateArrivalTy, p.TargetTy);
            Assert.InRange(p.Tx, 66, 71); Assert.InRange(p.Ty, 20, 26);
            Assert.False(Map.IsSolidTile(p.Tx, p.Ty));
            Assert.True(TaurusMapTests.Dist(p.Tx, p.Ty, NamelessSanctuaryMap.GateArrivalTx, NamelessSanctuaryMap.GateArrivalTy) >= 2);
        });
        IGameMap ruins = MapRegistry.Get(RuinsOfTheFirstWorldMap.MapId);
        var back = ruins.Portals.Where(p => p.TargetMapId == NamelessSanctuaryMap.MapId).ToArray();
        Assert.NotEmpty(back);
        Assert.All(back, p => { Assert.Equal(NamelessSanctuaryMap.GateArrivalTx, p.TargetTx); Assert.Equal(NamelessSanctuaryMap.GateArrivalTy, p.TargetTy); });
        for (int y = 38; y <= 44; y++) Assert.True(Map.IsSolidTile(36, y), "the Memory Gate must stay blocked until Reverie Shoals exists (36," + y + ")");
    }

    [Fact]
    public void EveryNpcSpotStandsOnOpenGroundWithRoomAround()
    {
        IGameMap map = Map;
        HashSet<int> seen = Reach(map, NamelessSanctuaryMap.GateArrivalTx, NamelessSanctuaryMap.GateArrivalTy);
        Assert.True(NamelessSanctuaryMap.NpcSpots.Length >= 6);   // shop, storage, smith, quest board, story NPC, waystone
        foreach (var s in NamelessSanctuaryMap.NpcSpots)
        {
            Assert.True(seen.Contains(s.y * map.Width + s.x), "NPC spot " + s + " is not reachable open ground");
            int open = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if ((dx != 0 || dy != 0) && !map.IsSolidTile(s.x + dx, s.y + dy)) open++;
            Assert.True(open >= 5, "NPC spot " + s + " is too cramped (" + open + " open neighbours)");
        }
    }
}
