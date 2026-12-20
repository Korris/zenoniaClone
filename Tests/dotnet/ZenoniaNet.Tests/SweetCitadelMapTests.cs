using System.Collections.Generic;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>Sweet Citadel map 1 (14/12/2026, Master Layout V1.0): a live unlinked test map, 120 x 96 in 5 x 4 chunks, rows from the layout, blocking
/// props from the JSON text asset (also on the server), every walkable tile reachable from the spawn, the three bridges join both banks,
/// fields free of props with 2x their count in open tiles, the boss post on the throne court.</summary>
public class SweetCitadelMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(SweetCitadel1Map.MapId); } }
    static HashSet<int> Reach() { return NamelessSanctuaryMapTests.Reach(Map, SweetCitadel1Map.StartTx, SweetCitadel1Map.StartTy); }

    [Fact]
    public void IsALiveUnlinkedTestMapOfTheLayoutSize()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == SweetCitadel1Map.MapId);
        Assert.Contains(SweetCitadel1Map.MapId, MapRegistry.UnlinkedTestMaps);
        Assert.Equal(SweetCitadel1Map.MapId, MapRegistry.FindLaunch("sweetCitadel1").Id);
        Assert.Equal(120, Map.Width); Assert.Equal(96, Map.Height);
        Assert.True(Map.Width <= GameConfig.MaxTilesW && Map.Height <= GameConfig.MaxTilesH);   // TileNav / the zone interest grid
        Assert.Equal(5, Map.GroundChunkCols); Assert.Equal(4, Map.GroundChunkRows);           // 24 x 24 tiles = 1536 px per chunk
        Assert.True(Map.Hostile);
    }

    [Fact]
    public void PropsComeFromTheTextAssetAndAllHaveDefs()
    {
        Assert.True(System.IO.File.Exists(TaurusMapTests.RepoFile("Assets/Resources/Data/maps/sweet-citadel1-props.json")));
        Assert.True(Map.Props.Length > 100, "blocking props " + Map.Props.Length);
        var sc = (SweetCitadel1Map)Map;
        Assert.True(sc.Data.Decor.Length > 100);
        Assert.Contains(sc.Data.Emitters, e => e.Kind == "steam" && e.Rate >= 3f);   // the teapot
        foreach (MapProp p in Map.Props) { PropDef d; Assert.True(VillagePropDefs.TryGet(p.Type, out d), p.Type); }
        foreach (SweetDecor d in sc.Data.Decor) { PropDef def; Assert.True(VillagePropDefs.TryGet(d.Type, out def), d.Type); }
        Assert.Contains(Map.Props, p => p.Type == "scpTeaTable" && p.Tx == 65 && p.Ty == 44);
    }

    [Fact]
    public void EveryWalkableTileIsReachableAndTheHudRowsAreSolid()
    {
        HashSet<int> seen = Reach();
        for (int y = 0; y < 96; y++)
            for (int x = 0; x < 120; x++)
            {
                bool walk = !Map.IsSolidTile(x, y);
                Assert.True(!walk || seen.Contains(y * 120 + x), "cut off " + x + "," + y);
                if (y >= 93) Assert.False(walk, "under the HUD " + x + "," + y);
            }
        foreach (MapPortal p in Map.Portals)
        {
            if (p.TargetMapId == SweetCitadel2Map.MapId) { Assert.Equal(SweetCitadel1Map.EastX, p.Tx); Assert.InRange(p.Ty, SweetCitadel1Map.EastRow0, SweetCitadel1Map.EastRow1); }
            else { Assert.Equal(SweetCitadel1Map.GateRow, p.Ty); Assert.InRange(p.Tx, SweetCitadel1Map.GateX0, SweetCitadel1Map.GateX1); }
            Assert.Contains(p.Ty * 120 + p.Tx, seen);
        }
        Assert.Equal(8 + 6, Map.Portals.Length);
    }

    [Fact]
    public void RiverIsSolidAndTheThreeBridgesJoinTheBanks()
    {
        HashSet<int> seen = Reach();
        var map = (SweetCitadel1Map)Map;
        var river = map.Data.River;
        Assert.Equal(Map.Height * 4 + 1, river.Length);
        Assert.True(river[0].x - river[Map.Height * 4].x > 45);
        for (int y = 2; y < 92; y++)
        {
            var section = river[4*y + 2];
            int left = (int)System.Math.Round(section.x - section.y);
            int right = (int)System.Math.Round(section.x + section.y);
            Assert.InRange(right - left, 6, 9);
            bool bridge = (y >= 18 && y <= 22) || (y >= 41 && y <= 45) || (y >= 64 && y <= 68);
            for (int x = left; x < right; x++)
            {
                Assert.Equal(!bridge, Map.IsSolidTile(x, y));
                Assert.Equal(bridge ? 'g' : 'w', map.CharAt(x, y));
            }
        }
        foreach (var (x, y) in new[] { (52,18), (38,41), (21,64) })
        {
            int mid = 4*y + 10;
            Assert.Equal(x + 4f, river[mid].x);
            Assert.Equal(river[mid-1].x, river[mid+1].x);
            Assert.Contains(Map.Props, p => p.Type == "scpWaferBridge" && p.Tx == x && p.Ty == y + 4);
            for (int row = y; row <= y + 4; row++)
                for (int col = x - 2; col <= x + 9; col++)
                    Assert.Contains(row * Map.Width + col, seen);
        }
        for (int row = 37; row <= 42; row++)
            for (int col = 112; col <= 119; col++)
                Assert.Contains(row * Map.Width + col, seen);
        for (int row = 4; row <= 27; row++)
            for (int col = 69; col <= 96; col++)
                Assert.Contains(row * Map.Width + col, seen);
        // farther corners: Royal Bakery (west), Candy Garden chest room door, chess garden, castle stair and the boss court
        foreach (var t in new[] { (12, 40), (9, 10), (50, 57), (74, 30), (82, 15), (109, 12) }) Assert.Contains(t.Item2 * 120 + t.Item1, seen);
    }

    [Fact]
    public void FieldsAreOpenAndClearOfProps()
    {
        string src = System.IO.File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case SweetCitadel1Id: return SweetCitadel1;", src);
        Assert.Contains("case SweetCitadel1Id: return MonsterDef.SweetDuchessMarzipan;", src);
        Assert.Contains("case SweetCitadel1Id: return SweetDuchessTile;", src);
        Assert.Contains("SweetCitadel1Id = \"" + SweetCitadel1Map.MapId + "\"", src);
        HashSet<int> seen = Reach();
        Assert.Contains(SweetCitadel1Map.BossTy * 120 + SweetCitadel1Map.BossTx, seen);
        int a = src.IndexOf("Zone[] SweetCitadel1 ="), b = src.IndexOf("};", a);
        MatchCollection zones = Regex.Matches(src.Substring(a, b - a), @"Zone\(""(\w+)"", (\d+), (\d+), (\d+), (\d+), (\d+),");
        Assert.Equal(6, zones.Count);
        foreach (Match z in zones)
        {
            int count = int.Parse(z.Groups[2].Value), tx = int.Parse(z.Groups[3].Value), ty = int.Parse(z.Groups[4].Value);
            int w = int.Parse(z.Groups[5].Value), h = int.Parse(z.Groups[6].Value), open = 0;
            for (int y = ty; y < ty + h; y++)
                for (int x = tx; x < tx + w; x++)
                {
                    if (seen.Contains(y * 120 + x)) open++;
                    int dx = x - SweetCitadel1Map.StartTx, dy = y - SweetCitadel1Map.StartTy;
                    Assert.True(dx * dx + dy * dy >= 25, z.Groups[1].Value + " too close to the start");
                }
            Assert.True(w >= 16 && h >= 12);
            Assert.Equal(w*h, open);
            Assert.DoesNotContain(((SweetCitadel1Map)Map).Data.Decor,
                d => d.X >= tx && d.X < tx+w && d.Y >= ty && d.Y < ty+h);
            Assert.True(open >= 2 * count, z.Groups[1].Value + ": " + open + " open for " + count);
            foreach (MapProp p in Map.Props)
                Assert.False(p.Tx >= tx && p.Tx < tx + w && p.Ty >= ty && p.Ty < ty + h, z.Groups[1].Value + " has prop " + p.Type + " at " + p.Tx + "," + p.Ty);
        }
    }
}
