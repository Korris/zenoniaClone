using System.Collections.Generic;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>Sweet Citadel map 2 (V5.0 96 x 96, 16/12/2026): a live unlinked test map, 96 x 96 in 4 x 4 chunks, rows from the painted ground
/// (Tools/build-sweet-citadel2-map.py), props from the JSON text asset (also on the server), every walkable tile reachable from the arrival,
/// the west lane and map 1's east corridor point at each other, the east pad a dead end, the castle body solid, fields clear of props.</summary>
public class SweetCitadel2MapTests
{
    static IGameMap Map { get { return MapRegistry.Get(SweetCitadel2Map.MapId); } }
    static HashSet<int> Reach() { return NamelessSanctuaryMapTests.Reach(Map, SweetCitadel2Map.StartTx, SweetCitadel2Map.StartTy); }

    [Fact]
    public void IsALiveUnlinkedTestMapOfTheLayoutSize()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == SweetCitadel2Map.MapId);
        Assert.Contains(SweetCitadel2Map.MapId, MapRegistry.UnlinkedTestMaps);
        Assert.Equal(SweetCitadel2Map.MapId, MapRegistry.FindLaunch("sweetCitadel2").Id);
        Assert.Equal(96, Map.Width); Assert.Equal(96, Map.Height);
        Assert.Equal(4, Map.GroundChunkCols); Assert.Equal(4, Map.GroundChunkRows);
        Assert.True(Map.Hostile);
        Assert.True(SweetCitadelMaps.Is(Map) && SweetCitadelMaps.Is(SweetCitadel1Map.MapId));
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 4; c++)
                Assert.True(System.IO.File.Exists(TaurusMapTests.RepoFile("Assets/Resources/Sprites/village/tiles/sweet-citadel2-ground-r" + r + "c" + c + ".png")));
    }

    [Fact]
    public void PropsAndDecorComeFromTheTextAssetAndAllHaveArt()
    {
        var sc = (SweetCitadel2Map)Map;
        Assert.True(Map.Props.Length >= 60, "blocking props " + Map.Props.Length);
        Assert.True(sc.Data.Decor.Length > 1000, "decor " + sc.Data.Decor.Length);
        Assert.Single(sc.Data.Castle);
        Assert.True(System.IO.File.Exists(TaurusMapTests.RepoFile("Assets/Resources/Sprites/village/props/" + sc.Data.Castle[0].Base + ".png")));
        Assert.DoesNotContain(sc.Data.Decor, d => d.Type == "scpCastleFacade");
        foreach (MapProp p in Map.Props) { PropDef d; Assert.True(VillagePropDefs.TryGet(p.Type, out d), p.Type); }
        foreach (SweetDecor d in sc.Data.Decor)
            Assert.True(System.IO.File.Exists(TaurusMapTests.RepoFile("Assets/Resources/Sprites/village/props/" + d.Type + ".png")), d.Type);
    }

    [Fact]
    public void EveryWalkableTileIsReachableAndTheEdgesAreSolid()
    {
        HashSet<int> seen = Reach();
        for (int y = 0; y < 96; y++)
            for (int x = 0; x < 96; x++)
            {
                bool walk = !Map.IsSolidTile(x, y);
                Assert.True(!walk || seen.Contains(y * 96 + x), "cut off " + x + "," + y);
                if (y >= 93 || y == 0) Assert.False(walk, "edge / HUD " + x + "," + y);
                if (x == 95) Assert.False(walk, "east edge (Archbaker Chronos not built) " + x + "," + y);
                if (x == 0) Assert.Equal(y >= SweetCitadel2Map.WestLaneRow0 && y < SweetCitadel2Map.WestLaneRow0 + SweetCitadel2Map.WestLaneRows, walk);
                if (y <= 2) Assert.False(walk, "behind the castle / north band " + x + "," + y);
                if (x >= 26 && x <= 70 && y >= 5 && y <= 12) Assert.False(walk, "castle " + x + "," + y);
            }
        // boss plaza, castle door (top of the stairs), reward garden, the east pad, the meadows, every field
        foreach (var t in new[] { (47, 26), (48, 14), (48, 17), (81, 18), (94, 35), (94, 36), (60, 46), (22, 52), (60, 92), (25, 72), (8, 82), (70, 70), (55, 70), (44, 66), (14, 33), (13, 14) })
            Assert.Contains(t.Item2 * 96 + t.Item1, seen);
    }

    [Fact]
    public void PortalsJoinMap1BothWays()
    {
        Assert.Equal(SweetCitadel2Map.WestLaneRows, Map.Portals.Length);
        IGameMap map1 = MapRegistry.Get(SweetCitadel1Map.MapId);
        foreach (MapPortal p in Map.Portals)
        {
            Assert.Equal(0, p.Tx); Assert.InRange(p.Ty, 62, 68);
            Assert.Equal(SweetCitadel1Map.MapId, p.TargetMapId);
            Assert.False(map1.IsSolidTile(p.TargetTx, p.TargetTy));
        }
        var back = new List<MapPortal>(map1.Portals).FindAll(p => p.TargetMapId == SweetCitadel2Map.MapId);
        Assert.Equal(6, back.Count);
        foreach (MapPortal p in back) { Assert.Equal(SweetCitadel2Map.ArrivalTx, p.TargetTx); Assert.Equal(SweetCitadel2Map.ArrivalTy, p.TargetTy); }
        Assert.False(Map.IsSolidTile(SweetCitadel2Map.ArrivalTx, SweetCitadel2Map.ArrivalTy));
    }

    [Fact]
    public void FieldsAreOpenAndClearOfProps()
    {
        string src = System.IO.File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case SweetCitadel2Id: return SweetCitadel2;", src);
        Assert.Contains("case SweetCitadel2Id: return MonsterDef.SweetDuchessMarzipan;", src);
        Assert.Contains("case SweetCitadel2Id: return SweetDuchess2Tile;", src);
        Assert.Contains("SweetCitadel2Id = \"" + SweetCitadel2Map.MapId + "\"", src);
        Assert.Contains("SweetDuchess2Tile = new Vector2Int(" + SweetCitadel2Map.BossTx + ", " + SweetCitadel2Map.BossTy + ")", src);
        HashSet<int> seen = Reach();
        Assert.Contains(SweetCitadel2Map.BossTy * 96 + SweetCitadel2Map.BossTx, seen);
        int a = src.IndexOf("Zone[] SweetCitadel2 ="), b = src.IndexOf("};", a);
        MatchCollection zones = Regex.Matches(src.Substring(a, b - a), @"Zone\(""(\w+)"", (\d+), (\d+), (\d+), (\d+), (\d+),");
        Assert.Equal(7, zones.Count);
        int total = 0;
        foreach (Match z in zones)
        {
            int count = int.Parse(z.Groups[2].Value), tx = int.Parse(z.Groups[3].Value), ty = int.Parse(z.Groups[4].Value);
            int w = int.Parse(z.Groups[5].Value), h = int.Parse(z.Groups[6].Value), open = 0;
            total += count;
            for (int y = ty; y < ty + h; y++)
                for (int x = tx; x < tx + w; x++)
                {
                    if (seen.Contains(y * 96 + x)) open++;
                    int dx = x - SweetCitadel2Map.StartTx, dy = y - SweetCitadel2Map.StartTy;
                    Assert.True(dx * dx + dy * dy >= 25, z.Groups[1].Value + " too close to the arrival");
                }
            Assert.Equal(w * h, open);
            Assert.True(open >= 2 * count, z.Groups[1].Value + ": " + open + " open for " + count);
            Assert.DoesNotContain(((SweetCitadel2Map)Map).Data.Decor, d => d.X >= tx && d.X < tx + w && d.Y >= ty && d.Y < ty + h);
            foreach (MapProp p in Map.Props)
                Assert.False(p.Tx >= tx && p.Tx < tx + w && p.Ty >= ty && p.Ty < ty + h, z.Groups[1].Value + " has prop " + p.Type);
        }
        Assert.Equal(38, total);   // V5.0 layout.json: Macaron Hopper 8 + 4, Sugar Knight 8 + 6, Royal Cake Golem 8 + 4
    }
}
