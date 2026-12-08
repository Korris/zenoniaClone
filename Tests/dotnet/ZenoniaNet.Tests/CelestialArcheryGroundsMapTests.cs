using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Celestial Archery Grounds (05/12/2026, the Sagittarius dungeon behind Galecrest Frontier's east gate, Lv 54-56 + boss Lv 57): portals both ways with Galecrest's east gate,
/// every walkable tile connected to the gate, the camps of MapSpawnTable.CelestialArcheryGrounds on open ground, clear of the gate and the boss post, one species per level
/// climbing with the walk east, the boss post open, the boss with exactly 2 skills. MapSpawnTable / WantedSkillTable sources are read where Unity is needed.
/// </summary>
[Collection("MapRegistry")]
public class CelestialArcheryGroundsMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(CelestialArcheryGroundsMap.MapId); } }
    const int BossX = 62, BossY = 23;

    static List<(string type, int count, int x, int y, int w, int h)> Camps()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        int a = src.IndexOf("CelestialArcheryGrounds =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = src.Substring(a, src.IndexOf("};", a, StringComparison.Ordinal) - a);
        var list = new List<(string, int, int, int, int, int)>();
        foreach (Match m in Regex.Matches(block, "new FrostHollowMap\\.Zone\\(\"(\\w+)\", (\\d+), (\\d+), (\\d+), (\\d+), (\\d+), (\\d+)f"))
            list.Add((m.Groups[1].Value, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value)));
        return list;
    }

    [Fact]
    public void IsLiveAndLinkedBothWaysWithGalecrestsEastGate()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == CelestialArcheryGroundsMap.MapId);
        IGameMap galecrest = MapRegistry.Get(GalecrestFrontierMap.MapId);
        var toArchery = galecrest.Portals.Where(p => p.TargetMapId == CelestialArcheryGroundsMap.MapId).ToArray();
        Assert.Equal(3, toArchery.Length);
        Assert.All(toArchery, p => { Assert.True(p.Tx >= 69); Assert.Equal(CelestialArcheryGroundsMap.GateArrivalTx, p.TargetTx); Assert.Equal(CelestialArcheryGroundsMap.GateArrivalTy, p.TargetTy); Assert.False(galecrest.IsSolidTile(p.Tx, p.Ty)); });
        Assert.Equal(3, Map.Portals.Length);
        Assert.All(Map.Portals, p => { Assert.Equal(GalecrestFrontierMap.MapId, p.TargetMapId); Assert.Equal(1, p.Tx); Assert.False(Map.IsSolidTile(p.Tx, p.Ty)); });
        Assert.All(Map.Portals, p => { Assert.Equal(GalecrestFrontierMap.ArcheryArrivalTx, p.TargetTx); Assert.Equal(GalecrestFrontierMap.ArcheryArrivalTy, p.TargetTy); });
        Assert.False(galecrest.IsSolidTile(GalecrestFrontierMap.ArcheryArrivalTx, GalecrestFrontierMap.ArcheryArrivalTy));
        Assert.False(Map.IsSolidTile(CelestialArcheryGroundsMap.GateArrivalTx, CelestialArcheryGroundsMap.GateArrivalTy));
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
    }

    [Fact]
    public void EveryWalkableTileReachesTheGate()
    {
        IGameMap map = Map;
        var seen = new HashSet<int>(); var open = new Stack<int>();
        open.Push(CelestialArcheryGroundsMap.GateArrivalTy * map.Width + CelestialArcheryGroundsMap.GateArrivalTx);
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
        Assert.Equal(7, camps.Count);
        Assert.Equal(27, camps.Sum(c => c.count));
        Assert.Equal(new[] { "sagAstralQuillkeeper", "sagIvoryHalberdSentinel", "sagZephyrBastion" }, camps.Select(c => c.type).Distinct().OrderBy(t => t).ToArray());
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
                    Assert.True(TaurusMapTests.Dist(x, y, CelestialArcheryGroundsMap.GateArrivalTx, CelestialArcheryGroundsMap.GateArrivalTy) >= 5, "camp tile " + x + "," + y + " next to the arrival");
                    foreach (MapPortal p in Map.Portals) Assert.True(TaurusMapTests.Dist(x, y, p.Tx, p.Ty) >= 5, "camp tile " + x + "," + y + " next to the gate");
                    Assert.True(TaurusMapTests.Dist(x, y, BossX, BossY) >= 7, "camp tile " + x + "," + y + " inside the boss plaza");
                }
        }
        Assert.False(Map.IsSolidTile(BossX, BossY));
        // the level climbs with the distance from the gate: the nearest camp of each species is further away than the nearest of the level below
        double Nearest(string t) => camps.Where(c => c.type == t).Min(c => TaurusMapTests.Dist(c.x + c.w / 2, c.y + c.h / 2, CelestialArcheryGroundsMap.GateArrivalTx, CelestialArcheryGroundsMap.GateArrivalTy));
        Assert.True(Nearest("sagIvoryHalberdSentinel") < Nearest("sagAstralQuillkeeper"));
        Assert.True(Nearest("sagAstralQuillkeeper") < Nearest("sagZephyrBastion"));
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
        Assert.Equal(54, Level("sagIvoryHalberdSentinel"));
        Assert.Equal(55, Level("sagAstralQuillkeeper"));
        Assert.Equal(56, Level("sagZephyrBastion"));
        Assert.Equal(57, Level("sagAsterion"));
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case CelestialArcheryGroundsId: return MonsterDef.SagAsterion;", spawn);
        Assert.Contains("AsterionTile = new Vector2Int(" + BossX + ", " + BossY + ")", spawn);
        // the user's rule for map / dungeon bosses: exactly 2 skills (1 AOE dodge + 1 signature)
        string skills = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/Rpg/WantedSkills/WantedSkillTable.cs"));
        int s0 = skills.IndexOf("WantedSkillDef[] Asterion =", StringComparison.Ordinal);
        Assert.True(s0 > 0);
        string table = skills.Substring(s0, skills.IndexOf("};", s0, StringComparison.Ordinal) - s0);
        Assert.Equal(2, Regex.Matches(table, "new WantedSkillDef").Count);
        Assert.Contains("case \"sagAsterion\": return Asterion;", skills);
        // the user kept the design's damage (05/12): Celestial Arrowfall x2.2, Heaven's Piercer x3.0
        Assert.Matches(@"Celestial Arrowfall[^}]*DamageMult = 2\.2f", table);
        Assert.Matches(@"Heaven's Piercer[^}]*DamageMult = 3\.0f", table);
    }

    [Fact]
    public void TheRewardChestStandsInTheBossCourtsNorthEastCornerAndCanBeOpened()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/Rpg/DungeonPoints.cs"));
        Match m = Regex.Match(src, @"new ChestDef\(""ca-quiver"", ""celestialArcheryGrounds"", (\d+), (\d+), (\d+), false, ""ca""\)");
        Assert.True(m.Success);
        int x = int.Parse(m.Groups[1].Value), y = int.Parse(m.Groups[2].Value);
        Assert.True(x >= 64 && y <= 16, "the chest belongs in the boss court's north-east corner");
        Assert.True(Map.IsSolidTile(x, y), "a chest stands on a solid tile (DungeonPoints rule)");
        Assert.True(!Map.IsSolidTile(x, y + 1) || !Map.IsSolidTile(x - 1, y), "the chest needs an open tile beside it");
        Assert.True(TaurusMapTests.Dist(x, y, BossX, BossY) >= 7, "the chest is not on top of the boss");
    }
}
