using System.Collections.Generic;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>Sunshore Beach (12/12/2026, v2 13/12/2026), split on 13/12/2026 into Beach 1 (Shipwreck Coast, master x 0-89) and Beach 2 (Suncrest Ruins,
/// a 54-column west extension + master x 90-143 at x - 36), joined by the standard portal light on an open map edge (rows 73-77): both live unlinked test maps, every painted way
/// reachable from each half's start, portals both ways, camps on open ground away from the start, the arrival and the boss.</summary>
public class SunshoreBeachMapTests
{
    static IGameMap Beach1 { get { return MapRegistry.Get(SunshoreBeach1Map.MapId); } }
    static IGameMap Beach2 { get { return MapRegistry.Get(SunshoreBeach2Map.MapId); } }

    [Fact]
    public void BothHalvesAreLiveUnlinkedTestMapsCutAtAChunkBorder()
    {
        foreach (string id in new[] { SunshoreBeach1Map.MapId, SunshoreBeach2Map.MapId })
        {
            Assert.Contains(MapRegistry.Live, m => m.Id == id);
            Assert.Contains(id, MapRegistry.UnlinkedTestMaps);
            Assert.True(SunshoreBeachMap.Is(id));
        }
        Assert.Null(MapRegistry.Get("sunshoreBeach"));                           // the old single map is gone ...
        Assert.Equal(SunshoreBeach1Map.MapId, MapRegistry.FindLaunch("sunshoreBeach").Id); // ... but `--map sunshoreBeach` still starts Beach 1
        Assert.Equal(90, Beach1.Width); Assert.Equal(96, Beach1.Height);
        Assert.Equal(108, Beach2.Width); Assert.Equal(96, Beach2.Height);
        // 80 px / tile, chunks of 18 x 12 tiles (1440 x 960 <= 2048 for Android): 5 x 8 and 6 x 8 (Beach 2 west extension 13/12)
        Assert.Equal(5, Beach1.GroundChunkCols); Assert.Equal(8, Beach1.GroundChunkRows);
        Assert.Equal(6, Beach2.GroundChunkCols); Assert.Equal(8, Beach2.GroundChunkRows);
        Assert.True(Beach1.Hostile && Beach2.Hostile);
        Assert.NotEqual(Beach1.GroundTexture, Beach2.GroundTexture);
    }

    [Fact]
    public void PortalsLeadBothWaysAcrossTheOpenEdge()
    {
        Assert.Equal(5, Beach1.Portals.Length); Assert.Equal(5, Beach2.Portals.Length);
        foreach (MapPortal p in Beach1.Portals)
        {
            Assert.Equal(89, p.Tx); Assert.InRange(p.Ty, 73, 77); Assert.False(Beach1.IsSolidTile(p.Tx, p.Ty));
            Assert.Equal(SunshoreBeach2Map.MapId, p.TargetMapId);
            Assert.Equal(SunshoreBeach2Map.ArrivalTx, p.TargetTx); Assert.Equal(SunshoreBeach2Map.ArrivalTy, p.TargetTy);
        }
        foreach (MapPortal p in Beach2.Portals)
        {
            Assert.Equal(0, p.Tx); Assert.InRange(p.Ty, 73, 77); Assert.False(Beach2.IsSolidTile(p.Tx, p.Ty));
            Assert.Equal(SunshoreBeach1Map.MapId, p.TargetMapId);
            Assert.Equal(SunshoreBeach1Map.ArrivalTx, p.TargetTx); Assert.Equal(SunshoreBeach1Map.ArrivalTy, p.TargetTy);
        }
        // arrivals stand on open sand reachable from the half's start, 3 tiles in from the lane, never on a trigger
        HashSet<int> r1 = NamelessSanctuaryMapTests.Reach(Beach1, SunshoreBeach1Map.StartTx, SunshoreBeach1Map.StartTy);
        HashSet<int> r2 = NamelessSanctuaryMapTests.Reach(Beach2, SunshoreBeach2Map.StartTx, SunshoreBeach2Map.StartTy);
        Assert.Contains(SunshoreBeach1Map.ArrivalTy * 90 + SunshoreBeach1Map.ArrivalTx, r1);
        Assert.Contains(SunshoreBeach2Map.ArrivalTy * 108 + SunshoreBeach2Map.ArrivalTx, r2);
        foreach (MapPortal p in Beach1.Portals) Assert.Contains(p.Ty * 90 + p.Tx, r1);
        foreach (MapPortal p in Beach2.Portals) Assert.Contains(p.Ty * 108 + p.Tx, r2);
        // the rest of each cut edge is closed (the map border), so the light marks the only way across
        for (int ty = 0; ty < 96; ty++)
        {
            if (ty >= 73 && ty <= 77) continue;
            Assert.True(Beach1.IsSolidTile(89, ty), "beach1 edge " + ty);
            Assert.True(Beach2.IsSolidTile(0, ty), "beach2 edge " + ty);
        }
        // the exit is out of sight of Beach 1's start (ChatGPT: the portal is not visible from START): ~57 tiles east, across the river
        Assert.True(89 - SunshoreBeach1Map.StartTx > 40);
    }

    [Fact]
    public void BridgeFordsStairsRuinsAndPierAreReachableFromEachStart()
    {
        HashSet<int> r1 = NamelessSanctuaryMapTests.Reach(Beach1, SunshoreBeach1Map.StartTx, SunshoreBeach1Map.StartTy);
        // bridge deck (west / middle / east), north ford, south ford, west beach (north / south), the east bank under the waterfall (opened pebble 87,37)
        foreach (var t in new[] { (64, 44), (69, 44), (73, 43), (68, 65), (65, 74), (36, 30), (42, 62), (32, 50), (80, 28), (87, 37), (85, 60) })
            Assert.Contains(t.Item2 * 90 + t.Item1, r1);
        HashSet<int> r2 = NamelessSanctuaryMapTests.Reach(Beach2, SunshoreBeach2Map.StartTx, SunshoreBeach2Map.StartTy);
        // temple stairs + plateau, behind ruin pillar 1, under the arch, the star ring (boss post), pier deck, behind the hanging crate,
        // behind the west pearl shell, east sand (master coordinates - 36)
        foreach (var t in new[] { (108, 20), (100, 12), (115, 9), (119, 8), (126, 12), (115, 77), (124, 79), (125, 72), (106, 74), (100, 50) })
            Assert.Contains(t.Item2 * 108 + (t.Item1 - 36), r2);
        // west extension (13/12): both stairs up to the Sunstone Terrace, the terrace, both ends of the Mirror Pool bridge, the Ancient Courtyard
        foreach (var t in new[] { (12, 20), (41, 20), (30, 12), (11, 38), (18, 34), (38, 48) })
            Assert.Contains(t.Item2 * 108 + t.Item1, r2);
    }

    [Fact]
    public void BottomHudRowsAreSolid()
    {
        for (int ty = 93; ty < 96; ty++)
        {
            for (int tx = 0; tx < 90; tx++) Assert.True(Beach1.IsSolidTile(tx, ty), "b1 " + tx + "," + ty);
            for (int tx = 0; tx < 108; tx++) Assert.True(Beach2.IsSolidTile(tx, ty), "b2 " + tx + "," + ty);
        }
    }

    [Fact]
    public void CampsAreOnOpenGroundAwayFromTheStartTheArrivalAndTheBoss()
    {
        // MapSpawnTable is not compiled into this project: read its source (like GildedDunesMapTests)
        string src = System.IO.File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case SunshoreBeach1Id: return SunshoreBeach1;", src);
        Assert.Contains("case SunshoreBeach2Id: return SunshoreBeach2;", src);
        Assert.Contains("case SunshoreBeach2Id: return MonsterDef.SunSuncrestColossus;", src);
        Assert.Contains("case SunshoreBeach2Id: return SuncrestColossusTile;", src);
        Assert.Contains("|| mapId == SunshoreBeach2Id || mapId == SweetCitadel1Id || mapId == SweetCitadel2Id; }", src);
        Assert.Contains("SunshoreBeach1Id = \"" + SunshoreBeach1Map.MapId + "\"", src);
        Assert.Contains("SunshoreBeach2Id = \"" + SunshoreBeach2Map.MapId + "\"", src);
        Match bm = Regex.Match(src, @"SuncrestColossusTile = new Vector2Int\((\d+), (\d+)\)");
        Assert.True(bm.Success);
        int bx = int.Parse(bm.Groups[1].Value), by = int.Parse(bm.Groups[2].Value);
        HashSet<int> r2 = NamelessSanctuaryMapTests.Reach(Beach2, SunshoreBeach2Map.StartTx, SunshoreBeach2Map.StartTy);
        Assert.Contains(by * 108 + bx, r2);
        CheckCamps(src, "Zone[] SunshoreBeach1 =", Beach1, SunshoreBeach1Map.StartTx, SunshoreBeach1Map.StartTy, SunshoreBeach1Map.ArrivalTx, SunshoreBeach1Map.ArrivalTy, -100, -100, 6);
        CheckCamps(src, "Zone[] SunshoreBeach2 =", Beach2, SunshoreBeach2Map.StartTx, SunshoreBeach2Map.StartTy, SunshoreBeach2Map.ArrivalTx, SunshoreBeach2Map.ArrivalTy, bx, by, 4);
    }

    static void CheckCamps(string src, string table, IGameMap map, int sx, int sy, int ax, int ay, int bx, int by, int minZones)
    {
        HashSet<int> seen = NamelessSanctuaryMapTests.Reach(map, sx, sy);
        int a = src.IndexOf(table), b = src.IndexOf("};", a);
        Assert.True(a >= 0, table);
        MatchCollection zones = Regex.Matches(src.Substring(a, b - a), @"Zone\(""(\w+)"", (\d+), (\d+), (\d+), (\d+), (\d+),");
        Assert.True(zones.Count >= minZones, table);
        foreach (Match z in zones)
        {
            int count = int.Parse(z.Groups[2].Value), tx = int.Parse(z.Groups[3].Value), ty = int.Parse(z.Groups[4].Value);
            int w = int.Parse(z.Groups[5].Value), h = int.Parse(z.Groups[6].Value), open = 0;
            Assert.True(tx >= 0 && ty >= 0 && tx + w <= map.Width && ty + h <= map.Height, z.Groups[1].Value + " outside " + map.Id);
            for (int y = ty; y < ty + h; y++)
                for (int x = tx; x < tx + w; x++)
                {
                    if (seen.Contains(y * map.Width + x)) open++;
                    Assert.True((x - sx) * (x - sx) + (y - sy) * (y - sy) >= 25, z.Groups[1].Value + " too close to the start at " + x + "," + y);
                    Assert.True((x - ax) * (x - ax) + (y - ay) * (y - ay) >= 25, z.Groups[1].Value + " too close to the arrival at " + x + "," + y);
                    Assert.True((x - bx) * (x - bx) + (y - by) * (y - by) >= 49, z.Groups[1].Value + " too close to the boss at " + x + "," + y);
                }
            Assert.True(open >= 2 * count, z.Groups[1].Value + " at " + tx + "," + ty + ": " + open + " open tiles for " + count);
        }
    }

    [Fact]
    public void BeachMonstersKeepTheLevelsOfTheLineup()
    {
        string src = System.IO.File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MonsterDef.cs"));
        foreach (var (id, lv) in new[] { ("sunSandyPuffle", 18), ("sunHermitBouncer", 19), ("sunCoralHopper", 20), ("sunTideJelly", 21), ("sunMangoPuffer", 22),
                                          ("sunReefShaman", 23), ("sunCoconutBruiser", 24), ("sunSuncrestColossus", 26) })
        {
            var m = Regex.Match(src, "new MonsterDef\\(\"[^\"]+\", \"" + id + "\", [\\d.]+f, [\\d.]+f, [\\d.]+f, [\\d.]+f, (\\d+)");
            Assert.True(m.Success, id);
            Assert.Equal(lv, int.Parse(m.Groups[1].Value));
            Assert.Contains("case \"" + id + "\": return Sun", src);
        }
    }

    [Fact]
    public void BigBeachDataStaysInTextAssetsPerHalf()
    {
        // ~9000 `new` in one static constructor crashed the game (13/12 15:38): cover / scatter / occluders are text assets, one set per half
        foreach (string k in new[] { "sunshore-beach1", "sunshore-beach2" })
            foreach (string f in new[] { "-ground-cover.txt", "-sand-scatter.txt", "-occluders.json" })
                Assert.True(System.IO.File.Exists(TaurusMapTests.RepoFile("Assets/Resources/Data/maps/" + k + f)), k + f);
        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 5; c++) Assert.True(System.IO.File.Exists(TaurusMapTests.RepoFile("Assets/Resources/Sprites/village/tiles/sunshore-beach1-ground-r" + r + "c" + c + ".png")));
            for (int c = 0; c < 6; c++) Assert.True(System.IO.File.Exists(TaurusMapTests.RepoFile("Assets/Resources/Sprites/village/tiles/sunshore-beach2-ground-r" + r + "c" + c + ".png")));
        }
    }
}
