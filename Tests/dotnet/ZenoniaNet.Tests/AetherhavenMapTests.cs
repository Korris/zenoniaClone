using System.Collections.Generic;
using System.IO;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Aetherhaven (07/12/2026, the Aquarius cloud city, Lv79-84 region): a safe live TEST map (the Leo region it hangs off is still unlinked, Skydrift Archipelago not
/// built: MapRegistry.UnlinkedTestMaps), no monsters / boss, every walkable tile connected to the start, the airship portal ring 2-way with Solara Oasis' dock,
/// the sealed Westwind Gate spots reachable, every NPC with room around it, the T8 smith and the potion seller registered on this map.
/// </summary>
[Collection("MapRegistry")]
public class AetherhavenMapTests
{
    static IGameMap Map { get { return MapRegistry.Get(AetherhavenMap.MapId); } }

    static HashSet<int> Reach(IGameMap map) { return NamelessSanctuaryMapTests.Reach(map, AetherhavenMap.PlazaTx, AetherhavenMap.PlazaTy); }

    [Fact]
    public void IsASafeLiveTestTown()
    {
        Assert.Contains(MapRegistry.Live, m => m.Id == AetherhavenMap.MapId);
        Assert.Contains(AetherhavenMap.MapId, MapRegistry.UnlinkedTestMaps);
        Assert.Equal(72, Map.Width); Assert.Equal(48, Map.Height);
        Assert.False(Map.Hostile);
        string spawn = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/MapSpawnTable.cs"));
        Assert.Contains("public const string AetherhavenId = \"aetherhaven\";", spawn);
        Assert.Contains("case AetherhavenId: return NoZones;", spawn);
        Assert.Contains("case AetherhavenId: return null;", spawn);
    }

    [Fact]
    public void EveryWalkableTileReachesTheStart()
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
    public void AirshipPortalsGoBothWaysWithSolaraOasis()
    {
        IGameMap map = Map, solara = MapRegistry.Get(SolaraOasisMap.MapId);
        HashSet<int> seen = Reach(map);
        Assert.Equal(5, map.Portals.Length);   // the portal ring (54-56,14) + the top of the gangway (61-62,11)
        foreach (var p in map.Portals)
        {
            Assert.Equal(SolaraOasisMap.MapId, p.TargetMapId);
            Assert.Equal(SolaraOasisMap.DockArrivalTx, p.TargetTx); Assert.Equal(SolaraOasisMap.DockArrivalTy, p.TargetTy);
            Assert.True(seen.Contains(p.Ty * map.Width + p.Tx), "portal " + p.Tx + "," + p.Ty + " is not reachable open ground");
            Assert.True(TaurusMapTests.Dist(p.Tx, p.Ty, AetherhavenMap.DockArrivalTx, AetherhavenMap.DockArrivalTy) >= 2, "dock arrival too close to portal " + p.Tx + "," + p.Ty);
        }
        Assert.False(map.IsSolidTile(AetherhavenMap.DockArrivalTx, AetherhavenMap.DockArrivalTy));
        Assert.True(seen.Contains(AetherhavenMap.DockArrivalTy * map.Width + AetherhavenMap.DockArrivalTx));
        Assert.False(solara.IsSolidTile(SolaraOasisMap.DockArrivalTx, SolaraOasisMap.DockArrivalTy));
        var back = System.Array.FindAll(solara.Portals, p => p.TargetMapId == AetherhavenMap.MapId);
        Assert.Equal(3, back.Length);
        Assert.All(back, p => { Assert.Equal(AetherhavenMap.DockArrivalTx, p.TargetTx); Assert.Equal(AetherhavenMap.DockArrivalTy, p.TargetTy); Assert.False(solara.IsSolidTile(p.Tx, p.Ty)); });
        Assert.True(AetherhavenMap.IsAirshipRoute(SolaraOasisMap.MapId, AetherhavenMap.MapId));
        Assert.True(AetherhavenMap.IsAirshipRoute(AetherhavenMap.MapId, SolaraOasisMap.MapId));
        Assert.False(AetherhavenMap.IsAirshipRoute(SolaraOasisMap.MapId, GildedDunesMap.MapId));
    }

    [Fact]
    public void GateSpotsAndArrivalsAreReachableOpenGround()
    {
        IGameMap map = Map;
        HashSet<int> seen = Reach(map);
        foreach (var s in AetherhavenMap.GateSpots) Assert.True(seen.Contains(s.y * map.Width + s.x), "gate spot " + s + " is not reachable open ground");
        foreach (var a in new[] { (AetherhavenMap.DockArrivalTx, AetherhavenMap.DockArrivalTy), (AetherhavenMap.WestArrivalTx, AetherhavenMap.WestArrivalTy), (AetherhavenMap.PlazaTx, AetherhavenMap.PlazaTy) })
        {
            Assert.True(seen.Contains(a.Item2 * map.Width + a.Item1), "arrival " + a + " is not reachable");
            foreach (var s in AetherhavenMap.GateSpots) Assert.True(TaurusMapTests.Dist(s.x, s.y, a.Item1, a.Item2) >= 2, "arrival " + a + " too close to gate spot " + s);
        }
    }

    [Fact]
    public void EveryNpcStandsOnOpenGroundWithRoomAroundAndTheShopsSellHere()
    {
        IGameMap map = Map;
        HashSet<int> seen = Reach(map);
        Assert.Equal(5, map.Npcs.Length);
        string defs = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/NpcDefs.cs"));
        foreach (var n in map.Npcs)
        {
            Assert.Contains("{ \"" + n.Id + "\",", defs);
            Assert.True(seen.Contains(n.Ty * map.Width + n.Tx), "NPC " + n.Id + " is not on reachable open ground");
            int open = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if ((dx != 0 || dy != 0) && !map.IsSolidTile(n.Tx + dx, n.Ty + dy)) open++;
            Assert.True(open >= 4, "NPC " + n.Id + " is too cramped (" + open + " open neighbours)");
        }
        // the shops (Rpg assembly, not compiled here): read the catalogs' source
        string potions = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/Rpg/PotionCatalog.cs"));
        Assert.Contains("Aetherhaven = \"aetherhaven\"", potions);
        Assert.Contains("case \"aetherCeleste\": return Aetherhaven;", potions);
        string gear = File.ReadAllText(TaurusMapTests.RepoFile("Assets/Scripts/Rpg/GearCatalog.cs"));
        Assert.Contains("case \"aetherBrannoc\": return PotionShops.Aetherhaven;", gear);
        Assert.Contains("case \"aetherBrannoc\": minTier = 8; maxTier = 8; return true;", gear);
    }
}
