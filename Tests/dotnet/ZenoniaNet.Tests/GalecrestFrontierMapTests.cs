using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Galecrest Frontier (05/12/2026, the first Sagittarius hunting map, east of Clockwork Outskirts, Lv 51-55 + field boss Lv 56): portals both ways with Clockwork's east road,
/// every walkable tile connected to the gate, the camps of MapSpawnTable.GalecrestFrontier on open ground, clear of the gate and the boss post, one species per level climbing
/// with the walk, the boss post open. MapSpawnTable needs Unity: its source is read.
/// </summary>
[Collection("MapRegistry")]
public class GalecrestFrontierMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(GalecrestFrontierMap.MapId); } }
    const int BossX = 59, BossY = 7;

    static List<(string type, int count, int x, int y, int w, int h)> Camps()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        int a = src.IndexOf("GalecrestFrontier =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = src.Substring(a, src.IndexOf("};", a, StringComparison.Ordinal) - a);
        var list = new List<(string, int, int, int, int, int)>();
        foreach (Match m in Regex.Matches(block, "new FrostHollowMap\\.Zone\\(\"(\\w+)\", (\\d+), (\\d+), (\\d+), (\\d+), (\\d+), (\\d+)f"))
            list.Add((m.Groups[1].Value, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value)));
        return list;
    }

    [Fact]
    public void IsLiveAndLinkedBothWaysWithClockworksEastRoad()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == GalecrestFrontierMap.MapId);
        IGameMap clockwork = MapRegistry.Get(ClockworkOutskirtsMap.MapId);
        var toGalecrest = clockwork.Portals.Where(p => p.TargetMapId == GalecrestFrontierMap.MapId).ToArray();
        Assert.Equal(3, toGalecrest.Length);
        Assert.All(toGalecrest, p => { Assert.Equal(70, p.Tx); Assert.Equal(GalecrestFrontierMap.GateArrivalTx, p.TargetTx); Assert.Equal(GalecrestFrontierMap.GateArrivalTy, p.TargetTy); Assert.False(clockwork.IsSolidTile(p.Tx, p.Ty)); });
        var west = Map.Portals.Where(p => p.TargetMapId == ClockworkOutskirtsMap.MapId).ToArray();
        Assert.Equal(3, west.Length);
        Assert.All(west, p => { Assert.Equal(ClockworkOutskirtsMap.GalecrestArrivalTx, p.TargetTx); Assert.Equal(ClockworkOutskirtsMap.GalecrestArrivalTy, p.TargetTy); Assert.False(Map.IsSolidTile(p.Tx, p.Ty)); });
        // the east nomad gate (05/12/2026) leads to Celestial Archery Grounds; every other portal goes back to Clockwork
        Assert.All(Map.Portals, p => Assert.True(p.TargetMapId == ClockworkOutskirtsMap.MapId || p.TargetMapId == CelestialArcheryGroundsMap.MapId));
        Assert.False(clockwork.IsSolidTile(ClockworkOutskirtsMap.GalecrestArrivalTx, ClockworkOutskirtsMap.GalecrestArrivalTy));
        Assert.False(Map.IsSolidTile(GalecrestFrontierMap.GateArrivalTx, GalecrestFrontierMap.GateArrivalTy));
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
    }

    [Fact]
    public void EveryWalkableTileReachesTheGate()
    {
        IGameMap map = Map;
        var seen = new HashSet<int>(); var open = new Stack<int>();
        open.Push(GalecrestFrontierMap.GateArrivalTy * map.Width + GalecrestFrontierMap.GateArrivalTx);
        while (open.Count > 0)
        {
            int i = open.Pop(); int x = i % map.Width, y = i / map.Width;
            if (x < 0 || y < 0 || y >= map.Height || map.IsSolidTile(x, y) || !seen.Add(i)) continue;
            open.Push(i + 1); open.Push(i - 1); open.Push(i + map.Width); open.Push(i - map.Width);
        }
        foreach (MapPortal p in map.Portals) Assert.Contains(p.Ty * map.Width + p.Tx, seen);
        Assert.Contains(BossY * map.Width + BossX, seen);
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (!map.IsSolidTile(x, y))
                {
                    Assert.True(seen.Contains(y * map.Width + x), "walkable tile " + x + "," + y + " is cut off");
                    Assert.True(y < map.Height - 3, "walkable tile " + x + "," + y + " is under the HUD");
                }
    }

    [Fact]
    public void CampsSitOnOpenGroundAwayFromTheGateAndTheBoss()
    {
        var camps = Camps();
        Assert.Equal(9, camps.Count);
        Assert.Equal(40, camps.Sum(c => c.count));
        Assert.Equal(new[] { "sagGalefangRavager", "sagSkyhornColossus", "sagWindveilHuntress" }, camps.Select(c => c.type).Distinct().OrderBy(t => t).ToArray());
        foreach (var c in camps)
        {
            int open = 0;
            for (int y = c.y; y < c.y + c.h; y++)
                for (int x = c.x; x < c.x + c.w; x++) if (!Map.IsSolidTile(x, y)) open++;
            Assert.True(open == c.w * c.h, c.type + " rect " + c.x + "," + c.y + " has solid tiles");
            Assert.True(open >= 2 * c.count, c.type + " rect " + c.x + "," + c.y + " is too small");
            for (int y = c.y; y < c.y + c.h; y++)
                for (int x = c.x; x < c.x + c.w; x++)
                {
                    Assert.True(TaurusMapTests.Dist(x, y, GalecrestFrontierMap.GateArrivalTx, GalecrestFrontierMap.GateArrivalTy) >= 5, "camp tile " + x + "," + y + " next to the arrival");
                    foreach (MapPortal p in Map.Portals) Assert.True(TaurusMapTests.Dist(x, y, p.Tx, p.Ty) >= 5, "camp tile " + x + "," + y + " next to the gate");
                    Assert.True(TaurusMapTests.Dist(x, y, BossX, BossY) >= 7, "camp tile " + x + "," + y + " inside the boss plaza");
                }
        }
        Assert.False(Map.IsSolidTile(BossX, BossY));
        // the level climbs with the distance from the gate: the nearest camp of each species is further away than the nearest of the level below
        double Nearest(string t) => camps.Where(c => c.type == t).Min(c => TaurusMapTests.Dist(c.x + c.w / 2, c.y + c.h / 2, GalecrestFrontierMap.GateArrivalTx, GalecrestFrontierMap.GateArrivalTy));
        Assert.True(Nearest("sagGalefangRavager") < Nearest("sagWindveilHuntress"));
        Assert.True(Nearest("sagWindveilHuntress") < Nearest("sagSkyhornColossus"));
    }

    [Fact]
    public void EachSpeciesHasOneLevelAndTheBossIsTheTopLevel()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MonsterDef.cs"));
        int Level(string id)
        {
            Match m = Regex.Match(src, "new MonsterDef\\(\"[^\"]+\", \"" + id + "\", [\\d.]+f, [\\d.]+f, [\\d.]+f, [\\d.]+f, (\\d+)");
            Assert.True(m.Success, id);
            return int.Parse(m.Groups[1].Value);
        }
        Assert.Equal(51, Level("sagGalefangRavager"));
        Assert.Equal(53, Level("sagWindveilHuntress"));
        Assert.Equal(55, Level("sagSkyhornColossus"));
        Assert.Equal(56, Level("sagTempestChieftain"));
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case GalecrestFrontierId: return MonsterDef.SagTempestChieftain;", spawn);
        Assert.Contains("TempestChieftainTile = new Vector2Int(" + BossX + ", " + BossY + ")", spawn);
    }
}
