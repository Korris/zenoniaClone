using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Which monsters a map spawns, by map id: Amber Dunes, Emberfen Marsh and Willowbrook Meadows have their own zones and no boss, Frostfang Den and Sunken Reliquary their own zones and boss; every
    /// other hostile map keeps Frost Hollow's zones (the five old ones in its north-west valley plus the ten outer clusters) and the Frostfang King (the online zone server, the headless bench and the Editor tests depend on those). Keyed by string so the
    /// data needs no map class. A boss map's kill is saved per map (RpgSession.BossDefeatedOn) for the boss's own rewards; World Map 2.0 step 1 (13/11/2026) dropped the last portal gated on a kill
    /// (Frostfang Den -> Sunspire), so no map hides a portal any more (see HasOwnBoss / BossFor; there used to be HasBossGate and GatePassedOn here, both removed).
    /// </summary>
    public static class MapSpawnTable
    {
        public const string AmberDunesId = "amberDunes", FrostfangDenId = "frostfangDen", EmberfenMarshId = "emberfenMarsh", SunkenReliquaryId = "sunkenReliquary", WillowbrookMeadowsId = "willowbrookMeadows";
        public const string TauWillowbrookVillageId = "tauWillowbrookVillage", TauCloverMeadowsId = "tauCloverMeadows", TauAncientRootShrineId = "tauAncientRootShrine";
        public const string AurelithCapitalId = "aurelithCapital"; // the capital: a safe town, no monsters, no boss
        public const string BramblewoodForestId = "bramblewoodForest", RootburrowId = "rootburrow", Rootburrow2Id = "rootburrow2", Rootburrow3Id = "rootburrow3", ThornheartChamberId = "thornheartChamber";
        static readonly Vector2Int BramblewoodForestBossTile = new Vector2Int(24, 18), ThornheartChamberBossTile = new Vector2Int(12, 5), RootburrowBossTile = new Vector2Int(38, 21);
        const float EntranceClearance = 80f; // units; just over the default aggro range, so nothing wakes up as the hero walks in
        static readonly Vector2Int FrostfangDenBossTile = new Vector2Int(26, 11), SunkenReliquaryBossTile = new Vector2Int(45, 12);

        /// <summary>Tile rects are wide on purpose: TryZoneSpot skips solid tiles. Scarabs in the first field and the south of the middle one, raiders north of it, wisps in the last field.</summary>
        static readonly FrostHollowMap.Zone[] AmberDunes =
        {
            new FrostHollowMap.Zone("duneScarab", 5, 3, 8, 7, 11, 8000f),
            new FrostHollowMap.Zone("duneScarab", 3, 16, 16, 6, 5, 9000f),
            new FrostHollowMap.Zone("sandRaider", 4, 16, 2, 6, 10, 10000f),
            new FrostHollowMap.Zone("sandRaider", 2, 28, 2, 5, 6, 10000f),
            new FrostHollowMap.Zone("amberWisp", 4, 28, 8, 5, 8, 11000f),
            new FrostHollowMap.Zone("amberWisp", 2, 27, 18, 6, 3, 11000f),
        };

        /// <summary>Public-dungeon rules until instances exist (design answer 13/11/2026): dungeon guards come back after 25 s (fields: 6-11 s), a dungeon's end boss after 5 min online
        /// (field bosses: BossRespawnTimer.DefaultRespawnMs, 30 min). Elites (90 s) are not in the game yet.</summary>
        // The zone tables below write 25000f as a literal: the map tests and Tools/ read the rects with a regex.
        public const float DungeonRespawnMs = 25000f, DungeonBossRespawnMs = 5f * 60f * 1000f;

        /// <summary>How long after its death the map's boss returns online.</summary>
        /// <summary>Temporary (user 15/12/2026: "tạm thời cứ để boss luôn luôn hs binh thuong di"): the Sweet Citadel boss comes back like a normal
        /// monster (DungeonRespawnMs), offline too, and a save's kill never keeps it away.</summary>
        public static bool BossAlwaysRespawns(string mapId) { return mapId == SweetCitadel1Id || mapId == SweetCitadel2Id; }
        public static float BossRespawnMs(string mapId) { return BossAlwaysRespawns(mapId) ? DungeonRespawnMs : mapId == FrostfangDenId || mapId == ThornheartChamberId || mapId == Rootburrow3Id || mapId == TauAncientRootShrineId || mapId == HallOfJudgementId || mapId == CelestialArcheryGroundsId || mapId == LunarReefTempleId ? DungeonBossRespawnMs : BossRespawnTimer.DefaultRespawnMs; }

        /// <summary>A few guards on the way to the boss: Lv16 goblins in the north cave, Lv18 wolves in the south cave (World Map 2.0 step 1, 13/11/2026 moved both from Lv2 to fill the Lv16-20
        /// band; Glacier Warden stays Lv20). The arena itself only holds the boss.</summary>
        static readonly FrostHollowMap.Zone[] FrostfangDen =
        {
            new FrostHollowMap.Zone("iceGoblin", 4, 8, 3, 10, 6, 25000f),
            new FrostHollowMap.Zone("spectralWolf", 3, 4, 12, 11, 6, 25000f),
        };

        /// <summary>Spread along the path: slimes in the south field, toads in the middle one, stalkers on its far side and in the north field.</summary>
        static readonly FrostHollowMap.Zone[] EmberfenMarsh =
        {
            new FrostHollowMap.Zone("bogSlime", 4, 2, 16, 15, 4, 8000f),
            new FrostHollowMap.Zone("bogSlime", 3, 23, 16, 10, 4, 8000f),
            new FrostHollowMap.Zone("mireToad", 4, 2, 8, 9, 4, 10000f),
            new FrostHollowMap.Zone("mireToad", 3, 15, 8, 7, 4, 10000f),
            new FrostHollowMap.Zone("marshStalker", 3, 25, 8, 8, 2, 11000f),
            new FrostHollowMap.Zone("marshStalker", 3, 14, 1, 16, 4, 11000f),
        };

        /// <summary>Wisps in every room along the causeway; the arena itself only holds the boss.</summary>
        static readonly FrostHollowMap.Zone[] SunkenReliquary =
        {
            new FrostHollowMap.Zone("ruinWisp", 3, 4, 2, 9, 7, 11000f),
            new FrostHollowMap.Zone("ruinWisp", 3, 18, 2, 8, 6, 11000f),
            new FrostHollowMap.Zone("ruinWisp", 2, 30, 2, 4, 3, 11000f),
            new FrostHollowMap.Zone("ruinWisp", 4, 4, 13, 17, 6, 11000f),
        };

        /// <summary>
        /// The 72x48 meadow hunting field, 70 monsters in 11 clusters (plan layout/willowbrook-72x48-clusters.json, adjusted to the painting), the level climbing with the walking distance from the west gate:
        /// meadowSlime next to the gate, hornRabbit across the first stream, in the north-west and the east meadow, thornBoar in the middle and the far east (World Map 2.1, 13/11/2026: the band is
        /// Lv1-5; meadowMantis and brambleTreant, which used to hold the three far clusters, now live in Bramblewood Forest). Respawn 6-10 s (slower far from the gate). Rects are wide on purpose
        /// (TryZoneSpot skips solid tiles; each holds at least 4x its count of free tiles). 21/11/2026 (2.5D forest): the big rects inset by 1 tile a side so the forest belts close in round each camp. The west gate and start tile stay clear (NearEntrance).
        /// </summary>
        static readonly FrostHollowMap.Zone[] WillowbrookMeadows =
        {
            new FrostHollowMap.Zone("meadowSlime", 6, 5, 14, 7, 5, 6000f),     // 1  north of the gate, old section
            new FrostHollowMap.Zone("meadowSlime", 6, 13, 27, 10, 5, 6500f),   // 2  south-west meadow
            new FrostHollowMap.Zone("hornRabbit", 5, 25, 15, 8, 6, 7000f),     // 3  across the stream, old section
            new FrostHollowMap.Zone("hornRabbit", 6, 5, 3, 10, 6, 7500f),      // 4  north-west plain
            new FrostHollowMap.Zone("hornRabbit", 5, 28, 3, 7, 6, 6000f),      // 5  north, east of the stream
            new FrostHollowMap.Zone("thornBoar", 7, 41, 5, 10, 5, 8000f),      // 6  middle north
            new FrostHollowMap.Zone("thornBoar", 6, 40, 14, 12, 6, 8500f),     // 7  middle, north of the road
            new FrostHollowMap.Zone("thornBoar", 6, 46, 31, 7, 5, 9000f),      // 8  above the pond
            // World Map 2.1 (13/11/2026): mantis and treant moved to Bramblewood Forest, so Willowbrook is Lv1-5 only; the three far clusters keep their counts (70 in all).
            new FrostHollowMap.Zone("thornBoar", 8, 58, 4, 9, 6, 9500f),      // 9  ruins, north-east
            new FrostHollowMap.Zone("hornRabbit", 8, 58, 16, 9, 6, 9000f),    // A  east meadow
            new FrostHollowMap.Zone("thornBoar", 7, 61, 31, 8, 7, 10000f),    // B  south-east
        };

        /// <summary>
        /// Bramblewood Forest (Lv6-10, World Map 2.1): 30 monsters in its three clearings, the level climbing with the walk from the top road (Willowbrook): north-west mantis Lv6 + wolves Lv7,
        /// north-east (over the bridge) wolves Lv7 + treants Lv8, the big south clearing treants Lv8 + sprites Lv9 around Thornfang Alpha (map boss, BossFor). Respawn 6-9 s. Every rect is all
        /// open ground (at least 3x its monsters) and 5+ tiles from the top road, the cave mouth and the start tile.
        /// </summary>
        static readonly FrostHollowMap.Zone[] BramblewoodForest =
        {
            new FrostHollowMap.Zone("meadowMantis", 5, 7, 4, 6, 5, 6000f),     // 1  north-west clearing
            new FrostHollowMap.Zone("forestWolf", 5, 7, 4, 6, 5, 6500f),
            new FrostHollowMap.Zone("forestWolf", 4, 24, 6, 9, 6, 7000f),      // 2  north-east clearing
            new FrostHollowMap.Zone("brambleTreant", 6, 24, 6, 9, 6, 8000f),
            new FrostHollowMap.Zone("brambleTreant", 4, 16, 16, 11, 5, 8500f), // 3  south clearing (boss at 24,18)
            new FrostHollowMap.Zone("thornSprite", 6, 16, 16, 11, 5, 9000f),
        };

        /// <summary>
        /// Rootburrow V4 (21/11/2026, three 72 x 48 floors, RootburrowFloorMap), every cave its own camp, the level climbing with the depth; dungeon respawn
        /// (DungeonRespawnMs, no instances yet). 1F Lv6-8: mantises in the Entrance Grotto, mantises + wolves in the Crystal Burrow, wolves in the Rootstone Den,
        /// wolves + treants in the Violet Nest, treants in the Deep Passage. 2F Lv9-11: sprites, cave mantises, the Crystal Camp, gloom wolves. 3F Lv12-13:
        /// crystal sprites and hollow treants; the Ambercap Warden's chamber holds only the map boss (Lv14, BossFor) and the Wanted arena only the event boss.
        /// </summary>
        static readonly FrostHollowMap.Zone[] Rootburrow =
        {
            new FrostHollowMap.Zone("meadowMantis", 4, 59, 18, 5, 10, 25000f),   // 1  Entrance Grotto
            new FrostHollowMap.Zone("meadowMantis", 3, 50, 15, 7, 11, 25000f),   // 2  Crystal Burrow
            new FrostHollowMap.Zone("forestWolf", 3, 50, 15, 7, 11, 25000f),
            new FrostHollowMap.Zone("forestWolf", 5, 39, 30, 9, 9, 25000f),      // 3  Rootstone Den
            new FrostHollowMap.Zone("forestWolf", 3, 29, 19, 9, 13, 25000f),     // 4  Violet Nest
            new FrostHollowMap.Zone("brambleTreant", 3, 29, 19, 9, 13, 25000f),
            new FrostHollowMap.Zone("brambleTreant", 4, 18, 14, 9, 9, 25000f),   // 5  Deep Passage
        };

        static readonly FrostHollowMap.Zone[] Rootburrow2 =
        {
            new FrostHollowMap.Zone("thornSprite", 4, 59, 17, 7, 11, 25000f),    // 1  Fallen Vault
            new FrostHollowMap.Zone("thornSprite", 3, 49, 20, 7, 11, 25000f),    // 2  Amethyst Hollow
            new FrostHollowMap.Zone("caveMantis", 3, 49, 20, 7, 11, 25000f),
            new FrostHollowMap.Zone("caveMantis", 4, 40, 20, 7, 13, 25000f),     // 3  Crystal Camp
            new FrostHollowMap.Zone("gloomWolf", 3, 40, 20, 7, 13, 25000f),
            new FrostHollowMap.Zone("gloomWolf", 5, 30, 20, 7, 11, 25000f),      // 4  Rune Chamber
            new FrostHollowMap.Zone("gloomWolf", 5, 21, 20, 7, 11, 25000f),      // 5  Echo Nest
            new FrostHollowMap.Zone("gloomWolf", 3, 12, 16, 7, 11, 25000f),      // 6  Hidden Vault
        };

        static readonly FrostHollowMap.Zone[] Rootburrow3 =
        {
            new FrostHollowMap.Zone("crystalSprite", 5, 58, 18, 7, 11, 25000f),  // 1  Crystal Approach
            new FrostHollowMap.Zone("hollowTreant", 3, 50, 20, 7, 11, 25000f),   // 2  Rune Guard Camp
            new FrostHollowMap.Zone("crystalSprite", 2, 50, 20, 7, 11, 25000f),
            new FrostHollowMap.Zone("crystalSprite", 3, 45, 16, 3, 16, 25000f),  // 3  tunnel to the boss
            new FrostHollowMap.Zone("hollowTreant", 3, 27, 34, 7, 7, 25000f),    // 4  Forgotten Alcove
        };

        public const string SunbreakFoothillsId = "sunbreakFoothills";
        static readonly Vector2Int SunbreakFoothillsBossTile = new Vector2Int(38, 4);

        /// <summary>
        /// Sunbreak Foothills (48x32, Lv16-20): 50 monsters in 8 rects over its fields, the level climbing with the walk from the south road (Frost Hollow): ibex Lv16 in the two southern fields,
        /// lizards Lv17 west of the stream and in the south of the central field (over either bridge), harpies Lv18 in its north and in the north-west field, guardians Lv20 in the east field
        /// on the way to Sunspire. Ridgehorn Behemoth (map boss, BossFor) stands alone on the north-east plateau. Respawn 7-10 s. Every rect holds at least 4x its count in free tiles and is
        /// 5+ tiles from the three arrival tiles and their portals; no prop stands inside one (Tools/preview-sunbreak-foothills-composite.py checks all of it).
        /// </summary>
        static readonly FrostHollowMap.Zone[] SunbreakFoothills =
        {
            new FrostHollowMap.Zone("highlandIbex", 8, 4, 20, 11, 6, 7000f),       // 1  south-west field (snow side)
            new FrostHollowMap.Zone("highlandIbex", 5, 27, 24, 6, 5, 7000f),       // 2  south field, between the road and the stream
            new FrostHollowMap.Zone("dustscaleLizard", 5, 4, 11, 7, 4, 8000f),     // 3  field west of the stream
            new FrostHollowMap.Zone("dustscaleLizard", 7, 18, 13, 8, 5, 8000f),    // 4  central field, south half
            new FrostHollowMap.Zone("cliffHarpy", 5, 26, 10, 6, 4, 9000f),         // 5  central field, north-east
            new FrostHollowMap.Zone("cliffHarpy", 8, 10, 4, 9, 5, 9000f),          // 6  north-west field
            new FrostHollowMap.Zone("stonebackGuardian", 6, 32, 19, 6, 5, 10000f), // 7  east field, west half
            new FrostHollowMap.Zone("stonebackGuardian", 6, 38, 20, 6, 5, 10000f), // 8  east field, east half
        };

        public const string ScorpionGorgeId = "scorpionGorge";
        static readonly Vector2Int ScorpionGorgeBossTile = new Vector2Int(38, 25);

        /// <summary>
        /// Scorpion Gorge (48x32, Lv26-30): 50 monsters in 8 rects over its fields, the level climbing with the walk from the west gate (Amber Dunes): giant scorpions Lv26 in the two fields
        /// either side of the gate buffer, sand wraiths Lv27 past the dry riverbed (one north of it, one south towards the second bridge), rock basilisks Lv28 in the big north-east field and
        /// the strip south of it, dune golems Lv29 flanking the boss approach. Dune Devourer (map boss, BossFor) sits alone in the sand-swirl pit. Respawn 7-10 s. Every rect holds at least 4x
        /// its count in free tiles and is 5+ tiles from the west arrival tile and its portals; no prop stands inside one (Tools/preview-scorpion-gorge-composite.py checks all of it).
        /// </summary>
        static readonly FrostHollowMap.Zone[] ScorpionGorge =
        {
            new FrostHollowMap.Zone("giantScorpion", 7, 1, 1, 7, 9, 7000f),       // 1  north-west field, west of the gate buffer
            new FrostHollowMap.Zone("giantScorpion", 6, 1, 20, 9, 8, 7000f),      // 2  south-west field, below the gate buffer
            new FrostHollowMap.Zone("sandWraith", 6, 16, 1, 7, 10, 8000f),        // 3  field east of the dry riverbed, below the temple
            new FrostHollowMap.Zone("sandWraith", 6, 19, 16, 8, 5, 8000f),        // 4  south-central field, above the second bridge
            new FrostHollowMap.Zone("rockBasilisk", 7, 28, 1, 15, 10, 9000f),     // 5  north-east field
            new FrostHollowMap.Zone("rockBasilisk", 6, 30, 11, 13, 3, 9000f),     // 6  strip south of the north-east field
            new FrostHollowMap.Zone("duneGolem", 6, 27, 14, 7, 5, 10000f),        // 7  boss approach, west side
            new FrostHollowMap.Zone("duneGolem", 6, 36, 15, 7, 5, 10000f),        // 8  boss approach, east side
        };

        static readonly FrostHollowMap.Zone[] NoZones = new FrostHollowMap.Zone[0];

        /// <summary>
        /// Frost Hollow's 66 monsters outside the original 36x24 section, in 12 clusters on the painted 72x48 rows (plan layout/frost-hollow-72x48-clusters.md, rects fitted to the walkable tiles).
        /// FrostHollowMap.Zones stays the five old ones (the bots and the bench use them directly); ZonesFor("frostHollow") is both. World Map 2.0 step 1 (13/11/2026) moved Frost Hollow to a Lv11-15
        /// band: Lv11 frost slime in the old valley and the south-west, Lv12 snow foxes / imps, Lv13 bears, Lv13 wraiths, Lv14 yetis and Lv15 golems by the ice cave and on the watchtower plateau
        /// (stairs at (49-50,5-6) stay free). Zone 2 (south-west plaza) is ice goblin, which moved to Frostfang Den's Lv16 band instead (shared MonsterDef, so this pocket is a level spike by design
        /// for now; same for the old valley's ice goblin / spectral wolf, FrostHollowMap.Zones). Respawn 7-10.5 s. Every rect is at least 5 tiles from the start, the gate and the cave.
        /// </summary>
        public static readonly FrostHollowMap.Zone[] FrostHollowOuter =
        {
            new FrostHollowMap.Zone("frostSlime", 6, 2, 27, 10, 5, 7000f),       // 1  south of the village gate
            new FrostHollowMap.Zone("iceGoblin", 6, 3, 37, 12, 6, 8000f),        // 2  south-west plaza
            new FrostHollowMap.Zone("snowFox", 6, 26, 28, 10, 6, 7500f),         // 3  south bank, east of the river (bridge 2)
            new FrostHollowMap.Zone("snowFox", 5, 38, 8, 10, 7, 7500f),          // 4  north-middle field, east of the old valley
            new FrostHollowMap.Zone("iceImp", 6, 40, 19, 12, 5, 9000f),          // 5  north shore of the lake
            new FrostHollowMap.Zone("frostBear", 5, 48, 8, 9, 5, 9500f),         // 6  north field, under the plateau
            new FrostHollowMap.Zone("iceWraith", 6, 57, 7, 9, 7, 9500f),         // 7  north-east field
            new FrostHollowMap.Zone("frostbiteYeti", 6, 40, 37, 14, 6, 10000f),  // 8  south of the lake
            new FrostHollowMap.Zone("crystalGolem", 5, 56, 15, 6, 9, 10500f),    // 9  approach to the ice cave
            new FrostHollowMap.Zone("frostbiteYeti", 5, 58, 38, 10, 6, 10000f),  // A  south-east corner
            new FrostHollowMap.Zone("crystalGolem", 5, 43, 1, 13, 3, 10500f),    // B  watchtower plateau (stairs below at 49-50,5-6)
            new FrostHollowMap.Zone("frostBear", 5, 25, 38, 10, 6, 9500f),       // C  south-middle, west of the lake
        };

        static readonly FrostHollowMap.Zone[] FrostHollowAll = Join(FrostHollowMap.Zones, FrostHollowOuter);

        static FrostHollowMap.Zone[] Join(FrostHollowMap.Zone[] a, FrostHollowMap.Zone[] b)
        {
            var all = new FrostHollowMap.Zone[a.Length + b.Length];
            a.CopyTo(all, 0); b.CopyTo(all, a.Length);
            return all;
        }

        /// <summary>
        /// Taurus V4 Clover Meadows, the 10 camps of BIBLE part1 V.3 (68 monsters, no boss among them), the level climbing from the gate in the south to the Ancient Roots in the north (rects: Tools/build-tau-greybox-rows.py
        /// checks them against the rows: all open ground, off the road by at least the aggro range, 5+ tiles from the gate, twice as many free tiles as monsters, buffer by level step). C01 Cloverfield A: 9 Slimes that only fight
        /// back (passive); C02 Cloverfield B 7 Slimes; C03 Rabbit Hills 8 Horn Rabbits; C04 Brookside 4 Reed Frogs + 2 Slimes (one rect, two entries); C05 Mushroom Grove 8 Moss Mushrooms; C06 / C07 Bramble Thicket A / B (8 Boars;
        /// 3 Boars + 3 Mantises); C08 Elderwood Edge 3 Mantises + 3 Rootlings; C09 / C10 Ancient Roots A / B (5 Thorn Sprites, 5 Ancient Barklings). Respawn per BIBLE: 12 / 12 / 16 / 18 / 20 / 24 / 25 / 26 / 28 / 30 s.
        /// Leash is per species (MonsterDef: 4.5 / 5.5 / 6.5 tiles). The Brambleback Nest (boss) is in the north-west corner, no common monster inside.
        /// </summary>
        public static readonly FrostHollowMap.Zone[] TauCloverMeadows =
        {
            new FrostHollowMap.Zone("tauCloverSlime", 9, 52, 49, 7, 5, 12000f, true),  // C01
            new FrostHollowMap.Zone("tauCloverSlime", 7, 32, 53, 7, 5, 12000f),        // C02
            new FrostHollowMap.Zone("tauHornRabbit", 8, 13, 43, 8, 6, 16000f),         // C03 Rabbit Hills
            new FrostHollowMap.Zone("tauReedFrog", 4, 72, 43, 7, 6, 18000f),           // C04 Brookside (frogs + slimes share the rect)
            new FrostHollowMap.Zone("tauCloverSlime", 2, 72, 43, 7, 6, 18000f),
            new FrostHollowMap.Zone("tauMossMushroom", 8, 22, 29, 7, 4, 20000f),       // C05 Mushroom Grove
            new FrostHollowMap.Zone("tauBrambleBoar", 8, 7, 19, 7, 5, 24000f),        // C06 Bramble Thicket A
            new FrostHollowMap.Zone("tauBrambleBoar", 3, 73, 29, 7, 5, 25000f),          // C07 Bramble Thicket B
            new FrostHollowMap.Zone("tauLeafMantis", 3, 73, 29, 7, 5, 25000f),
            new FrostHollowMap.Zone("tauLeafMantis", 3, 34, 10, 6, 5, 26000f),           // C08 Elderwood Edge
            new FrostHollowMap.Zone("tauRootling", 3, 34, 10, 6, 5, 26000f),
            new FrostHollowMap.Zone("tauThornSprite", 5, 83, 3, 5, 5, 28000f),          // C09 Ancient Roots A
            new FrostHollowMap.Zone("tauAncientBarkling", 5, 64, 5, 6, 6, 30000f),      // C10 Ancient Roots B
        };

        /// <summary>Brambleback Nest, the Matriarch's home: the middle of the 12 x 10 clearing in the north-west corner (Tools/build-tau-greybox-rows.py NEST).</summary>
        static readonly Vector2Int TauBramblebackNestTile = new Vector2Int(8, 5);

        /// <summary>
        /// Taurus V4 Ancient Root Shrine, 18 common monsters (BIBLE part2 II.1: Area 01 Rootling x3 + Ancient Barkling x3; Area 02 Amber Sporeling x4 + Thorn Sprite x3 + Rune Bark Guardian x2; the antechamber of Area 03
        /// Rune Bark Guardian x3) + the Elder Root Guardian (BossFor). A public map, no instances: guards come back after 2 minutes (the plan's slow respawn), the boss after DungeonBossRespawnMs. Rects are checked against
        /// the rows by Tools/build-tau-ancient-root-shrine-rows.py (open ground, twice as many tiles as monsters, 5+ tiles from the entrance).
        /// </summary>
        public static readonly FrostHollowMap.Zone[] TauAncientRootShrine =
        {
            new FrostHollowMap.Zone("tauRootling", 3, 11, 43, 6, 14, 120000f),             // Area 01 Tangled Root Passage
            new FrostHollowMap.Zone("tauAncientBarkling", 3, 18, 45, 7, 12, 120000f),
            new FrostHollowMap.Zone("tauAmberSporeling", 4, 46, 38, 10, 8, 120000f),       // Area 02 Amber Memory Hall
            new FrostHollowMap.Zone("tauThornSprite", 3, 34, 50, 9, 7, 120000f),
            new FrostHollowMap.Zone("tauRuneBarkGuardian", 2, 46, 51, 10, 8, 120000f),
            new FrostHollowMap.Zone("tauRuneBarkGuardian", 3, 68, 34, 14, 4, 120000f),     // the antechamber in front of the sanctuary
        };

        /// <summary>The Elder Root Guardian's home: north half of the sanctuary ellipse (Tools/build-tau-ancient-root-shrine-rows.py BOSS); heroes come in from the south.</summary>
        static readonly Vector2Int TauElderRootGuardianTile = new Vector2Int(75, 10);

        public const string ClockworkOutskirtsId = "clockworkOutskirts";

        /// <summary>
        /// Libra Clockwork Outskirts (72x48, Lv 43-50, 05/12/2026; camps after ChatGPT's design docs/reference/world-design/clockwork-outskirts/): 54 monsters in 10 rects, the level climbing with
        /// the walk from the Aurelith gate in the middle of the south wall: Gear Rats Lv44 in Copperfield Yard (the south-west meadow, three rects), Rogue Automatons Lv46 along the Broken
        /// Aqueduct (east meadow below the canal, the strip in front of the second bridge) and on the open middle tier west of the road terrace, Clockwork Soldiers Lv48 on the Gearworks tiers (middle
        /// tier and plateau, NW) and round the Grand Clock Basin (eastern tier, the lawn under the plaza stairs). The Clockwork Juggernaut (field boss, BossFor) stands alone on the clock face.
        /// Every rect is all open ground (Tools/clockwork_outskirts_rows.py rows), twice as many tiles as monsters or more, 16+ tiles from the gate (ClockworkOutskirtsCampsTests).
        /// </summary>
        public static readonly FrostHollowMap.Zone[] ClockworkOutskirts =
        {
            new FrostHollowMap.Zone("libGearRat", 6, 14, 32, 9, 5, 9000f),             // Copperfield Yard, west of the gate road
            new FrostHollowMap.Zone("libGearRat", 6, 10, 28, 10, 4, 9000f),            // Copperfield Yard, north part
            new FrostHollowMap.Zone("libGearRat", 5, 2, 25, 11, 3, 9000f),             // Copperfield Yard, west ledge
            new FrostHollowMap.Zone("libRogueAutomaton", 6, 47, 34, 9, 5, 10000f),     // Broken Aqueduct, east meadow
            new FrostHollowMap.Zone("libRogueAutomaton", 5, 44, 30, 9, 2, 10000f),     // Broken Aqueduct, before the second bridge
            new FrostHollowMap.Zone("libRogueAutomaton", 5, 13, 18, 9, 3, 10000f),     // open middle tier south of the Gearworks soldiers (ChatGPT review: off the road terrace and its stairs)
            new FrostHollowMap.Zone("libClockworkSoldier", 6, 5, 13, 13, 3, 12000f),   // Gearworks Passage, middle tier
            new FrostHollowMap.Zone("libClockworkSoldier", 5, 17, 7, 10, 2, 12000f),   // Gearworks Passage, plateau road (east of the Hall of Judgement arch: 5+ tiles from its portal / arrival)
            new FrostHollowMap.Zone("libClockworkSoldier", 4, 41, 11, 5, 2, 12000f),   // Grand Clock Basin, eastern tier (clear of the plaza stair x 46-48)
            new FrostHollowMap.Zone("libClockworkSoldier", 6, 50, 14, 13, 2, 12000f),  // Grand Clock Basin, lawn under the plaza stairs (clear of the stair down to the first bridge)
        };

        /// <summary>The Clockwork Juggernaut's post: on the clock face of the Grand Clock plaza (NE), two tiles south of the raised hand axis (ChatGPT review: the axis would overlap the boss).</summary>
        static readonly Vector2Int ClockworkJuggernautTile = new Vector2Int(59, 8);

        public const string HallOfJudgementId = "hallOfJudgement";

        /// <summary>
        /// Libra Hall of Judgement (72x48 dungeon behind Clockwork Outskirts' NW arch, 05/12/2026; camps after ChatGPT's design docs/reference/world-design/hall-of-judgement/): 16 guards in
        /// 7 rects, the level climbing with the walk from the arch gate: Oathbreaker Knights Lv47 in the Fallen Vestibule (east half) and the west end of the Chamber of Balance, Veilbound
        /// Justicars Lv48 in the Chamber's east half and at the west end of the Tribunal Court, Gravestone Executioners Lv49 on the Tribunal Court (east) and in the south-east courtyard
        /// below its arcade. The Shattered Passage has no camp (ChatGPT: big monsters would block the 5-tile route). The Aegis Arbiter (BossFor) stands alone in the Hall of Final Verdict.
        /// Every rect is all open ground (Tools/hall_of_judgement_rows.py rows), twice as many tiles as monsters or more, 5+ tiles from the gate / arrival (HallOfJudgementMapTests).
        /// </summary>
        public static readonly FrostHollowMap.Zone[] HallOfJudgement =
        {
            new FrostHollowMap.Zone("libOathbreakerKnight", 3, 19, 32, 4, 2, 20000f),        // Fallen Vestibule, east end (8 tiles from the arrival: not on top of a hero coming in)
            new FrostHollowMap.Zone("libOathbreakerKnight", 3, 9, 16, 6, 3, 20000f),         // Chamber of Balance, west end (top of the vestibule stair)
            new FrostHollowMap.Zone("libVeilboundJusticar", 3, 18, 16, 7, 3, 20000f),        // Chamber of Balance, east half (in front of the two Libra statues)
            new FrostHollowMap.Zone("libVeilboundJusticar", 3, 45, 23, 6, 3, 20000f),        // Tribunal Court, west end (top of the passage stair)
            new FrostHollowMap.Zone("libGravestoneExecutioner", 2, 61, 23, 6, 3, 25000f),    // Tribunal Court, east of the boss stair (2+ tiles off its foot, ChatGPT review)
            new FrostHollowMap.Zone("libGravestoneExecutioner", 2, 57, 37, 5, 2, 25000f),    // south-east courtyard below the arcade (down the walkway on the arches)
        };

        /// <summary>The Aegis Arbiter's post: the middle of the Hall of Final Verdict, a few tiles south of the giant Libra statue (its rectangle of open floor, rows 9-14).</summary>
        static readonly Vector2Int AegisArbiterTile = new Vector2Int(55, 11);

        public const string GalecrestFrontierId = "galecrestFrontier";

        /// <summary>
        /// Sagittarius Galecrest Frontier (72x48, Lv 51-56, 05/12/2026; camps after ChatGPT's design docs/reference/world-design/galecrest-frontier/, fitted to the painted rows): 40 monsters in
        /// 9 rects, the level climbing with the walk from the west gate (Clockwork's trade road): Galefang Ravagers Lv51 on the Windward Meadow (SW low tier, both sides of the trade road and
        /// the south meadow), Windveil Huntresses Lv53 on Broken Spear Canyon (the middle tier west of the chasm, the north plateau up the NW stair, the lawn east of the north rope bridge),
        /// Skyhorn Colossi Lv55 on Stormwatch Ridge (under the plaza stair, the east ridge, the south-east meadow past the banner bridge). The Tempest Chieftain (field boss, BossFor) stands
        /// alone on the Crown of the Gale. Every rect is all open ground (Tools/galecrest_frontier_rows.py rows), twice as many tiles as monsters or more, 5+ tiles from the gate / arrival
        /// and 7+ from the boss post (GalecrestFrontierMapTests).
        /// </summary>
        public static readonly FrostHollowMap.Zone[] GalecrestFrontier =
        {
            new FrostHollowMap.Zone("sagGalefangRavager", 5, 15, 28, 6, 6, 12000f),     // Windward Meadow, north of the trade road (east of the gate posts)
            new FrostHollowMap.Zone("sagGalefangRavager", 5, 14, 39, 10, 6, 12000f),    // Windward Meadow, south meadow
            new FrostHollowMap.Zone("sagGalefangRavager", 4, 27, 35, 13, 4, 12000f),    // Windward Meadow, east end below the centre stair
            new FrostHollowMap.Zone("sagWindveilHuntress", 5, 19, 17, 8, 6, 13000f),    // Broken Spear Canyon, middle tier (top of the west stair)
            new FrostHollowMap.Zone("sagWindveilHuntress", 5, 12, 6, 12, 5, 13000f),    // Broken Spear Canyon, north plateau (up the NW stair)
            new FrostHollowMap.Zone("sagWindveilHuntress", 4, 43, 17, 11, 3, 13000f),   // the lawn east of the north rope bridge
            new FrostHollowMap.Zone("sagSkyhornColossus", 4, 54, 15, 9, 4, 15000f),     // Stormwatch Ridge, lawn under the Crown of the Gale stair
            new FrostHollowMap.Zone("sagSkyhornColossus", 4, 62, 29, 6, 6, 15000f),     // Stormwatch Ridge, east meadow
            new FrostHollowMap.Zone("sagSkyhornColossus", 4, 42, 41, 12, 3, 15000f),    // the south-east meadow past the banner bridge
        };

        /// <summary>The Tempest Chieftain's post: the middle of the Crown of the Gale's compass ring (NE), two tiles above its south stair.</summary>
        static readonly Vector2Int TempestChieftainTile = new Vector2Int(59, 7);

        public const string CelestialArcheryGroundsId = "celestialArcheryGrounds";

        /// <summary>
        /// Sagittarius Celestial Archery Grounds (72x48 dungeon behind Galecrest's east gate, Lv 54-56 + boss Lv 57, 05/12/2026; camps after ChatGPT's design
        /// docs/reference/world-design/celestial-archery-grounds/, fitted to the painted rows): the level climbs with the walk east along the flat circuit: Ivory Halberd Sentinels Lv54
        /// on the reception court and the west end of the arrow corridor, Astral Quillkeepers Lv55 in the north and south shooting ranges, Zephyr Bastions Lv56 on the wind trial court.
        /// Asterion (BossFor) stands alone in the boss court. Every rect is all open ground (Tools/celestial_archery_grounds_rows.py rows), twice as many tiles as monsters or more,
        /// 5+ tiles from the gate / arrival and 7+ from the boss post (CelestialArcheryGroundsMapTests).
        /// </summary>
        public static readonly FrostHollowMap.Zone[] CelestialArcheryGrounds =
        {
            new FrostHollowMap.Zone("sagIvoryHalberdSentinel", 4, 16, 22, 6, 4, 20000f),   // arrow corridor, west end (east of the reception court, 6 tiles from the arrival)
            new FrostHollowMap.Zone("sagIvoryHalberdSentinel", 4, 26, 22, 12, 4, 20000f),  // arrow corridor, middle (between the two ranges)
            new FrostHollowMap.Zone("sagIvoryHalberdSentinel", 3, 22, 10, 3, 4, 20000f),   // north loop, where it turns into the north range
            new FrostHollowMap.Zone("sagAstralQuillkeeper", 5, 26, 9, 13, 6, 20000f),      // north shooting range lanes
            new FrostHollowMap.Zone("sagAstralQuillkeeper", 5, 26, 33, 13, 5, 20000f),     // south shooting range lanes
            new FrostHollowMap.Zone("sagZephyrBastion", 3, 46, 16, 7, 6, 25000f),          // wind trial court, north half
            new FrostHollowMap.Zone("sagZephyrBastion", 3, 46, 27, 7, 5, 25000f),          // wind trial court, south half
        };

        /// <summary>Asterion's post: the middle of the rectangular boss court on the east edge.</summary>
        static readonly Vector2Int AsterionTile = new Vector2Int(62, 23);

        public const string LunarReefTempleId = "lunarReefTemple";
        public const string NacreveilPalaceId = "nacreveilPalace"; // Cancer mermaid palace village on the sea floor (05/12/2026): a safe town, no monsters, no boss

        /// <summary>
        /// Cancer Lunar Reef Temple (72x48 sea-floor dungeon, Lv 24-26 + boss Lv 27, 05/12/2026; camps after ChatGPT's design docs/reference/world-design/lunar-reef-temple/,
        /// fitted to the painted rows): the level climbs with the walk: Pearl Guardians Lv24 on the Pearl Reef shelf north of the shell gate, Moon Eels Lv25 in the Tidal Chamber ruins
        /// (north-west), Coralback Lobsters Lv26 on the Moonlit Trench shelf (south-middle). Mooncarapace (BossFor) alone in the Lunar Sanctum court. Every rect is open ground, twice as
        /// many tiles as monsters or more, 5+ tiles from the arrival and 7+ from the boss post (LunarReefTempleMapTests).
        /// </summary>
        public static readonly FrostHollowMap.Zone[] LunarReefTemple =
        {
            new FrostHollowMap.Zone("canPearlGuardian", 4, 6, 22, 6, 4, 25000f),     // Pearl Reef, west half (by the giant clam)
            new FrostHollowMap.Zone("canPearlGuardian", 3, 14, 23, 4, 4, 25000f),    // Pearl Reef, east half
            new FrostHollowMap.Zone("canMoonEel", 4, 14, 7, 6, 5, 25000f),           // Tidal Chamber, west ruins
            new FrostHollowMap.Zone("canMoonEel", 3, 20, 8, 6, 4, 25000f),           // Tidal Chamber, east ruins
            new FrostHollowMap.Zone("canCoralbackLobster", 3, 29, 26, 7, 7, 30000f), // Moonlit Trench, west
            new FrostHollowMap.Zone("canCoralbackLobster", 3, 38, 29, 6, 6, 30000f), // Moonlit Trench, east
        };

        /// <summary>Mooncarapace's post: the middle of the Lunar Sanctum boss court on the east ledge.</summary>
        static readonly Vector2Int MooncarapaceTile = new Vector2Int(59, 22);

        public const string SolaraOasisId = "solaraOasis"; // Leo trade city (07/12/2026): a safe town, no monsters, no boss
        public const string AetherhavenId = "aetherhaven"; // Aquarius cloud city with the airship dock (07/12/2026): a safe town, no monsters, no boss
        public const string NamelessSanctuaryId = "namelessSanctuary"; // XIII Ophiuchus endgame town (06/12/2026): a safe town, no monsters, no boss
        public const string RuinsOfTheFirstWorldId = "ruinsOfTheFirstWorld";
        public const string NullstarWastesId = "nullstarWastes";
        public const string SunshoreBeach1Id = "sunshoreBeach1"; // Sunshore Beach 1 — Shipwreck Coast (12/12/2026, split 13/12/2026: master x 0-89), Lv18-21
        public const string SunshoreBeach2Id = "sunshoreBeach2"; // Sunshore Beach 2 — Suncrest Ruins (west extension x 0-53 + master x 90-143 at x - 36), Lv21-24 + field boss Lv26

        /// <summary>
        /// Sunshore Beach camps (beach set MonsterDef.Sun*, lineup docs/reference/art-direction/beach-tone/sunshore-beach/sunshore-monsters-final-chatgpt.png),
        /// split 13/12/2026 into two maps joined by an edge portal (SunshoreBeachMap: Beach 1 right edge rows 73-77 = Beach 2 left edge). Beach 1 (ChatGPT in-game
        /// review 13/12: start north of the wreck, the level climbs from the wreck down the west beach to the south shore and over the river): Sandy Puffles Lv18 in the
        /// Shipwreck Cove and on the north beach, Hermit Bouncers Lv19 on the west beach, Coral Hoppers Lv20 on the south-west beach, Tide Jellies Lv21 by the
        /// south-west shore, between the fords, on the east bank under the waterfall and on the west Pearl Beach before the exit. Rects read on the master rows: 2x the count in open
        /// reachable tiles or more, 5+ tiles from the start and the arrival, 7+ from the boss post (SunshoreBeachMapTests).
        /// </summary>
        public static readonly FrostHollowMap.Zone[] SunshoreBeach1 =
        {
            new FrostHollowMap.Zone("sunHermitBouncer", 5, 40, 36, 16, 9, 20000f),   // west beach (was Puffle Lv18, ChatGPT 13/12)
            new FrostHollowMap.Zone("sunSandyPuffle", 5, 38, 22, 16, 8, 20000f),     // north beach under the cliffs
            new FrostHollowMap.Zone("sunSandyPuffle", 4, 24, 17, 12, 6, 20000f),     // Shipwreck Cove (NW), south of the wreck and the start (was Hermit Lv19)
            new FrostHollowMap.Zone("sunCoralHopper", 5, 40, 56, 14, 8, 20000f),     // south-west beach above the coral reef
            new FrostHollowMap.Zone("sunTideJelly", 3, 66, 71, 14, 6, 20000f),       // south sand between the two fords, east of the river (Lv21, ChatGPT 13/12)
            new FrostHollowMap.Zone("sunTideJelly", 4, 44, 66, 12, 7, 20000f),       // south-west beach, by the shore
            new FrostHollowMap.Zone("sunTideJelly", 4, 74, 25, 15, 8, 20000f),       // east bank under the waterfall (west part of the old Reef Shaman sand)
            new FrostHollowMap.Zone("sunTideJelly", 4, 79, 60, 10, 10, 20000f),      // Pearl Beach west, before the exit lane
        };

        /// <summary>
        /// Sunshore Beach 2 camps, 108 x 96 since the 13/12 west extension (x 0-53 new land, x 54-107 = master x 90-143 at x - 36). ChatGPT's layout spec
        /// (docs/reference/art-direction/vivid-chibi/sunshore-map/split/beach2-west-ext-spec-chatgpt.txt): from the entry (left edge, rows 73-77) Tide Jellies Lv21
        /// on the west beach, Mango Puffers Lv22 south of the courtyard and on the old Pearl Beach / east sand, Reef Shamans Lv23 at the Ancient Courtyard, by
        /// the Mirror Pool, on the old east sand and under the temple stairs, Coconut Bruisers Lv24 on the Sunstone Terrace and the temple plateau; the Suncrest
        /// Colossus (field boss, BossFor) alone on the star ring of the ruins court.
        /// </summary>
        public static readonly FrostHollowMap.Zone[] SunshoreBeach2 =
        {
            new FrostHollowMap.Zone("sunTideJelly", 3, 10, 69, 13, 9, 25000f),      // west beach past the entry lane
            new FrostHollowMap.Zone("sunTideJelly", 3, 4, 49, 12, 9, 25000f),       // west beach below the Mirror Pool
            new FrostHollowMap.Zone("sunMangoPuffer", 4, 27, 68, 15, 10, 25000f),   // south sand under the rock band
            new FrostHollowMap.Zone("sunMangoPuffer", 3, 58, 58, 12, 10, 25000f),   // Pearl Beach east (west of the pier)
            new FrostHollowMap.Zone("sunMangoPuffer", 3, 58, 44, 11, 12, 25000f),   // east sand, west half
            new FrostHollowMap.Zone("sunReefShaman", 4, 29, 44, 16, 10, 25000f),    // Ancient Courtyard
            new FrostHollowMap.Zone("sunReefShaman", 3, 24, 28, 14, 10, 25000f),    // east of the Mirror Pool, under the terrace
            new FrostHollowMap.Zone("sunReefShaman", 3, 69, 44, 11, 12, 25000f),    // east sand, east half
            new FrostHollowMap.Zone("sunReefShaman", 3, 57, 26, 12, 9, 25000f),     // the sand under the temple stairs
            new FrostHollowMap.Zone("sunCoconutBruiser", 4, 17, 8, 17, 8, 25000f),  // Sunstone Terrace
            new FrostHollowMap.Zone("sunCoconutBruiser", 3, 60, 8, 16, 8, 25000f),  // temple plateau, west of the ruins court
        };

        /// <summary>Suncrest Colossus's post on Beach 2: the star ring in the ruins court on the temple plateau (master 126,12).</summary>
        static readonly Vector2Int SuncrestColossusTile = new Vector2Int(90, 12);

        public const string SweetCitadel1Id = "sweetCitadel1"; // Sweet Citadel map 1 — Mad Tea Party & Sweet Citadel (14/12/2026), Lv19-24 + boss Lv25

        /// <summary>
        /// Sweet Citadel map 1 fields (Master Layout V1.0, docs/reference/art-direction/sweet-citadel-map/sweet-citadel-master-layout-chatgpt.txt section 6:
        /// levels rise with the walking distance from the south spawn): F1 Pudding Puff Lv19 Biscuit Courtyard, F2 Gingerbread Guard Lv20 Mad Tea Plaza,
        /// F3 Teacup Mimic Lv21 Royal Chess Hall, F4 Macaron Hopper Lv22 Candy Rose Garden, F5 Sugar Knight Lv23 Sugar Crystal Gallery, F6 Royal Cake Golem
        /// Lv24 Royal Bakery; counts as the layout (110 in all, multiplayer). Duchess Marzipan Lv25 alone on the throne court (BossFor, SweetDuchessTile).
        /// Fields are clear of props (Tools/place-sweet-citadel1-props.py keeps them out); SweetCitadelMapTests checks 2x the count in open tiles.
        /// </summary>
        public static readonly FrostHollowMap.Zone[] SweetCitadel1 =
        {
            new FrostHollowMap.Zone("sweetPuddingPuff", 24, 47, 70, 18, 12, 25000f),       // F1 Biscuit Courtyard
            new FrostHollowMap.Zone("sweetGingerbreadGuard", 22, 92, 64, 16, 12, 25000f),  // F2 Mad Tea Plaza, south of the tea table
            new FrostHollowMap.Zone("sweetTeacupMimic", 20, 91, 34, 18, 12, 25000f),       // F3 Royal Chess Hall
            new FrostHollowMap.Zone("sweetMacaronHopper", 22, 9, 49, 16, 12, 25000f),     // F4 Candy Rose Garden
            new FrostHollowMap.Zone("sweetSugarKnight", 12, 37, 5, 16, 12, 25000f),        // F5 Sugar Crystal Gallery
            new FrostHollowMap.Zone("sweetRoyalCakeGolem", 10, 20, 26, 18, 12, 25000f),    // F6 Royal Bakery
        };

        /// <summary>Duchess Marzipan's post: the middle of the Sweet Crown Throne court (SweetCitadel1Map.BossTx / BossTy).</summary>
        static readonly Vector2Int SweetDuchessTile = new Vector2Int(82, 15);

        public const string SweetCitadel2Id = "sweetCitadel2"; // Sweet Citadel map 2 — Royal Sugar Palace (V5.0 96 x 96, 16/12/2026), Lv22-24 + boss Lv25

        /// <summary>
        /// Sweet Citadel map 2 V5.0 (96 x 96, 16/12/2026) fields: the six dirt patches of the painted ground, each the largest open box inside the patch traced from
        /// the art (Tools/data/sweet-citadel-v5/map2/fields-from-art.json; Tools/build-sweet-citadel2-map.py prints them; counts from layout.json, 38 monsters):
        /// F4A / F4B Macaron Hopper Lv22 (SW, first on the road from the west pad), F5A / F5B Sugar Knight Lv23 (S / SE; F5B is two lobes split by a grass
        /// strip -> two boxes), F6A / F6B Royal Cake Golem Lv24 (W / NW, last before the boss). Duchess Marzipan Lv25 alone on the plaza medallion (BossFor, SweetDuchess2Tile).
        /// </summary>
        public static readonly FrostHollowMap.Zone[] SweetCitadel2 =
        {
            new FrostHollowMap.Zone("sweetMacaronHopper", 8, 18, 66, 16, 16, 25000f),   // F4A
            new FrostHollowMap.Zone("sweetMacaronHopper", 4, 2, 77, 12, 10, 25000f),    // F4B
            new FrostHollowMap.Zone("sweetSugarKnight", 8, 63, 61, 19, 19, 25000f),     // F5A
            new FrostHollowMap.Zone("sweetSugarKnight", 3, 52, 65, 6, 11, 25000f),      // F5B east lobe
            new FrostHollowMap.Zone("sweetSugarKnight", 3, 43, 62, 5, 13, 25000f),      // F5B west lobe
            new FrostHollowMap.Zone("sweetRoyalCakeGolem", 8, 6, 25, 16, 17, 25000f),   // F6A
            new FrostHollowMap.Zone("sweetRoyalCakeGolem", 4, 8, 9, 11, 11, 25000f),    // F6B
        };

        /// <summary>Duchess Marzipan's post on map 2: the plaza medallion (SweetCitadel2Map.BossTx / BossTy).</summary>
        static readonly Vector2Int SweetDuchess2Tile = new Vector2Int(47, 26);

        public const string GildedDunesId = "gildedDunes"; // Leo hunting map (07/12/2026, Lv72-78 + field boss Azrakhan)

        /// <summary>
        /// Leo Gilded Dunes (72x48, Lv72-78 + field boss, 07/12/2026; zones after ChatGPT's design docs/reference/world-design/leo-solara-desert/leo-region-design-chatgpt.txt section 3,
        /// fitted to the rows of Tools/gilded_dunes_rows.py): levels rise away from the north sun gate. Sunspine Ravagers (id leoSunfangRavager; fast pouncing desert basilisks, Lv72) in Sunfang Basin (W, the rib-cage
        /// basin), Dune Reavers (twin blades, Lv74) in Obelisk Fields (middle, three clearings between the obelisks / ruins), Obsidian Praetorians (slow tanks, Lv76) in Lion King's
        /// Necropolis (S, round the fallen lion and the mausoleum). Azrakhan (field boss, BossFor) alone on the Royal Hunt ground (NE); every camp 8+ tiles from its post.
        /// No camp on the gate road (a hero can always walk round them). Respawn like Nullstar.
        /// </summary>
        public static readonly FrostHollowMap.Zone[] GildedDunes =
        {
            new FrostHollowMap.Zone("leoSunfangRavager", 7, 9, 14, 5, 18, 13000f),     // Sunfang Basin (W)
            new FrostHollowMap.Zone("leoSunfangRavager", 2, 4, 21, 4, 3, 13000f),      // Sunfang Basin, west rim by the rib cage
            new FrostHollowMap.Zone("leoDuneReaver", 4, 25, 16, 4, 8, 14000f),         // Obelisk Fields, under the great obelisk
            new FrostHollowMap.Zone("leoDuneReaver", 4, 25, 21, 6, 3, 14000f),         // Obelisk Fields, south-west of the sun wheel (x 32-44 from row 23 = great pyramid, Egypt patch 07/12)
            new FrostHollowMap.Zone("leoDuneReaver", 3, 41, 21, 7, 2, 14000f),         // Obelisk Fields, east clearing (row 20 = foot of the stele, rule 11; x 36-40 = great pyramid apex, Egypt patch 07/12)
            new FrostHollowMap.Zone("leoObsidianPraetorian", 6, 24, 36, 16, 4, 16000f), // Pyramid Necropolis (Egypt patch 07/12/2026): the open court below the great pyramid's temple stair, between the pillar ruins (rows 38-39 = pillar feet)
            new FrostHollowMap.Zone("leoObsidianPraetorian", 3, 26, 41, 14, 2, 16000f), // Pyramid Necropolis, the sand south of the court (the east obelisk + pillars now stand at x 44-48)
        };

        /// <summary>Azrakhan's post: the open middle of the Royal Hunt ground, north-east (GildedDunesMap.BossTx / BossTy).</summary>
        static readonly Vector2Int AzrakhanTile = new Vector2Int(53, 8);

        public const string EmbermawCalderaId = "embermawCaldera"; // Aries hunting map (07/12/2026, Lv68-71 + field boss Magmahide Ravager)

        /// <summary>
        /// Aries Embermaw Caldera (72x48, Lv68-71 + field boss, 07/12/2026; camps after ChatGPT's design docs/reference/world-design/aries-embermaw-caldera/embermaw-design-chatgpt.txt,
        /// fitted to the hand rows of Tools/embermaw_caldera_rows.py): levels rise away from the east Solara arch. Cindercoil Pangolins (rolling, Lv68) on the sand road and the
        /// south-east road nearest the arch, Scorchmaw Salamanders (fast claws, Lv69) on the central plaza's south side and the south loop road, Pyrewing Moths (ranged, Lv70)
        /// on the plaza's north side and the west gate court, Crucible Brutes (slow heavy slams, Lv71) on the north-west road (the court in front of the sealed Infernal Forge gate stays clear). Rects as ChatGPT's map review 07/12 suggested. Magmahide Ravager
        /// (field boss, BossFor) alone in the Magmaheart Arena up its stair (NE); every camp 8+ tiles from its post; no camp on a bridge. Respawn like Gilded Dunes.
        /// </summary>
        public static readonly FrostHollowMap.Zone[] EmbermawCaldera =
        {
            new FrostHollowMap.Zone("ariCindercoilPangolin", 4, 50, 38, 7, 3, 13000f),   // south-east road below the ruined pillars
            new FrostHollowMap.Zone("ariCindercoilPangolin", 3, 60, 35, 4, 2, 13000f),   // sand road south of the arch
            new FrostHollowMap.Zone("ariScorchmawSalamander", 4, 35, 26, 5, 4, 14000f),  // central plaza, south of the crystal rock
            new FrostHollowMap.Zone("ariScorchmawSalamander", 4, 31, 41, 10, 2, 14000f), // south loop road
            new FrostHollowMap.Zone("ariPyrewingMoth", 3, 33, 17, 4, 3, 14000f),         // central plaza, north side
            new FrostHollowMap.Zone("ariPyrewingMoth", 3, 10, 21, 4, 3, 14000f),         // west gate court, before the left bridge
            new FrostHollowMap.Zone("ariCrucibleBrute", 2, 15, 9, 4, 3, 16000f),         // north-west road below the forge court (the court in front of the sealed gate stays clear: ChatGPT review 07/12)
            new FrostHollowMap.Zone("ariCrucibleBrute", 2, 12, 14, 4, 3, 16000f),        // north-west road below the ruined arch
        };

        /// <summary>Magmahide Ravager's post: the middle of the Magmaheart Arena, north-east (EmbermawCalderaMap.BossTx / BossTy).</summary>
        static readonly Vector2Int MagmahideRavagerTile = new Vector2Int(54, 10);

        /// <summary>
        /// XIII Ruins of the First World (72x48 field A, Lv90, 06/12/2026; camps after ChatGPT's design docs/reference/world-design/xiii-forgotten-realm/xiii-region-design-chatgpt.txt,
        /// fitted to the drawn rows of Tools/ruins_of_the_first_world_rows.py): every species is Lv90, set apart by role, met in the walk order of the loop road from the west entrance:
        /// Forgotten Soldiers (melee) in the Petrified Grove clearing (NW), Memory Devourers (ranged) in the Shattered Archive clearing (NE), Eternal Watchers (tanks) in the
        /// Eternal Observatory clearing between the meteorite slabs (SE). No camp on the loop road or the Memory Bridge (a hero can always walk round them). Respawn like Galecrest.
        /// </summary>
        public static readonly FrostHollowMap.Zone[] RuinsOfTheFirstWorld =
        {
            new FrostHollowMap.Zone("ophForgottenSoldier", 6, 15, 7, 6, 7, 13000f),     // Petrified Grove clearing (NW)
            new FrostHollowMap.Zone("ophMemoryDevourer", 6, 53, 9, 7, 4, 14000f),       // Shattered Archive clearing (NE)
            new FrostHollowMap.Zone("ophEternalWatcher", 4, 51, 32, 11, 6, 16000f),     // Eternal Observatory clearing (SE)
        };

        /// <summary>
        /// XIII Nullstar Wastes (72x48 field B, Lv90 + field boss, 06/12/2026; camps after ChatGPT's design, fitted to Tools/nullstar_wastes_rows.py): Nameless Beasts (fast melee) on the
        /// Shattered Plains (NW), Chronicle Guardians (ranged) on the Broken Chronicle (NE), Null Colossi (tanks) on the Last Fragments (S). Fewer, bigger monsters than field A (ChatGPT:
        /// endgame is not more crowding). Worldbreaker Abomination (field boss, BossFor) alone on Worldbreaker's Rest south of the crater; every camp 8+ tiles from its post.
        /// </summary>
        public static readonly FrostHollowMap.Zone[] NullstarWastes =
        {
            new FrostHollowMap.Zone("ophNamelessBeast", 7, 7, 8, 13, 5, 13000f),       // Shattered Plains (NW)
            new FrostHollowMap.Zone("ophChronicleGuardian", 6, 51, 14, 13, 3, 14000f),  // Broken Chronicle (NE)
            new FrostHollowMap.Zone("ophNullColossus", 3, 30, 35, 11, 7, 18000f),      // Last Fragments (S)
        };

        /// <summary>Worldbreaker Abomination's post: the middle of Worldbreaker's Rest, south of the dead-star crater (NullstarWastesMap.BossTx / BossTy).</summary>
        static readonly Vector2Int WorldbreakerTile = new Vector2Int(36, 27);

        public static FrostHollowMap.Zone[] ZonesFor(string mapId)
        {
            switch (mapId)
            {
                case TauWillowbrookVillageId: return NoZones;
                case AurelithCapitalId: return NoZones;
                case NacreveilPalaceId: return NoZones;
                case NamelessSanctuaryId: return NoZones;
                case SolaraOasisId: return NoZones;
                case AetherhavenId: return NoZones;
                case RuinsOfTheFirstWorldId: return RuinsOfTheFirstWorld;
                case NullstarWastesId: return NullstarWastes;
                case GildedDunesId: return GildedDunes;
                case SunshoreBeach1Id: return SunshoreBeach1;
                case SunshoreBeach2Id: return SunshoreBeach2;
                case SweetCitadel1Id: return SweetCitadel1;
                case SweetCitadel2Id: return SweetCitadel2;
                case EmbermawCalderaId: return EmbermawCaldera;
                case ClockworkOutskirtsId: return ClockworkOutskirts;
                case HallOfJudgementId: return HallOfJudgement;
                case GalecrestFrontierId: return GalecrestFrontier;
                case CelestialArcheryGroundsId: return CelestialArcheryGrounds;
                case LunarReefTempleId: return LunarReefTemple;
                case TauCloverMeadowsId: return TauCloverMeadows;
                case TauAncientRootShrineId: return TauAncientRootShrine;
                case AmberDunesId: return AmberDunes;
                case FrostfangDenId: return FrostfangDen;
                case EmberfenMarshId: return EmberfenMarsh;
                case SunkenReliquaryId: return SunkenReliquary;
                case WillowbrookMeadowsId: return WillowbrookMeadows;
                case BramblewoodForestId: return BramblewoodForest;
                case RootburrowId: return Rootburrow;
                case Rootburrow2Id: return Rootburrow2;
                case Rootburrow3Id: return Rootburrow3;
                case ThornheartChamberId: return NoZones; // only the boss
                case SunbreakFoothillsId: return SunbreakFoothills;
                case ScorpionGorgeId: return ScorpionGorge;
                default: return FrostHollowAll;
            }
        }

        public static bool HasBoss(string mapId) { return BossFor(mapId) != null; }

        /// <summary>The boss a map places once, or null.</summary>
        public static MonsterDef BossFor(string mapId)
        {
            switch (mapId)
            {
                case AmberDunesId: case EmberfenMarshId: case WillowbrookMeadowsId: case TauWillowbrookVillageId: return null;
                case AurelithCapitalId: return null; // the capital: a safe town
                case NacreveilPalaceId: return null; // Cancer sea-floor village: a safe town
                case NamelessSanctuaryId: return null; // XIII endgame town: a safe town
                case SolaraOasisId: return null; // Leo trade city: a safe town
                case AetherhavenId: return null; // Aquarius cloud city: a safe town
                case RuinsOfTheFirstWorldId: return null; // XIII field A: no field boss (the region's field boss is on Nullstar Wastes)
                case NullstarWastesId: return MonsterDef.OphWorldbreaker; // XIII field boss (30 min respawn: BossRespawnMs default)
                case SweetCitadel1Id: return MonsterDef.SweetDuchessMarzipan; // Sweet Citadel boss court (30 min respawn: BossRespawnMs default)
                case SweetCitadel2Id: return MonsterDef.SweetDuchessMarzipan; // Sweet Citadel 2 boss plaza under the castle (V4.2: the boss lives on map 2)
                case SunshoreBeach2Id: return MonsterDef.SunSuncrestColossus; // beach field boss (30 min respawn: BossRespawnMs default)
                case GildedDunesId: return MonsterDef.LeoAzrakhan; // Leo field boss (30 min respawn: BossRespawnMs default)
                case EmbermawCalderaId: return MonsterDef.AriMagmahideRavager; // Aries field boss (30 min respawn: BossRespawnMs default)
                case HallOfJudgementId: return MonsterDef.LibAegisArbiter; // Libra dungeon boss, back after DungeonBossRespawnMs
                case ClockworkOutskirtsId: return MonsterDef.LibClockworkJuggernaut; // Libra field boss (30 min respawn: BossRespawnMs default)
                case CelestialArcheryGroundsId: return MonsterDef.SagAsterion; // Sagittarius dungeon boss, back after DungeonBossRespawnMs
                case LunarReefTempleId: return MonsterDef.CanMooncarapace; // Cancer dungeon boss, back after DungeonBossRespawnMs
                case GalecrestFrontierId: return MonsterDef.SagTempestChieftain; // Sagittarius field boss (30 min respawn: BossRespawnMs default)
                case TauAncientRootShrineId: return MonsterDef.TauElderRootGuardian; // story boss, back after DungeonBossRespawnMs
                case TauCloverMeadowsId: return MonsterDef.TauBramblebackMatriarch; // TAU-FB01, the field boss (30 min respawn: BossRespawnMs default)
                case FrostfangDenId: return MonsterDef.GlacierWarden;
                case SunkenReliquaryId: return MonsterDef.MirefangHydra;
                case RootburrowId: case Rootburrow2Id: return null;
                case Rootburrow3Id: return MonsterDef.AmbercapWarden; // V4: the map boss's chamber mid-3F
                case BramblewoodForestId: return MonsterDef.ThornfangAlpha;
                case ThornheartChamberId: return MonsterDef.ThornheartTreant;
                case SunbreakFoothillsId: return MonsterDef.RidgehornBehemoth;
                case ScorpionGorgeId: return MonsterDef.DuneDevourer;
                default: return MonsterDef.FrostfangKing;
            }
        }

        /// <summary>Home tile of the map's boss (see BossFor).</summary>
        public static Vector2Int BossTileFor(string mapId)
        {
            switch (mapId)
            {
                case FrostfangDenId: return FrostfangDenBossTile;
                case TauCloverMeadowsId: return TauBramblebackNestTile;
                case ClockworkOutskirtsId: return ClockworkJuggernautTile;
                case HallOfJudgementId: return AegisArbiterTile;
                case GalecrestFrontierId: return TempestChieftainTile;
                case CelestialArcheryGroundsId: return AsterionTile;
                case LunarReefTempleId: return MooncarapaceTile;
                case NullstarWastesId: return WorldbreakerTile;
                case SunshoreBeach2Id: return SuncrestColossusTile;
                case SweetCitadel1Id: return SweetDuchessTile;
                case SweetCitadel2Id: return SweetDuchess2Tile;
                case GildedDunesId: return AzrakhanTile;
                case EmbermawCalderaId: return MagmahideRavagerTile;
                case TauAncientRootShrineId: return TauElderRootGuardianTile;
                case SunkenReliquaryId: return SunkenReliquaryBossTile;
                case BramblewoodForestId: return BramblewoodForestBossTile;
                case ThornheartChamberId: return ThornheartChamberBossTile;
                case Rootburrow3Id: return RootburrowBossTile;
                case SunbreakFoothillsId: return SunbreakFoothillsBossTile;
                case ScorpionGorgeId: return ScorpionGorgeBossTile;
                default: return FrostHollowMap.BossTile;
            }
        }

        /// <summary>True for a map with a boss of its own, whose kill is saved in SaveData.defeatedBossMaps; the king's kill stays in SaveData.bossDefeated.</summary>
        public static bool HasOwnBoss(string mapId) { return mapId == FrostfangDenId || mapId == SunkenReliquaryId || mapId == BramblewoodForestId || mapId == ThornheartChamberId || mapId == SunbreakFoothillsId || mapId == ScorpionGorgeId || mapId == TauCloverMeadowsId || mapId == TauAncientRootShrineId || mapId == ClockworkOutskirtsId || mapId == HallOfJudgementId || mapId == GalecrestFrontierId || mapId == CelestialArcheryGroundsId || mapId == LunarReefTempleId || mapId == NullstarWastesId || mapId == GildedDunesId || mapId == EmbermawCalderaId || mapId == SunshoreBeach2Id || mapId == SweetCitadel1Id || mapId == SweetCitadel2Id; } // + Sweet Citadel 1 / 2 (15/12: Duchess vanished on map 2 for saves with the king killed)

        /// <summary>
        /// True when a spot of a table-driven map is too close to where heroes arrive (its portals, its start tile). Monsters are placed before the
        /// hero moves in, and these rects are not hand-fitted to the entrance like Frost Hollow's, whose spots are never rejected here.
        /// </summary>
        public static bool NearEntrance(IGameMap map, Vector2 feet)
        {
            if (Vector2.Distance(feet, map.PlayerStart) < EntranceClearance) return true;
            foreach (MapPortal p in map.Portals)
                if (Vector2.Distance(feet, FrostHollowMap.TileFeet(p.Tx, p.Ty, 2f)) < EntranceClearance) return true;
            return false;
        }
    }
}
