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
        Assert.Contains(Map.Props, p => p.Type == "scpTeaTable" && p.Tx == 93 && p.Ty == 60);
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
            Assert.Equal(SweetCitadel1Map.GateRow, p.Ty); Assert.InRange(p.Tx, SweetCitadel1Map.GateX0, SweetCitadel1Map.GateX1);
            Assert.Contains(p.Ty * 120 + p.Tx, seen);
        }
        Assert.Equal(8, Map.Portals.Length);
    }

    [Fact]
    public void RiverIsSolidAndTheThreeBridgesJoinTheBanks()
    {
        HashSet<int> seen = Reach();
        for (int y = 2; y < 92; y++)
        {
            bool bridge = (y >= 18 && y <= 22) || (y >= 48 && y <= 53) || (y >= 78 && y <= 83);
            for (int x = 42; x <= 49; x++)
                Assert.Equal(!bridge, Map.IsSolidTile(x, y));
        }
        foreach (int y in new[] { 20, 50, 80 }) { Assert.Contains(y * 120 + 40, seen); Assert.Contains(y * 120 + 51, seen); }
        // farther corners: Royal Bakery (west), Candy Garden chest room door, chess garden, castle stair and the boss court
        foreach (var t in new[] { (12, 40), (30, 86), (60, 40), (108, 30), (100, 15), (16, 10) }) Assert.Contains(t.Item2 * 120 + t.Item1, seen);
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
            Assert.True(open >= 2 * count, z.Groups[1].Value + ": " + open + " open for " + count);
            foreach (MapProp p in Map.Props)
                Assert.False(p.Tx >= tx && p.Tx < tx + w && p.Ty >= ty && p.Ty < ty + h, z.Groups[1].Value + " has prop " + p.Type + " at " + p.Tx + "," + p.Ty);
        }
    }
}
