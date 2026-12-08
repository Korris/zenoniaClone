using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>
/// XIII Ophiuchus hunting maps (06/12/2026): Ruins of the First World (field A) and Nullstar Wastes (field B + field boss Worldbreaker Abomination). Both live TEST maps until
/// Reverie Shoals (Pisces) leads to the region (MapRegistry.UnlinkedTestMaps); portals both ways Nameless Sanctuary <-> Ruins <-> Nullstar; every walkable tile connected to
/// the arrival and above the HUD rows; camps (MapSpawnTable, read as text: it needs Unity) on open ground, twice the tiles of their count, clear of portals / arrivals and
/// of the boss court; the two dungeon gates of Nullstar stay sealed (no portal: the dungeons are not built); every XIII monster is Lv90.
/// </summary>
[Collection("MapRegistry")]
public class XiiiFieldMapTests
{
    static IGameMap Ruins { get { return MapRegistry.Get(RuinsOfTheFirstWorldMap.MapId); } }
    static IGameMap Nullstar { get { return MapRegistry.Get(NullstarWastesMap.MapId); } }

    static List<(string type, int count, int x, int y, int w, int h)> Camps(string table)
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        int a = src.IndexOf(table + " =", StringComparison.Ordinal);
        Assert.True(a > 0, table);
        string block = src.Substring(a, src.IndexOf("};", a, StringComparison.Ordinal) - a);
        var list = new List<(string, int, int, int, int, int)>();
        foreach (Match m in Regex.Matches(block, "new FrostHollowMap\\.Zone\\(\"(\\w+)\", (\\d+), (\\d+), (\\d+), (\\d+), (\\d+), (\\d+)f"))
            list.Add((m.Groups[1].Value, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value)));
        return list;
    }

    static void AllReachable(IGameMap map, int sx, int sy)
    {
        Assert.False(map.IsSolidTile(sx, sy));
        HashSet<int> seen = NamelessSanctuaryMapTests.Reach(map, sx, sy);
        foreach (MapPortal p in map.Portals) Assert.Contains(p.Ty * map.Width + p.Tx, seen);
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (!map.IsSolidTile(x, y))
                {
                    Assert.True(seen.Contains(y * map.Width + x), map.Id + " walkable tile " + x + "," + y + " is cut off");
                    Assert.True(y < map.Height - 3, map.Id + " walkable tile " + x + "," + y + " is under the HUD");
                }
    }

    static void CampsOk(IGameMap map, List<(string type, int count, int x, int y, int w, int h)> camps, int ax, int ay, int bossX = -1, int bossY = -1)
    {
        foreach (var c in camps)
        {
            for (int y = c.y; y < c.y + c.h; y++)
                for (int x = c.x; x < c.x + c.w; x++)
                {
                    Assert.False(map.IsSolidTile(x, y), c.type + " rect " + c.x + "," + c.y + " has a solid tile at " + x + "," + y);
                    Assert.True(TaurusMapTests.Dist(x, y, ax, ay) >= 5, "camp tile " + x + "," + y + " next to the arrival");
                    foreach (MapPortal p in map.Portals) Assert.True(TaurusMapTests.Dist(x, y, p.Tx, p.Ty) >= 5, "camp tile " + x + "," + y + " next to a portal");
                    if (bossX >= 0) Assert.True(TaurusMapTests.Dist(x, y, bossX, bossY) >= 8, "camp tile " + x + "," + y + " inside the boss court");
                }
            Assert.True(c.w * c.h >= 2 * c.count, c.type + " rect " + c.x + "," + c.y + " is too small");
        }
    }

    [Fact]
    public void BothAreLiveTestMapsLinkedInARow()
    {
        foreach (string id in new[] { RuinsOfTheFirstWorldMap.MapId, NullstarWastesMap.MapId })
        {
            Assert.Contains(MapRegistry.Live, m => m.Id == id);
            Assert.Contains(id, MapRegistry.UnlinkedTestMaps);
            IGameMap m2 = MapRegistry.Get(id);
            Assert.Equal(72, m2.Width); Assert.Equal(48, m2.Height); Assert.True(m2.Hostile);
        }
        Assert.All(Ruins.Portals, p => Assert.True(p.TargetMapId == NamelessSanctuaryMap.MapId || p.TargetMapId == NullstarWastesMap.MapId));
        Assert.Contains(Ruins.Portals, p => p.TargetMapId == NullstarWastesMap.MapId && p.TargetTx == NullstarWastesMap.GateArrivalTx && p.TargetTy == NullstarWastesMap.GateArrivalTy);
        Assert.NotEmpty(Nullstar.Portals);
        Assert.All(Nullstar.Portals, p => { Assert.Equal(RuinsOfTheFirstWorldMap.MapId, p.TargetMapId); Assert.Equal(RuinsOfTheFirstWorldMap.DescentArrivalTx, p.TargetTx); Assert.Equal(RuinsOfTheFirstWorldMap.DescentArrivalTy, p.TargetTy); });
        foreach (MapPortal p in Ruins.Portals.Concat(Nullstar.Portals)) Assert.False(MapRegistry.Get(p.TargetMapId).IsSolidTile(p.TargetTx, p.TargetTy), "arrival of " + p.Tx + "," + p.Ty + " is solid");
        // the sealed dungeon gates (west Echoes of Genesis, east Throne of Oblivion): no portal, and the gate mouths stay solid
        Assert.All(Nullstar.Portals, p => Assert.InRange(p.Tx, 20, 52));
        for (int y = 19; y <= 25; y++) { Assert.True(Nullstar.IsSolidTile(1, y)); Assert.True(Nullstar.IsSolidTile(70, y)); }
    }

    [Fact]
    public void EveryWalkableTileReachesTheArrival()
    {
        AllReachable(Ruins, RuinsOfTheFirstWorldMap.GateArrivalTx, RuinsOfTheFirstWorldMap.GateArrivalTy);
        Assert.False(Ruins.IsSolidTile(RuinsOfTheFirstWorldMap.DescentArrivalTx, RuinsOfTheFirstWorldMap.DescentArrivalTy));
        AllReachable(Nullstar, NullstarWastesMap.GateArrivalTx, NullstarWastesMap.GateArrivalTy);
        Assert.False(Nullstar.IsSolidTile(NullstarWastesMap.BossTx, NullstarWastesMap.BossTy));
    }

    [Fact]
    public void CampsSitOnOpenGroundClearOfGatesAndBoss()
    {
        var ruins = Camps("RuinsOfTheFirstWorld");
        Assert.Equal(new[] { "ophEternalWatcher", "ophForgottenSoldier", "ophMemoryDevourer" }, ruins.Select(c => c.type).Distinct().OrderBy(t => t).ToArray());
        CampsOk(Ruins, ruins, RuinsOfTheFirstWorldMap.GateArrivalTx, RuinsOfTheFirstWorldMap.GateArrivalTy);
        foreach (var c in ruins) for (int y = c.y; y < c.y + c.h; y++) for (int x = c.x; x < c.x + c.w; x++)
            Assert.True(TaurusMapTests.Dist(x, y, RuinsOfTheFirstWorldMap.DescentArrivalTx, RuinsOfTheFirstWorldMap.DescentArrivalTy) >= 5);
        var nullstar = Camps("NullstarWastes");
        Assert.Equal(new[] { "ophChronicleGuardian", "ophNamelessBeast", "ophNullColossus" }, nullstar.Select(c => c.type).Distinct().OrderBy(t => t).ToArray());
        CampsOk(Nullstar, nullstar, NullstarWastesMap.GateArrivalTx, NullstarWastesMap.GateArrivalTy, NullstarWastesMap.BossTx, NullstarWastesMap.BossTy);
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case NullstarWastesId: return MonsterDef.OphWorldbreaker;", spawn);
        Assert.Contains("WorldbreakerTile = new Vector2Int(" + NullstarWastesMap.BossTx + ", " + NullstarWastesMap.BossTy + ")", spawn);
        Assert.Contains("case RuinsOfTheFirstWorldId: return null;", spawn);
    }

    [Fact]
    public void EveryXiiiMonsterIsLevel90()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MonsterDef.cs"));
        foreach (string id in new[] { "ophForgottenSoldier", "ophMemoryDevourer", "ophEternalWatcher", "ophNamelessBeast", "ophChronicleGuardian", "ophNullColossus", "ophWorldbreaker" })
        {
            Match m = Regex.Match(src, "new MonsterDef\\(\"[^\"]+\", \"" + id + "\", [\\d.]+f, [\\d.]+f, [\\d.]+f, [\\d.]+f, (\\d+)");
            Assert.True(m.Success, id);
            Assert.Equal(90, int.Parse(m.Groups[1].Value));
        }
    }
}
