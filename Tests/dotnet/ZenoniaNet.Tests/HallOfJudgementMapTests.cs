using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Hall of Judgement (05/12/2026, Libra dungeon behind Clockwork Outskirts' north-west arch, guards Lv 47-49, boss Lv 50): portals both ways with Clockwork's arch,
/// every walkable tile connected to the gate, the camps of MapSpawnTable.HallOfJudgement on open ground, clear of the gate, one species per level, the boss post open
/// and away from every camp. MapSpawnTable needs Unity: its source is read.
/// </summary>
[Collection("MapRegistry")]
public class HallOfJudgementMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(HallOfJudgementMap.MapId); } }
    const int BossX = 55, BossY = 11;

    static List<(string type, int count, int x, int y, int w, int h)> Camps()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        int a = src.IndexOf("HallOfJudgement =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = src.Substring(a, src.IndexOf("};", a, StringComparison.Ordinal) - a);
        var list = new List<(string, int, int, int, int, int)>();
        foreach (Match m in Regex.Matches(block, "new FrostHollowMap\\.Zone\\(\"(\\w+)\", (\\d+), (\\d+), (\\d+), (\\d+), (\\d+), (\\d+)f"))
            list.Add((m.Groups[1].Value, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value)));
        return list;
    }

    [Fact]
    public void IsLiveAndLinkedBothWaysWithClockworksArch()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == HallOfJudgementMap.MapId);
        IGameMap clockwork = MapRegistry.Get(ClockworkOutskirtsMap.MapId);
        Assert.Equal(3, clockwork.Portals.Count(p => p.TargetMapId == HallOfJudgementMap.MapId && p.Ty == 4));
        Assert.All(Map.Portals, p => Assert.Equal(ClockworkOutskirtsMap.MapId, p.TargetMapId));
        Assert.All(Map.Portals, p => { Assert.Equal(ClockworkOutskirtsMap.JudgementArrivalTx, p.TargetTx); Assert.Equal(ClockworkOutskirtsMap.JudgementArrivalTy, p.TargetTy); });
        Assert.False(clockwork.IsSolidTile(ClockworkOutskirtsMap.JudgementArrivalTx, ClockworkOutskirtsMap.JudgementArrivalTy));
        foreach (MapPortal p in clockwork.Portals.Where(p => p.TargetMapId == HallOfJudgementMap.MapId)) Assert.False(clockwork.IsSolidTile(p.Tx, p.Ty));
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
    }

    [Fact]
    public void EveryWalkableTileReachesTheGate()
    {
        IGameMap map = Map;
        var seen = new HashSet<int>(); var open = new Stack<int>();
        open.Push(HallOfJudgementMap.GateArrivalTy * map.Width + HallOfJudgementMap.GateArrivalTx);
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
        Assert.Equal(6, camps.Count);
        Assert.Equal(16, camps.Sum(c => c.count));
        Assert.Equal(new[] { "libGravestoneExecutioner", "libOathbreakerKnight", "libVeilboundJusticar" }, camps.Select(c => c.type).Distinct().OrderBy(t => t).ToArray());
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
                    Assert.True(TaurusMapTests.Dist(x, y, HallOfJudgementMap.GateArrivalTx, HallOfJudgementMap.GateArrivalTy) >= 5, "camp tile " + x + "," + y + " next to the arrival");
                    foreach (MapPortal p in Map.Portals) Assert.True(TaurusMapTests.Dist(x, y, p.Tx, p.Ty) >= 5, "camp tile " + x + "," + y + " next to the gate");
                    Assert.True(TaurusMapTests.Dist(x, y, BossX, BossY) >= 6, "camp tile " + x + "," + y + " inside the boss hall");
                }
        }
        Assert.False(Map.IsSolidTile(BossX, BossY));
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
        Assert.Equal(47, Level("libOathbreakerKnight"));
        Assert.Equal(48, Level("libVeilboundJusticar"));
        Assert.Equal(49, Level("libGravestoneExecutioner"));
        Assert.Equal(50, Level("libAegisArbiter"));
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case HallOfJudgementId: return MonsterDef.LibAegisArbiter;", spawn);
        Assert.Contains("AegisArbiterTile = new Vector2Int(" + BossX + ", " + BossY + ")", spawn);
    }
}
