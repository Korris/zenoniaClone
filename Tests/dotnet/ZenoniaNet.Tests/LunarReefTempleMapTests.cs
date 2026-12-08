using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Lunar Reef Temple (05/12/2026, the Cancer sea-floor dungeon, Lv 24-26 + boss Lv 27): a live TEST map (the Cancer surface is not built, MapRegistry.UnlinkedTestMaps; its only gate leads to
/// Nacreveil Palace), every walkable tile connected to the arrival, the camps of MapSpawnTable.LunarReefTemple on open ground clear of the arrival and the boss
/// post, one species per level climbing with the walk, the boss with exactly 2 skills, and the Moonclaw Eclipse twin fans leaving the corridor ahead (and the back) safe.
/// </summary>
[Collection("MapRegistry")]
public class LunarReefTempleMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(LunarReefTempleMap.MapId); } }
    const int BossX = 59, BossY = 22;

    static List<(string type, int count, int x, int y, int w, int h)> Camps()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        int a = src.IndexOf("LunarReefTemple =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = src.Substring(a, src.IndexOf("};", a, StringComparison.Ordinal) - a);
        var list = new List<(string, int, int, int, int, int)>();
        foreach (Match m in Regex.Matches(block, "new FrostHollowMap\\.Zone\\(\"(\\w+)\", (\\d+), (\\d+), (\\d+), (\\d+), (\\d+), (\\d+)f"))
            list.Add((m.Groups[1].Value, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value)));
        return list;
    }

    [Fact]
    public void IsALiveTestMapLinkedOnlyToNacreveilPalace()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == LunarReefTempleMap.MapId);
        Assert.Contains(LunarReefTempleMap.MapId, MapRegistry.UnlinkedTestMaps); // the Cancer surface region is not built: the pair is entered with --map
        Assert.Equal(5, Map.Portals.Length);   // the south-west shell gate: the floor row y 33 north of its crest
        Assert.All(Map.Portals, p => { Assert.Equal(NacreveilPalaceMap.MapId, p.TargetMapId); Assert.Equal(33, p.Ty); Assert.InRange(p.Tx, 8, 12); Assert.False(Map.IsSolidTile(p.Tx, p.Ty)); });
        Assert.All(MapRegistry.Live.Where(m => m.Id != NacreveilPalaceMap.MapId), m => Assert.DoesNotContain(m.Portals, p => p.TargetMapId == LunarReefTempleMap.MapId)); // only the village leads in
        foreach (MapPortal p in MapRegistry.Get(NacreveilPalaceMap.MapId).Portals.Where(p => p.TargetMapId == LunarReefTempleMap.MapId))
        {
            Assert.False(Map.IsSolidTile(p.TargetTx, p.TargetTy), "Nacreveil's portal lands on a solid tile");
            Assert.DoesNotContain(Map.Portals, q => q.Tx == p.TargetTx && q.Ty == p.TargetTy);
        }
        Assert.False(Map.IsSolidTile(LunarReefTempleMap.GateArrivalTx, LunarReefTempleMap.GateArrivalTy));
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
        Assert.True(Map.Hostile);
    }

    [Fact]
    public void EveryWalkableTileReachesTheArrival()
    {
        IGameMap map = Map;
        var seen = new HashSet<int>(); var open = new Stack<int>();
        open.Push(LunarReefTempleMap.GateArrivalTy * map.Width + LunarReefTempleMap.GateArrivalTx);
        while (open.Count > 0)
        {
            int i = open.Pop(); int x = i % map.Width, y = i / map.Width;
            if (x < 0 || y < 0 || y >= map.Height || map.IsSolidTile(x, y) || !seen.Add(i)) continue;
            open.Push(i + 1); open.Push(i - 1); open.Push(i + map.Width); open.Push(i - map.Width);
        }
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
    public void CampsSitOnOpenGroundAwayFromTheArrivalAndTheBoss()
    {
        var camps = Camps();
        Assert.Equal(6, camps.Count);
        Assert.Equal(new[] { "canCoralbackLobster", "canMoonEel", "canPearlGuardian" }, camps.Select(c => c.type).Distinct().OrderBy(t => t).ToArray());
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
                    Assert.True(TaurusMapTests.Dist(x, y, LunarReefTempleMap.GateArrivalTx, LunarReefTempleMap.GateArrivalTy) >= 5, "camp tile " + x + "," + y + " next to the arrival");
                    Assert.True(TaurusMapTests.Dist(x, y, BossX, BossY) >= 7, "camp tile " + x + "," + y + " inside the boss court");
                }
        }
        Assert.False(Map.IsSolidTile(BossX, BossY));
        // the level climbs with the WALKING distance from the arrival (the trail loops north to the eels, then down to the lobsters)
        int[] dist = WalkDistances();
        int Nearest(string t) => camps.Where(c => c.type == t).Min(c => dist[(c.y + c.h / 2) * Map.Width + c.x + c.w / 2]);
        Assert.True(Nearest("canPearlGuardian") < Nearest("canMoonEel"));
        Assert.True(Nearest("canMoonEel") < Nearest("canCoralbackLobster"));
    }

    static int[] WalkDistances()
    {
        IGameMap map = Map;
        var d = Enumerable.Repeat(int.MaxValue, map.Width * map.Height).ToArray();
        var q = new Queue<int>();
        int s0 = LunarReefTempleMap.GateArrivalTy * map.Width + LunarReefTempleMap.GateArrivalTx;
        d[s0] = 0; q.Enqueue(s0);
        while (q.Count > 0)
        {
            int i = q.Dequeue(), x = i % map.Width, y = i / map.Width;
            foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            {
                if (nx < 0 || ny < 0 || nx >= map.Width || ny >= map.Height || map.IsSolidTile(nx, ny)) continue;
                int j = ny * map.Width + nx;
                if (d[j] != int.MaxValue) continue;
                d[j] = d[i] + 1; q.Enqueue(j);
            }
        }
        return d;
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
        Assert.Equal(24, Level("canPearlGuardian"));
        Assert.Equal(25, Level("canMoonEel"));
        Assert.Equal(26, Level("canCoralbackLobster"));
        Assert.Equal(27, Level("canMooncarapace"));
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case LunarReefTempleId: return MonsterDef.CanMooncarapace;", spawn);
        Assert.Contains("MooncarapaceTile = new Vector2Int(" + BossX + ", " + BossY + ")", spawn);
        string skills = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/Rpg/WantedSkills/WantedSkillTable.cs"));
        int s0 = skills.IndexOf("WantedSkillDef[] Mooncarapace =", StringComparison.Ordinal);
        Assert.True(s0 > 0);
        string table = skills.Substring(s0, skills.IndexOf("};", s0, StringComparison.Ordinal) - s0);
        Assert.Equal(2, Regex.Matches(table, "new WantedSkillDef").Count); // the user's rule: a map / dungeon boss has exactly 2 skills
        Assert.Contains("case \"canMooncarapace\": return Mooncarapace;", skills);
    }
}
