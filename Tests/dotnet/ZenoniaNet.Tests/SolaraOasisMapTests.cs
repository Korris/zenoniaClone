using System.Collections.Generic;
using System.IO;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Solara Oasis (07/12/2026, the Leo trade city, Lv72-78 region; V2 "Open Royal Oasis" painting 07/12): a safe live TEST map (Cinderfall and Skydrift Isles are
/// not built: MapRegistry.UnlinkedTestMaps, south sun gate -> Gilded Dunes), no monsters / boss, every walkable tile connected to the start, the gate spots (west lion
/// gate foot, inside the south sun gate arch, airship dock ring) and their arrival tiles on reachable open ground, every NPC with room around it, the two lake bridges
/// walkable 2 tiles wide end to end.
/// </summary>
[Collection("MapRegistry")]
public class SolaraOasisMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(SolaraOasisMap.MapId); } }

    static HashSet<int> Reach(IGameMap map) { return NamelessSanctuaryMapTests.Reach(map, SolaraOasisMap.PlazaTx, SolaraOasisMap.PlazaTy); }

    [Fact]
    public void IsASafeLiveTestTown()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == SolaraOasisMap.MapId);
        Assert.Contains(SolaraOasisMap.MapId, MapRegistry.UnlinkedTestMaps);
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
        Assert.False(Map.Hostile);
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("public const string SolaraOasisId = \"solaraOasis\";", spawn);
        Assert.Contains("case SolaraOasisId: return NoZones;", spawn);
        Assert.Contains("case SolaraOasisId: return null;", spawn);
    }

    [Fact]
    public void EveryWalkableTileReachesThePlaza()
    {
        IGameMap map = Map;
        HashSet<int> seen = Reach(map);
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (!map.IsSolidTile(x, y)) Assert.True(seen.Contains(y * map.Width + x), "walkable tile " + x + "," + y + " cannot be reached");
        for (int y = map.Height - 3; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++) Assert.True(map.IsSolidTile(x, y), "HUD row tile " + x + "," + y + " must be solid");
    }

    [Fact]
    public void GateSpotsAndArrivalsAreReachableOpenGround()
    {
        IGameMap map = Map;
        HashSet<int> seen = Reach(map);
        Assert.Equal(10, SolaraOasisMap.GateSpots.Length);
        foreach (var s in SolaraOasisMap.GateSpots) Assert.True(seen.Contains(s.y * map.Width + s.x), "gate spot " + s + " is not reachable open ground");
        int[,] arrivals = { { SolaraOasisMap.WestArrivalTx, SolaraOasisMap.WestArrivalTy }, { SolaraOasisMap.SouthArrivalTx, SolaraOasisMap.SouthArrivalTy }, { SolaraOasisMap.DockArrivalTx, SolaraOasisMap.DockArrivalTy } };
        for (int i = 0; i < 3; i++)
        {
            int ax = arrivals[i, 0], ay = arrivals[i, 1];
            Assert.True(seen.Contains(ay * map.Width + ax), "arrival " + ax + "," + ay + " is not reachable");
            foreach (var s in SolaraOasisMap.GateSpots) Assert.True(TaurusMapTests.Dist(s.x, s.y, ax, ay) >= 2, "arrival " + ax + "," + ay + " too close to gate spot " + s);
        }
        // the sun gate: walk in under the arch (opening x 37-40 rows 33-39), its piers / towers solid, nothing past the portal row
        for (int y = 36; y <= 40; y++) { Assert.True(map.IsSolidTile(36, y), "sun gate west pier (36," + y + ")"); Assert.True(map.IsSolidTile(41, y), "sun gate east pier (41," + y + ")"); }
        for (int x = 37; x <= 40; x++) { Assert.False(map.IsSolidTile(x, 36), "sun gate opening (" + x + ",36)"); Assert.True(map.IsSolidTile(x, 40), "outside the sun gate (" + x + ",40)"); }
        // the south sun gate leads to Gilded Dunes (07/12/2026); Cinderfall / Skydrift Isles not built yet, their spots stay reserved
        // the airship dock ring flies to Aetherhaven (07/12/2026): 3 portals x 59-61 row 9 -> Zephyr Harbor (AetherhavenMapTests checks the way back)
        var dock = System.Array.FindAll(map.Portals, p => p.TargetMapId == AetherhavenMap.MapId);
        Assert.Equal(3, dock.Length);
        Assert.All(dock, p => { Assert.Equal(9, p.Ty); Assert.InRange(p.Tx, 59, 61); Assert.Equal(AetherhavenMap.DockArrivalTx, p.TargetTx); Assert.Equal(AetherhavenMap.DockArrivalTy, p.TargetTy); });
        var south = System.Array.FindAll(map.Portals, p => p.TargetMapId == GildedDunesMap.MapId);
        Assert.Equal(4, south.Length);
        Assert.All(south, p => { Assert.Equal(GildedDunesMap.MapId, p.TargetMapId); Assert.Equal(GildedDunesMap.GateArrivalTx, p.TargetTx); Assert.Equal(GildedDunesMap.GateArrivalTy, p.TargetTy); Assert.Equal(39, p.Ty); Assert.InRange(p.Tx, 37, 40); });
        // the west lion gate leads to Embermaw Caldera (Aries, 07/12/2026): 3 portals on the gate foot x 6-8 row 21 (EmbermawCalderaMapTests checks the way back)
        var west = System.Array.FindAll(map.Portals, p => p.TargetMapId == EmbermawCalderaMap.MapId);
        Assert.Equal(3, west.Length);
        Assert.All(west, p => { Assert.Equal(21, p.Ty); Assert.InRange(p.Tx, 6, 8); Assert.Equal(EmbermawCalderaMap.GateArrivalTx, p.TargetTx); Assert.Equal(EmbermawCalderaMap.GateArrivalTy, p.TargetTy); });
        Assert.Equal(10, south.Length + dock.Length + west.Length);
    }

    [Fact]
    public void BothLakeBridgesAreWalkableTwoTilesWide()
    {
        IGameMap map = Map;
        for (int y = 18; y <= 25; y++) for (int x = 59; x <= 60; x++) Assert.False(map.IsSolidTile(x, y), "north bridge (" + x + "," + y + ")");
        for (int y = 28; y <= 36; y++) for (int x = 59; x <= 60; x++) Assert.False(map.IsSolidTile(x, y), "south bridge (" + x + "," + y + ")");
        Assert.False(map.IsSolidTile(59, 26)); Assert.False(map.IsSolidTile(59, 27));   // through the gazebo, between its front columns
    }

    [Fact]
    public void EveryNpcStandsOnOpenGroundWithRoomAround()
    {
        IGameMap map = Map;
        HashSet<int> seen = Reach(map);
        Assert.True(map.Npcs.Length >= 5);
        string defs = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/NpcDefs.cs"));
        foreach (var n in map.Npcs)
        {
            Assert.Contains("{ \"" + n.Id + "\",", defs);
            Assert.True(seen.Contains(n.Ty * map.Width + n.Tx), "NPC " + n.Id + " is not on reachable open ground");
            int open = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if ((dx != 0 || dy != 0) && !map.IsSolidTile(n.Tx + dx, n.Ty + dy)) open++;
            Assert.True(open >= 4, "NPC " + n.Id + " is too cramped (" + open + " open neighbours)");
        }
    }
}
