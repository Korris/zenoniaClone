using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Clockwork Outskirts (05/12/2026, Libra hunting map Lv 43-50, north of Aurelith Capital): portals both ways with Aurelith's north gate, every walkable tile
/// connected to the gate, the camps of MapSpawnTable.ClockworkOutskirts on open ground, clear of the gate, the boss post open and away from every camp.
/// MapSpawnTable needs Unity: its source is read.
/// </summary>
[Collection("MapRegistry")]
public class ClockworkOutskirtsMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(ClockworkOutskirtsMap.MapId); } }

    static List<(string type, int count, int x, int y, int w, int h)> Camps()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        int a = src.IndexOf("ClockworkOutskirts =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = src.Substring(a, src.IndexOf("};", a, StringComparison.Ordinal) - a);
        var list = new List<(string, int, int, int, int, int)>();
        foreach (Match m in Regex.Matches(block, "new FrostHollowMap\\.Zone\\(\"(\\w+)\", (\\d+), (\\d+), (\\d+), (\\d+), (\\d+), (\\d+)f"))
            list.Add((m.Groups[1].Value, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value)));
        return list;
    }

    [Fact]
    public void IsLiveAndLinkedBothWaysWithAurelithsNorthGate()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == ClockworkOutskirtsMap.MapId);
        IGameMap aurelith = MapRegistry.Get(AurelithCapitalMap.MapId);
        Assert.Equal(5, aurelith.Portals.Count(p => p.TargetMapId == ClockworkOutskirtsMap.MapId && p.Ty == 10));
        var toAurelith = Map.Portals.Where(p => p.TargetMapId == AurelithCapitalMap.MapId).ToArray();
        Assert.Equal(4, toAurelith.Length);
        Assert.Equal(3, Map.Portals.Count(p => p.TargetMapId == HallOfJudgementMap.MapId));
        Assert.All(toAurelith, p => { Assert.Equal(AurelithCapitalMap.NorthGateArrivalTx, p.TargetTx); Assert.Equal(AurelithCapitalMap.NorthGateArrivalTy, p.TargetTy); });
        Assert.False(aurelith.IsSolidTile(AurelithCapitalMap.NorthGateArrivalTx, AurelithCapitalMap.NorthGateArrivalTy));
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
    }

    [Fact]
    public void EveryWalkableTileReachesTheGate()
    {
        IGameMap map = Map;
        var seen = new HashSet<int>(); var open = new Stack<int>();
        open.Push(ClockworkOutskirtsMap.GateArrivalTy * map.Width + ClockworkOutskirtsMap.GateArrivalTx);
        while (open.Count > 0)
        {
            int i = open.Pop(); int x = i % map.Width, y = i / map.Width;
            if (x < 0 || y < 0 || y >= map.Height || map.IsSolidTile(x, y) || !seen.Add(i)) continue;
            open.Push(i + 1); open.Push(i - 1); open.Push(i + map.Width); open.Push(i - map.Width);
        }
        foreach (MapPortal p in map.Portals) Assert.Contains(p.Ty * map.Width + p.Tx, seen);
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
        Assert.Equal(10, camps.Count);
        Assert.Equal(54, camps.Sum(c => c.count));
        Assert.Equal(new[] { "libClockworkSoldier", "libGearRat", "libRogueAutomaton" }, camps.Select(c => c.type).Distinct().OrderBy(t => t).ToArray());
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
                    Assert.True(TaurusMapTests.Dist(x, y, ClockworkOutskirtsMap.GateArrivalTx, ClockworkOutskirtsMap.GateArrivalTy) >= 5, "camp tile " + x + "," + y + " next to the arrival");
                    foreach (MapPortal p in Map.Portals) Assert.True(TaurusMapTests.Dist(x, y, p.Tx, p.Ty) >= 5, "camp tile " + x + "," + y + " next to the gate");
                    Assert.True(TaurusMapTests.Dist(x, y, 59, 8) >= 6, "camp tile " + x + "," + y + " inside the boss arena");
                }
        }
        Assert.False(Map.IsSolidTile(59, 8)); // the Juggernaut's post on the clock face
    }
}
