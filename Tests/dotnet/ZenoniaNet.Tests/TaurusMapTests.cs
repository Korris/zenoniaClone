using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using Xunit;
using ZenoniaProto;
using ZenoniaProto.Rpg;

/// <summary>Taurus V4: Willowbrook V8 "capital of districts" 96x64 (27/11/2026: one ChatGPT painting in 3x3 windows, walled capital, plaza / palace / market / craftsmen / pet districts, six NPCs, city gate at the end of the south road) and Clover Meadows 96x64 (Z1 Cloverfield, camps C01 / C02 from MapSpawnTable.cs).</summary>
[Collection("MapRegistry")]
public class TaurusMapTests
{
    static IGameMap Village { get { return MapRegistry.Get(WorldFlags.StartMapId); } }
    static IGameMap Meadows { get { return MapRegistry.Get(TauCloverMeadowsMap.MapId); } }

    internal static string RepoFile(string relative)
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets"))) dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        return Path.Combine(dir, relative);
    }

    internal static double Dist(int ax, int ay, int bx, int by) { return Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by)); }

    internal static HashSet<int> Reach(IGameMap map, int sx, int sy)
    {
        var seen = new HashSet<int>();
        var open = new Stack<int>();
        open.Push(sy * map.Width + sx);
        while (open.Count > 0)
        {
            int i = open.Pop();
            int x = i % map.Width, y = i / map.Width;
            if (x < 0 || y < 0 || x >= map.Width || y >= map.Height || map.IsSolidTile(x, y) || !seen.Add(i)) continue;
            open.Push(i + 1); open.Push(i - 1); open.Push(i + map.Width); open.Push(i - map.Width);
        }
        return seen;
    }

    /// <summary>PlayerStart is built with GameConfig.MapH of the CURRENT map (the sim runs one map), so the map has to be current while it is read.</summary>
    internal static Vector2Int StartTile(IGameMap map)
    {
        try
        {
            MapRegistry.UseZoneMap(map);
            Vector2 f = map.PlayerStart; // feet: x = (tx + .5) * 16, y(up) = H*16 - ((ty + 1) * 16 - 2)
            return new Vector2Int(Mathf.FloorToInt(f.x / 16f), map.Height - 1 - Mathf.FloorToInt(f.y / 16f));
        }
        finally { MapRegistry.ResetState(); }
    }

    static void AssertAllWalkableTilesReachable(IGameMap map)
    {
        Vector2Int s = StartTile(map);
        Assert.False(map.IsSolidTile(s.x, s.y), map.Id + " start tile is solid");
        HashSet<int> reach = Reach(map, s.x, s.y);
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (!map.IsSolidTile(x, y)) Assert.True(reach.Contains(y * map.Width + x), map.Id + " tile " + x + "," + y + " is open but unreachable");
    }

    [Fact]
    public void BothMapsAreLiveWithTheDesignedSizes()
    {
        Assert.Equal(96, Village.Width); Assert.Equal(64, Village.Height); Assert.False(Village.Hostile);
        Assert.True(Village.Width <= GameConfig.MaxTilesW && Village.Height <= GameConfig.MaxTilesH); // TileNav / the zone interest grid are sized by the max
        Assert.Equal(96, Meadows.Width); Assert.Equal(64, Meadows.Height); Assert.True(Meadows.Hostile);
        Assert.True(Meadows.Width <= GameConfig.MaxTilesW && Meadows.Height <= GameConfig.MaxTilesH);
        Assert.Contains(MapRegistry.Live, m => m.Id == Village.Id);
        Assert.Equal("tauWillowbrookVillage", WorldFlags.StartMapId);
    }

    [Fact]
    public void EveryOpenTileOfBothMapsIsReachableFromTheStart()
    {
        AssertAllWalkableTilesReachable(Village);
        AssertAllWalkableTilesReachable(Meadows);
    }

    [Fact]
    public void TheBottomThreeRowsUnderTheHudAreBlocked()
    {
        foreach (IGameMap m in new[] { Village, Meadows })
            for (int y = m.Height - 3; y < m.Height; y++)
                for (int x = 0; x < m.Width; x++) Assert.True(m.IsSolidTile(x, y), m.Id + " row " + y);
    }

    [Fact]
    public void ThePortalsAreWalkableLeadBothWaysAndLandOnWalkableTilesOffTheirTriggers()
    {
        foreach (IGameMap m in new[] { Village, Meadows })
        {
            Assert.NotEmpty(m.Portals);
            foreach (MapPortal p in m.Portals)
            {
                Assert.False(m.IsSolidTile(p.Tx, p.Ty), m.Id + " portal tile solid");
                IGameMap target = MapRegistry.Get(p.TargetMapId);
                Assert.NotNull(target);
                Assert.False(target.IsSolidTile(p.TargetTx, p.TargetTy), "arrival tile solid in " + target.Id);
                Assert.DoesNotContain(target.Portals, q => q.Tx == p.TargetTx && q.Ty == p.TargetTy); // landing on a trigger would bounce straight back
                Assert.Contains(target.Portals, q => q.TargetMapId == m.Id); // the way back exists
                Assert.True(Reach(target, StartTile(target).x, StartTile(target).y).Contains(p.TargetTy * target.Width + p.TargetTx), "arrival not reachable in " + target.Id);
            }
        }
        Assert.All(Village.Portals, p => Assert.Contains(p.TargetMapId, new[] { TauCloverMeadowsMap.MapId, AurelithCapitalMap.MapId })); // city gate + the caravan stop to Aurelith (28/11)
        Assert.Contains(Village.Portals, p => p.TargetMapId == AurelithCapitalMap.MapId);
        Assert.All(Meadows.Portals.Where(p => p.TargetMapId != TauAncientRootShrineMap.MapId), p => Assert.Equal(Village.Id, p.TargetMapId)); // the other four go to the shrine (phase 06)
    }

    [Fact]
    public void VillageHasTheSixNpcsOnOpenTilesWithRoomAroundThem()
    {
        string[] ids = { "elderRowan", "cardMaster", "tauBram", "tauLumi", "tauMira", "tauFinn" };
        Assert.Equal(ids.Length, Village.Npcs.Length);
        foreach (string id in ids) Assert.Contains(Village.Npcs, n => n.Id == id);
        var seen = new HashSet<string>();
        foreach (MapNpc n in Village.Npcs)
        {
            Assert.True(seen.Add(n.Id));
            Assert.True(Village.IsSolidTile(n.Tx, n.Ty), "an NPC blocks its own tile");
            int open = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (!Village.IsSolidTile(n.Tx + dx, n.Ty + dy)) open++;
            Assert.True(open >= 3, n.Id + " is boxed in"); // V7: the painted lanes in front of the shops are 2-3 tiles deep
        }
    }

    [Fact]
    public void TheTradingPlazaTheSouthRoadAndTheGateStayOpen()
    {
        // user 27/11: "có quảng trường để người chơi tụ tập": the plaza interior is one open block, no NPC / painted object in it
        for (int y = 29; y <= 39; y++) for (int x = 40; x <= 56; x++) if (y <= 36 || (x >= 43 && x <= 53)) Assert.False(Village.IsSolidTile(x, y), "plaza " + x + "," + y);
        for (int y = 40; y <= 48; y++) for (int x = 46; x <= 52; x++) Assert.False(Village.IsSolidTile(x, y), "south road " + x + "," + y);
        for (int y = 49; y <= 60; y++) for (int x = 44; x <= 53; x++) Assert.True(Village.IsSolidTile(x, y), "under the painted gate arch " + x + "," + y); // the hero would be drawn on the arch
        foreach (MapPortal p in Village.Portals.Where(q => q.TargetMapId == TauCloverMeadowsMap.MapId)) { Assert.Equal(48, p.Ty); Assert.InRange(p.Tx, 46, 52); } // the exit is the foot of the city gate at the end of the south road
        Assert.Equal((49, 44), (TauWillowbrookVillageMap.GateArrivalTx, TauWillowbrookVillageMap.GateArrivalTy));
        for (int y = 12; y <= 19; y++) { Assert.False(Village.IsSolidTile(42, y)); Assert.False(Village.IsSolidTile(54, y)); } // the two painted palace stairs
        for (int y = 23; y <= 26; y++) Assert.False(Village.IsSolidTile(48, y)); // the stair from the plaza up to the palace landing
        Assert.Empty(Village.Props); // V7: everything is painted into the ground
        string spawn = File.ReadAllText(RepoFile("Assets/Scripts/MapSpawnTable.cs")); // MapSpawnTable needs Unity: read the source
        Assert.Contains("case TauWillowbrookVillageId: return NoZones;", spawn); // no monsters in the village
        Assert.Contains("case TauCloverMeadowsId: return TauCloverMeadows;", spawn);
        Assert.Contains("case TauWillowbrookVillageId: return null;", spawn); // no boss in the village, never the Frostfang King
        Assert.Contains("case TauCloverMeadowsId: return MonsterDef.TauBramblebackMatriarch;", spawn); // the field boss (phase 05)
    }

    [Fact]
    public void TheVillageIsCompactHousesAreAFewSecondsApart()
    {
        // user 27/11: "đừng cho user cảm giác đi 1 hồi mới tới 1 cái nhà": the map is no wider than 120 and no walkable tile is more than 12 tiles
        // (~2.5 s) from a building / wall / landmark tile ('T' in the rows): no big empty stretch to cross
        Assert.True(Village.Width <= 116 && Village.Height <= 70);
        var built = new List<Vector2Int>();
        for (int y = 0; y < Village.Height; y++) for (int x = 0; x < Village.Width; x++) if (((TileMapBase)Village).CharAt(x, y) == 'T') built.Add(new Vector2Int(x, y));
        for (int y = 0; y < Village.Height; y++)
            for (int x = 0; x < Village.Width; x++)
            {
                if (Village.IsSolidTile(x, y)) continue;
                int best = int.MaxValue;
                foreach (Vector2Int t in built) best = Math.Min(best, Math.Max(Math.Abs(t.x - x), Math.Abs(t.y - y)));
                Assert.True(best <= 12, "tile " + x + "," + y + " is " + best + " tiles from any building");
            }
    }

    [Fact]
    public void TheVillageNpcsStandWhereTheConceptPutsThem()
    {
        var want = new Dictionary<string, (int x, int y)> { { "elderRowan", (48, 21) }, { "tauBram", (80, 34) }, { "cardMaster", (18, 29) }, { "tauLumi", (79, 45) }, { "tauMira", (10, 35) }, { "tauFinn", (45, 47) } };
        var start = StartTile(Village);
        var all = Reach(Village, start.x, start.y);
        foreach (MapNpc n in Village.Npcs)
        {
            Assert.Equal(want[n.Id], (n.Tx, n.Ty));
            bool talkable = false; // at least one neighbour reachable from the start
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (all.Contains((n.Ty + dy) * Village.Width + n.Tx + dx)) talkable = true;
            Assert.True(talkable, n.Id + " cannot be reached");
        }
    }

    static HashSet<int> ReachAvoiding(IGameMap map, int sx, int sy, HashSet<int> closed)
    {
        var seen = new HashSet<int>();
        var open = new Stack<int>();
        open.Push(sy * map.Width + sx);
        while (open.Count > 0)
        {
            int i = open.Pop();
            int x = i % map.Width, y = i / map.Width;
            if (x < 0 || y < 0 || x >= map.Width || y >= map.Height || map.IsSolidTile(x, y) || closed.Contains(i) || !seen.Add(i)) continue;
            open.Push(i + 1); open.Push(i - 1); open.Push(i + map.Width); open.Push(i - map.Width);
        }
        return seen;
    }

    internal static List<Match> CampRects()
    {
        string src = File.ReadAllText(RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        int a = src.IndexOf("TauCloverMeadows =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = src.Substring(a, src.IndexOf("};", a, StringComparison.Ordinal) - a);
        var list = new List<Match>();
        foreach (Match m in Regex.Matches(block, "new FrostHollowMap\\.Zone\\(\"(\\w+)\", (\\d+), (\\d+), (\\d+), (\\d+), (\\d+), (\\d+)f(?:, (true|false))?\\)")) list.Add(m);
        return list;
    }

    [Fact]
    public void CampsC01AndC02AreSlimeRectsOnOpenGrassAwayFromTheRoadAndTheGate()
    {
        List<Match> camps = CampRects().GetRange(0, 2); // the first two entries (the other camps: TaurusMeadowCampsTests)
        Assert.Equal("9", camps[0].Groups[2].Value); Assert.Equal("true", camps[0].Groups[8].Value);   // C01: 9, passive
        Assert.Equal("7", camps[1].Groups[2].Value); Assert.NotEqual("true", camps[1].Groups[8].Value); // C02: 7
        Assert.All(camps, c => { Assert.Equal("tauCloverSlime", c.Groups[1].Value); Assert.Equal("12000", c.Groups[7].Value); });
        var entrances = new List<Vector2Int> { StartTile(Meadows) };
        foreach (MapPortal p in Meadows.Portals) entrances.Add(new Vector2Int(p.Tx, p.Ty));
        var road = new List<Vector2Int>();
        for (int y = 0; y < Meadows.Height; y++) for (int x = 0; x < Meadows.Width; x++) if (((TileMapBase)Meadows).CharAt(x, y) == 'd') road.Add(new Vector2Int(x, y));
        foreach (Match c in camps)
        {
            int count = int.Parse(c.Groups[2].Value), tx = int.Parse(c.Groups[3].Value), ty = int.Parse(c.Groups[4].Value), w = int.Parse(c.Groups[5].Value), h = int.Parse(c.Groups[6].Value);
            int free = 0;
            for (int y = ty; y < ty + h; y++)
                for (int x = tx; x < tx + w; x++)
                {
                    Assert.False(Meadows.IsSolidTile(x, y), "camp tile solid " + x + "," + y);
                    char ch = ((TileMapBase)Meadows).CharAt(x, y);
                    Assert.True(ch == 'g', "camp tile " + x + "," + y + " is " + ch + " (road / plaza?)");
                    free++;
                    foreach (Vector2Int e in entrances) Assert.True(Dist(x, y, e.x, e.y) >= 5f, "camp tile " + x + "," + y + " too close to " + e);
                    foreach (Vector2Int r in road) Assert.True(Dist(x, y, r.x, r.y) >= 3f, "camp tile " + x + "," + y + " hugs the road");
                }
            Assert.True(free >= 2 * count, "room for the monsters");
        }
    }

    [Fact]
    public void TheMeadowRoadRunsFromTheGateNorthAndLevelsGrowWithDistance()
    {
        Vector2Int s = StartTile(Meadows);
        Assert.True(s.y >= 55); // the south: new heroes start near the village gate
        HashSet<int> reach = Reach(Meadows, s.x, s.y);
        List<Match> camps = CampRects();
        // C01 is nearer the gate than C02 (Slimes only here; the level steps up in later camps)
        double Mid(Match c, int gx, int gy) { return Dist(int.Parse(c.Groups[3].Value) + int.Parse(c.Groups[5].Value) / 2, int.Parse(c.Groups[4].Value) + int.Parse(c.Groups[6].Value) / 2, gx, gy); }
        Assert.True(Mid(camps[0], s.x, s.y) < Mid(camps[1], s.x, s.y)); // V3.1: by distance (C01 east of the gate road, C02 west of it)
        Assert.Contains(42 * Meadows.Width + 47, reach); // V3.1: the road reaches the south end of the bridge B1
        Assert.False(Meadows.IsSolidTile(48, 24)); // phase 05: the road goes on north of the bridge
    }

    [Fact]
    public void GroundChunksMinimapAndBorderExistForBothMaps()
    {
        // phase 04 art: Tools/build-tau-25d-ground.py writes <ground>-r{r}c{c}.png at 64 px per tile (also village V6 116x66), the border tile and the minimap (place-tau-25d-props.py --minimap)
        foreach (IGameMap m in new[] { Village, Meadows })
        {
            const int tilePx = 64;
            Assert.True(m.GroundChunkCols > 1 && m.GroundChunkRows > 1);
            for (int r = 0; r < m.GroundChunkRows; r++)
                for (int c = 0; c < m.GroundChunkCols; c++)
                {
                    byte[] b = File.ReadAllBytes(RepoFile("Assets/Resources/" + m.GroundTexture + "-r" + r + "c" + c + ".png"));
                    int pw = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19], ph = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                    Assert.Equal(m.Width * tilePx / m.GroundChunkCols, pw); Assert.Equal(m.Height * tilePx / m.GroundChunkRows, ph);
                    Assert.True(pw <= 2048 && ph <= 2048);
                }
            Assert.True(File.Exists(RepoFile("Assets/Resources/" + m.GroundTexture + "-border.png")));
            Assert.True(File.Exists(RepoFile("Assets/Resources/" + m.GroundTexture + "-minimap.png")));
        }
    }

    [Fact]
    public void PropsOnlyBlockOffTheLanesAndHaveArt()
    {
        // every prop has a def + PNG; a blocking footprint never lands on a road, plaza, bridge or portal tile (Tools/place-tau-25d-props.py checks the rest)
        foreach (IGameMap m in new[] { Village, Meadows })
            foreach (MapProp p in m.Props)
            {
                PropDef d;
                Assert.True(VillagePropDefs.TryGet(p.Type, out d), p.Type);
                Assert.True(File.Exists(RepoFile("Assets/Resources/Sprites/village/props/" + p.Type + ".png")), p.Type);
                for (int y = p.Ty - d.FootH + 1; y <= p.Ty; y++)
                    for (int x = p.Tx; x < p.Tx + d.FootW; x++)
                    {
                        char ch = ((TileMapBase)m).CharAt(x, y);
                        Assert.False(ch == 'd' || ch == 'p' || ch == 'B', p.Type + " blocks " + ch + " at " + x + "," + y);
                        foreach (MapPortal q in m.Portals) Assert.False(q.Tx == x && q.Ty == y, p.Type + " on a portal");
                    }
            }
    }
}
