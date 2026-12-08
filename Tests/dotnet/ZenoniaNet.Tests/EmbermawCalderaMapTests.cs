using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Aries hunting map Embermaw Caldera (07/12/2026, Lv68-71 + field boss Magmahide Ravager). A live TEST map until the Leo / Aries region is linked (MapRegistry.UnlinkedTestMaps);
/// its east arch leads back to Solara Oasis' west arrival and Solara's west lion gate leads here (both ways); every walkable tile connected to the arrival and above the HUD rows;
/// the three bridges walkable two tiles wide; camps (MapSpawnTable, read as text: it needs Unity) on open ground, twice the tiles of their count, clear of the portal / arrival and
/// of the boss arena, levels rising away from the arch; the Cinderfall and Infernal Forge gates sealed (no portal, their reserved spots open); the boss has exactly 2 skills.
/// </summary>
[Collection("MapRegistry")]
public class EmbermawCalderaMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(EmbermawCalderaMap.MapId); } }

    static List<(string type, int count, int x, int y, int w, int h)> Camps()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        int a = src.IndexOf("EmbermawCaldera =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = src.Substring(a, src.IndexOf("};", a, StringComparison.Ordinal) - a);
        var list = new List<(string, int, int, int, int, int)>();
        foreach (Match m in Regex.Matches(block, "new FrostHollowMap\\.Zone\\(\"(\\w+)\", (\\d+), (\\d+), (\\d+), (\\d+), (\\d+), (\\d+)f"))
            list.Add((m.Groups[1].Value, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value)));
        return list;
    }

    [Fact]
    public void IsALiveTestMapLinkedBothWaysToSolaraOasis()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == EmbermawCalderaMap.MapId);
        Assert.Contains(EmbermawCalderaMap.MapId, MapRegistry.UnlinkedTestMaps);
        IGameMap map = Map;
        Assert.Equal(72, map.Width); Assert.Equal(48, map.Height); Assert.True(map.Hostile);
        Assert.Equal(3, map.Portals.Length);
        Assert.All(map.Portals, p =>
        {
            Assert.Equal(SolaraOasisMap.MapId, p.TargetMapId);
            Assert.Equal(SolaraOasisMap.WestArrivalTx, p.TargetTx); Assert.Equal(SolaraOasisMap.WestArrivalTy, p.TargetTy);
            Assert.Equal(29, p.Ty); Assert.InRange(p.Tx, 64, 66); // the foot of the glowing east arch
            Assert.True(map.IsSolidTile(p.Tx, p.Ty - 1), "under the arch (" + p.Tx + "," + (p.Ty - 1) + ") must be solid"); // map rule 34: the portal is the arch's foot
        });
        Assert.True(TaurusMapTests.Dist(EmbermawCalderaMap.GateArrivalTx, EmbermawCalderaMap.GateArrivalTy, 64, 29) >= 2);
        IGameMap solara = MapRegistry.Get(SolaraOasisMap.MapId);
        var back = Array.FindAll(solara.Portals, p => p.TargetMapId == EmbermawCalderaMap.MapId);
        Assert.Equal(3, back.Length);
        Assert.All(back, p => { Assert.Equal(EmbermawCalderaMap.GateArrivalTx, p.TargetTx); Assert.Equal(EmbermawCalderaMap.GateArrivalTy, p.TargetTy); });
        // the two sealed gates: no portal leads there, their reserved spots are open ground in front of solid doors
        Assert.Equal(6, EmbermawCalderaMap.SealedGateSpots.Length);
        foreach (var s in EmbermawCalderaMap.SealedGateSpots)
        {
            Assert.False(map.IsSolidTile(s.x, s.y), "sealed gate spot " + s);
            Assert.True(map.IsSolidTile(s.x, s.y - 1), "the door above " + s + " must be solid");
            Assert.DoesNotContain(map.Portals, p => p.Tx == s.x && p.Ty == s.y);
        }
    }

    [Fact]
    public void EveryWalkableTileReachesTheArrival()
    {
        IGameMap map = Map;
        Assert.False(map.IsSolidTile(EmbermawCalderaMap.GateArrivalTx, EmbermawCalderaMap.GateArrivalTy));
        Assert.False(map.IsSolidTile(EmbermawCalderaMap.BossTx, EmbermawCalderaMap.BossTy));
        HashSet<int> seen = NamelessSanctuaryMapTests.Reach(map, EmbermawCalderaMap.GateArrivalTx, EmbermawCalderaMap.GateArrivalTy);
        foreach (MapPortal p in map.Portals) Assert.Contains(p.Ty * map.Width + p.Tx, seen);
        Assert.Contains(EmbermawCalderaMap.BossTy * map.Width + EmbermawCalderaMap.BossTx, seen);
        foreach (var s in EmbermawCalderaMap.SealedGateSpots) Assert.Contains(s.y * map.Width + s.x, seen);
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (!map.IsSolidTile(x, y))
                {
                    Assert.True(seen.Contains(y * map.Width + x), "walkable tile " + x + "," + y + " is cut off");
                    Assert.True(y < map.Height - 3, "walkable tile " + x + "," + y + " is under the HUD");
                }
    }

    [Fact]
    public void TheThreeBridgesAndTheArenaStairAreWalkableTwoTilesWide()
    {
        IGameMap map = Map;
        for (int x = 17; x <= 25; x++) for (int y = 22; y <= 23; y++) Assert.False(map.IsSolidTile(x, y), "left bridge (" + x + "," + y + ")");
        for (int x = 44; x <= 52; x++) for (int y = 22; y <= 23; y++) Assert.False(map.IsSolidTile(x, y), "right bridge (" + x + "," + y + ")");
        for (int x = 14; x <= 25; x++) for (int y = 30; y <= 31; y++) Assert.False(map.IsSolidTile(x, y), "lower bridge (" + x + "," + y + ")");
        for (int y = 14; y <= 21; y++) for (int x = 53; x <= 55; x++) Assert.False(map.IsSolidTile(x, y), "arena stair (" + x + "," + y + ")");
        // magma under / beside the bridges stays solid
        for (int x = 19; x <= 23; x++) { Assert.True(map.IsSolidTile(x, 25), "magma below the left bridge"); Assert.True(map.IsSolidTile(x, 33), "magma below the lower bridge"); }
        for (int x = 46; x <= 50; x++) Assert.True(map.IsSolidTile(x, 25), "magma below the right bridge");
    }

    [Fact]
    public void CampsSitOnOpenGroundClearOfGateAndBossWithLevelsRising()
    {
        var camps = Camps();
        Assert.Equal(new[] { "ariCindercoilPangolin", "ariCrucibleBrute", "ariPyrewingMoth", "ariScorchmawSalamander" }, camps.Select(c => c.type).Distinct().OrderBy(t => t).ToArray());
        IGameMap map = Map;
        foreach (var c in camps)
        {
            for (int y = c.y; y < c.y + c.h; y++)
                for (int x = c.x; x < c.x + c.w; x++)
                {
                    Assert.False(map.IsSolidTile(x, y), c.type + " rect " + c.x + "," + c.y + " has a solid tile at " + x + "," + y);
                    Assert.True(TaurusMapTests.Dist(x, y, EmbermawCalderaMap.GateArrivalTx, EmbermawCalderaMap.GateArrivalTy) >= 5, "camp tile " + x + "," + y + " next to the arrival");
                    foreach (MapPortal p in map.Portals) Assert.True(TaurusMapTests.Dist(x, y, p.Tx, p.Ty) >= 5, "camp tile " + x + "," + y + " next to a portal");
                    Assert.True(TaurusMapTests.Dist(x, y, EmbermawCalderaMap.BossTx, EmbermawCalderaMap.BossTy) >= 8, "camp tile " + x + "," + y + " inside the boss arena");
                }
            Assert.True(c.w * c.h >= 2 * c.count, c.type + " rect " + c.x + "," + c.y + " is too small");
        }
        Func<string, double> far = t => camps.Where(c => c.type == t).Average(c => TaurusMapTests.Dist(c.x + c.w / 2, c.y + c.h / 2, EmbermawCalderaMap.GateArrivalTx, EmbermawCalderaMap.GateArrivalTy));
        Assert.True(far("ariCindercoilPangolin") < far("ariScorchmawSalamander"));
        Assert.True(far("ariScorchmawSalamander") < far("ariPyrewingMoth"));
        Assert.True(far("ariPyrewingMoth") < far("ariCrucibleBrute"));
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("case EmbermawCalderaId: return MonsterDef.AriMagmahideRavager;", spawn);
        Assert.Contains("MagmahideRavagerTile = new Vector2Int(" + EmbermawCalderaMap.BossTx + ", " + EmbermawCalderaMap.BossTy + ")", spawn);
    }

    [Fact]
    public void AriesMonstersHaveTheirLevelsAndTheBossTwoSkills()
    {
        string src = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MonsterDef.cs"));
        foreach (var (id, lv) in new[] { ("ariCindercoilPangolin", 68), ("ariScorchmawSalamander", 69), ("ariPyrewingMoth", 70), ("ariCrucibleBrute", 71), ("ariMagmahideRavager", 70) })
        {
            Match m = Regex.Match(src, "new MonsterDef\\(\"[^\"]+\", \"" + id + "\", [\\d.]+f, [\\d.]+f, [\\d.]+f, [\\d.]+f, (\\d+)");
            Assert.True(m.Success, id);
            Assert.Equal(lv, int.Parse(m.Groups[1].Value));
            Assert.Contains("case \"" + id + "\": return Ari", src);
        }
        Assert.Contains("Ranged = Rpg.MonsterRangedProfile.EmberClot", src);
        string table = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/Rpg/WantedSkills/WantedSkillTable.cs"));
        int a = table.IndexOf("WantedSkillDef[] MagmahideRavager =", StringComparison.Ordinal);
        Assert.True(a > 0);
        string block = table.Substring(a, table.IndexOf("};", a, StringComparison.Ordinal) - a);
        Assert.Equal(2, Regex.Matches(block, "new WantedSkillDef").Count);
        Assert.Contains("case \"ariMagmahideRavager\": return MagmahideRavager;", table);
    }
}
