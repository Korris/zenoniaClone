using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Leo hunting map Gilded Dunes (07/12/2026, Lv72-78 + field boss Azrakhan, the Gilded Tyrant). A live TEST map until the Leo region is linked (MapRegistry.UnlinkedTestMaps);
/// its north sun gate leads up to Solara Oasis' south arrival; every walkable tile connected to the arrival and above the HUD rows; camps (MapSpawnTable, read as text: it needs
/// Unity) on open ground, twice the tiles of their count, clear of the portal / arrival and of the boss court, levels rising away from the gate; the Eclipse Palace lion gate stays
/// sealed (no portal, its door solid, its stair top open for the future portal); Azrakhan has exactly 2 skills (user: a map boss gets exactly 2 skills).
/// </summary>
[Collection("MapRegistry")]
public class GildedDunesMapTests
{
    static IGameMap Dunes { get { return MapRegistry.Get(GildedDunesMap.MapId); } }

    static List<(string type, int count, int x, int y, int w, int h)> Camps()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        int a = src.IndexOf("GildedDunes =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = src.Substring(a, src.IndexOf("};", a, StringComparison.Ordinal) - a);
        var list = new List<(string, int, int, int, int, int)>();
        foreach (Match m in Regex.Matches(block, "new FrostHollowMap\\.Zone\\(\"(\\w+)\", (\\d+), (\\d+), (\\d+), (\\d+), (\\d+), (\\d+)f"))
            list.Add((m.Groups[1].Value, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value)));
        return list;
    }

    [Fact]
    public void IsALiveTestMapLinkedToSolaraOasis()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == GildedDunesMap.MapId);
        Assert.Contains(GildedDunesMap.MapId, MapRegistry.UnlinkedTestMaps);
        Assert.Equal(72, Dunes.Width); Assert.Equal(48, Dunes.Height); Assert.True(Dunes.Hostile);
        Assert.NotEmpty(Dunes.Portals);
        Assert.All(Dunes.Portals, p =>
        {
            Assert.Equal(SolaraOasisMap.MapId, p.TargetMapId);
            Assert.Equal(SolaraOasisMap.SouthArrivalTx, p.TargetTx); Assert.Equal(SolaraOasisMap.SouthArrivalTy, p.TargetTy);
            Assert.InRange(p.Ty, 1, 6); Assert.InRange(p.Tx, 14, 23); // the north sun gate
        });
        // the sealed Eclipse Palace gate (east): no portal, its door solid, the stair top in front of it open for the future portal
        for (int x = 61; x <= 64; x++) Assert.True(Dunes.IsSolidTile(x, 24), "door " + x);
        Assert.False(Dunes.IsSolidTile(GildedDunesMap.EclipseGateSpot.x, GildedDunesMap.EclipseGateSpot.y));
    }

    [Fact]
    public void EveryWalkableTileReachesTheArrival()
    {
        IGameMap map = Dunes;
        Assert.False(map.IsSolidTile(GildedDunesMap.GateArrivalTx, GildedDunesMap.GateArrivalTy));
        Assert.False(map.IsSolidTile(GildedDunesMap.BossTx, GildedDunesMap.BossTy));
        HashSet<int> seen = NamelessSanctuaryMapTests.Reach(map, GildedDunesMap.GateArrivalTx, GildedDunesMap.GateArrivalTy);
        foreach (MapPortal p in map.Portals) Assert.Contains(p.Ty * map.Width + p.Tx, seen);
        Assert.Contains(GildedDunesMap.BossTy * map.Width + GildedDunesMap.BossTx, seen);
        Assert.Contains(GildedDunesMap.EclipseGateSpot.y * map.Width + GildedDunesMap.EclipseGateSpot.x, seen);
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (!map.IsSolidTile(x, y))
                {
                    Assert.True(seen.Contains(y * map.Width + x), "walkable tile " + x + "," + y + " is cut off");
                    Assert.True(y < map.Height - 3, "walkable tile " + x + "," + y + " is under the HUD");
                }
    }

    [Fact]
    public void CampsSitOnOpenGroundClearOfGateAndBossWithLevelsRising()
    {
        var camps = Camps();
        Assert.Equal(new[] { "leoDuneReaver", "leoObsidianPraetorian", "leoSunfangRavager" }, camps.Select(c => c.type).Distinct().OrderBy(t => t).ToArray());
        IGameMap map = Dunes;
        foreach (var c in camps)
        {
            for (int y = c.y; y < c.y + c.h; y++)
                for (int x = c.x; x < c.x + c.w; x++)
                {
                    Assert.False(map.IsSolidTile(x, y), c.type + " rect " + c.x + "," + c.y + " has a solid tile at " + x + "," + y);
                    Assert.True(TaurusMapTests.Dist(x, y, GildedDunesMap.GateArrivalTx, GildedDunesMap.GateArrivalTy) >= 5, "camp tile " + x + "," + y + " next to the arrival");
                    foreach (MapPortal p in map.Portals) Assert.True(TaurusMapTests.Dist(x, y, p.Tx, p.Ty) >= 5, "camp tile " + x + "," + y + " next to a portal");
                    Assert.True(TaurusMapTests.Dist(x, y, GildedDunesMap.BossTx, GildedDunesMap.BossTy) >= 8, "camp tile " + x + "," + y + " inside the boss court");
                }
            Assert.True(c.w * c.h >= 2 * c.count, c.type + " rect " + c.x + "," + c.y + " is too small");
        }
        // levels rise with the distance from the gate: mean camp-centre distance Sunfang < Reaver < Praetorian
        Func<string, double> far = t => camps.Where(c => c.type == t).Average(c => TaurusMapTests.Dist(c.x + c.w / 2, c.y + c.h / 2, GildedDunesMap.GateArrivalTx, GildedDunesMap.GateArrivalTy));
        Assert.True(far("leoSunfangRavager") < far("leoDuneReaver"));
        Assert.True(far("leoDuneReaver") < far("leoObsidianPraetorian"));
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case GildedDunesId: return MonsterDef.LeoAzrakhan;", spawn);
        Assert.Contains("AzrakhanTile = new Vector2Int(" + GildedDunesMap.BossTx + ", " + GildedDunesMap.BossTy + ")", spawn);
    }

    [Fact]
    public void LeoMonstersHaveTheirLevelsAndTheBossTwoSkills()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MonsterDef.cs"));
        foreach (var (id, lv) in new[] { ("leoSunfangRavager", 72), ("leoDuneReaver", 74), ("leoObsidianPraetorian", 76), ("leoAzrakhan", 78) })
        {
            Match m = Regex.Match(src, "new MonsterDef\\(\"[^\"]+\", \"" + id + "\", [\\d.]+f, [\\d.]+f, [\\d.]+f, [\\d.]+f, (\\d+)");
            Assert.True(m.Success, id);
            Assert.Equal(lv, int.Parse(m.Groups[1].Value));
            Assert.Contains("case \"" + id + "\": return Leo", src);
        }
        // 07/12: the Lv72 lion was redesigned as a desert basilisk (it read as the same creature as the lion boss); the id stays, only the shown name changed
        Assert.Contains("new MonsterDef(\"Sunspine Ravager\", \"leoSunfangRavager\"", src);
        string table = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/Rpg/WantedSkills/WantedSkillTable.cs"));
        int a = table.IndexOf("WantedSkillDef[] Azrakhan =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = table.Substring(a, table.IndexOf("};", a, StringComparison.Ordinal) - a);
        Assert.Equal(2, Regex.Matches(block, "new WantedSkillDef").Count);
        Assert.Contains("case \"leoAzrakhan\": return Azrakhan;", table);
    }
}
