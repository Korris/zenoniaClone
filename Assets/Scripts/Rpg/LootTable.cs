using System;
using System.Collections.Generic;

namespace ZenoniaProto.Rpg
{
    public enum LootKind { Coin, HpPotion, MpPotion, UpgradeStone, Equipment }

    public struct LootEntry
    {
        public LootKind Kind; public int Value; public Item Item;
    }

    /// <summary>Per-monster reward block (web monster-definitions.js: exp, gold, itemLevel, drops).</summary>
    public sealed class MonsterLootDef
    {
        public string Type;
        public int Exp, GoldMin, GoldMax, ItemLevel;
        public double HpPotion = 0.15, MpPotion = 0.10, UpgradeStone = 0.05;
        public int StoneCount = 1;
        public bool IsBoss;
        /// <summary>Field boss rule (Taurus Brambleback Matriarch): the equipment roll is `GearChance` of a `GearRarity` piece (not the normal 12 % random rarity); negative = the normal rule.</summary>
        public double GearChance = -1;
        public string GearRarity;
        /// <summary>Field boss: every contributor with a valid damage share rolls and owns its own drop (KillRewards), instead of one pile owned by the top damage dealer.</summary>
        public bool PersonalLoot;
    }

    /// <summary>Drop rolls on monster death (web systems/loot-system.js rollDrops + equipment-system rollEquipmentDrop). Pure, RNG injected.</summary>
    public static class LootTable
    {
        // Frost Hollow monsters (web monster-definitions.js).
        static readonly Dictionary<string, MonsterLootDef> Table = new Dictionary<string, MonsterLootDef>
        {
            // World Map 2.0 step 1 (13/11/2026): Exp/gold/ItemLevel rescaled to each monster's new level with Exp=14L, gold=L..2L+1 (MonsterDef has the matching Hp/Atk/Def curve); Wanted bosses
            // (rimeclawTyrant/glacialColossus/mireHydraQueen) keep their old numbers on purpose, since MonsterDef.Wanted now freezes their basis stats.
            { "frostSlime", new MonsterLootDef { Type = "frostSlime", Exp = 154, GoldMin = 11, GoldMax = 23, ItemLevel = 11 } },
            { "iceGoblin", new MonsterLootDef { Type = "iceGoblin", Exp = 224, GoldMin = 16, GoldMax = 33, ItemLevel = 16 } },
            { "spectralWolf", new MonsterLootDef { Type = "spectralWolf", Exp = 234, GoldMin = 9, GoldMax = 30, ItemLevel = 18 } },
            { "frostfangKing", new MonsterLootDef { Type = "frostfangKing", Exp = 1400, GoldMin = 100, GoldMax = 221, ItemLevel = 15, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Amber Dunes monsters: Frost Slime (Lv 1) and Ice Goblin (Lv 2) give EXP 14L and gold L..2L+1, times the same role factor as the stat block (MonsterDef).
            { "duneScarab", new MonsterLootDef { Type = "duneScarab", Exp = 235, GoldMin = 17, GoldMax = 34, ItemLevel = 21 } },
            { "sandRaider", new MonsterLootDef { Type = "sandRaider", Exp = 417, GoldMin = 30, GoldMax = 61, ItemLevel = 26 } },
            { "amberWisp", new MonsterLootDef { Type = "amberWisp", Exp = 525, GoldMin = 38, GoldMax = 76, ItemLevel = 30 } },
            // Emberfen Marsh and Sunken Reliquary monsters: the same line. Bosses take the king's factor on it (x6.67) and his sure drops.
            { "bogSlime", new MonsterLootDef { Type = "bogSlime", Exp = 304, GoldMin = 22, GoldMax = 44, ItemLevel = 31 } },
            { "mireToad", new MonsterLootDef { Type = "mireToad", Exp = 462, GoldMin = 33, GoldMax = 67, ItemLevel = 33 } },
            { "marshStalker", new MonsterLootDef { Type = "marshStalker", Exp = 638, GoldMin = 45, GoldMax = 93, ItemLevel = 35 } },
            { "ruinWisp", new MonsterLootDef { Type = "ruinWisp", Exp = 609, GoldMin = 44, GoldMax = 88, ItemLevel = 38 } },
            { "glacierWarden", new MonsterLootDef { Type = "glacierWarden", Exp = 1865, GoldMin = 133, GoldMax = 273, ItemLevel = 20, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            { "mirefangHydra", new MonsterLootDef { Type = "mirefangHydra", Exp = 3737, GoldMin = 266, GoldMax = 540, ItemLevel = 40, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Daily Wanted Bosses (MonsterDef.Wanted): the drops of the map boss of the level band (the fixed daily reward is paid by WantedBossCredit on top); only the gear level differs.
            // Kept at their pre-step-1 numbers on purpose (frostfangKing/mirefangHydra above moved, these did not).
            { "rimeclawTyrant", new MonsterLootDef { Type = "rimeclawTyrant", Exp = 280, GoldMin = 20, GoldMax = 50, ItemLevel = 10, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            { "glacialColossus", new MonsterLootDef { Type = "glacialColossus", Exp = 1865, GoldMin = 133, GoldMax = 273, ItemLevel = 25, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            { "mireHydraQueen", new MonsterLootDef { Type = "mireHydraQueen", Exp = 3270, GoldMin = 233, GoldMax = 473, ItemLevel = 40, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            { "aetherglyphOwl", new MonsterLootDef { Type = "aetherglyphOwl", Exp = 2240, GoldMin = 133, GoldMax = 273, ItemLevel = 20, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 3 } }, // 21/11/2026 Rootburrow Wanted boss, Lv20
            // Willowbrook meadow monsters: EXP 14L x role factor, gold L..2L+1 x role factor. World Map 2.1: Willowbrook Lv 1-5 (slime 1, rabbit 3, boar 5); mantis 6 and treant 8 are Bramblewood Forest (Lv 6-10).
            { "hornRabbit", new MonsterLootDef { Type = "hornRabbit", Exp = 39, GoldMin = 2, GoldMax = 6, ItemLevel = 3 } },
            { "thornBoar", new MonsterLootDef { Type = "thornBoar", Exp = 84, GoldMin = 6, GoldMax = 13, ItemLevel = 5 } },
            { "meadowSlime", new MonsterLootDef { Type = "meadowSlime", Exp = 12, GoldMin = 1, GoldMax = 3, ItemLevel = 1 } },
            { "meadowMantis", new MonsterLootDef { Type = "meadowMantis", Exp = 96, GoldMin = 7, GoldMax = 14, ItemLevel = 6 } },
            { "brambleTreant", new MonsterLootDef { Type = "brambleTreant", Exp = 179, GoldMin = 13, GoldMax = 27, ItemLevel = 8 } },
            // Frost Hollow ice monsters (Lv 13-15; step 1 band is now Lv 11-15): the same line.
            { "iceWraith", new MonsterLootDef { Type = "iceWraith", Exp = 182, GoldMin = 13, GoldMax = 27, ItemLevel = 13 } },
            { "frostbiteYeti", new MonsterLootDef { Type = "frostbiteYeti", Exp = 196, GoldMin = 14, GoldMax = 29, ItemLevel = 14 } },
            { "crystalGolem", new MonsterLootDef { Type = "crystalGolem", Exp = 210, GoldMin = 15, GoldMax = 31, ItemLevel = 15 } },
            // Frost Hollow lower tiers (Lv 11-13; step 1 band is now Lv 11-15): the same line.
            { "snowFox", new MonsterLootDef { Type = "snowFox", Exp = 152, GoldMin = 12, GoldMax = 21, ItemLevel = 12 } },
            { "iceImp", new MonsterLootDef { Type = "iceImp", Exp = 168, GoldMin = 12, GoldMax = 25, ItemLevel = 12 } },
            { "frostBear", new MonsterLootDef { Type = "frostBear", Exp = 203, GoldMin = 16, GoldMax = 32, ItemLevel = 13 } },
            // World Map 2.1 new monsters: Bramblewood Forest (Lv 6-10) + Rootburrow boss, Sunbreak Foothills (Lv 16-20). Same line (EXP 14L, gold L..2L+1) x role factor; bosses x6.67 with the sure drops.
            { "forestWolf", new MonsterLootDef { Type = "forestWolf", Exp = 91, GoldMin = 5, GoldMax = 12, ItemLevel = 7 } },
            { "thornSprite", new MonsterLootDef { Type = "thornSprite", Exp = 126, GoldMin = 9, GoldMax = 19, ItemLevel = 9 } },
            { "thornfangAlpha", new MonsterLootDef { Type = "thornfangAlpha", Exp = 934, GoldMin = 67, GoldMax = 140, ItemLevel = 10, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            { "thornheartTreant", new MonsterLootDef { Type = "thornheartTreant", Exp = 934, GoldMin = 67, GoldMax = 140, ItemLevel = 10, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Rootburrow dark dungeon boss (21/11/2026): Lv12 on the same boss line (EXP 14L x6.67, gold L..2L+1 x6.67) with the sure drops.
            { "ambercapWarden", new MonsterLootDef { Type = "ambercapWarden", Exp = 1307, GoldMin = 93, GoldMax = 193, ItemLevel = 14, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Rootburrow 2F-3F cave dwellers (V4): the line (EXP 14L, gold L..2L+1) at their level.
            { "caveMantis", new MonsterLootDef { Type = "caveMantis", Exp = 140, GoldMin = 10, GoldMax = 21, ItemLevel = 10 } },
            { "gloomWolf", new MonsterLootDef { Type = "gloomWolf", Exp = 154, GoldMin = 11, GoldMax = 23, ItemLevel = 11 } },
            { "crystalSprite", new MonsterLootDef { Type = "crystalSprite", Exp = 168, GoldMin = 12, GoldMax = 25, ItemLevel = 12 } },
            { "hollowTreant", new MonsterLootDef { Type = "hollowTreant", Exp = 182, GoldMin = 13, GoldMax = 27, ItemLevel = 13 } },
            { "highlandIbex", new MonsterLootDef { Type = "highlandIbex", Exp = 224, GoldMin = 16, GoldMax = 33, ItemLevel = 16 } },
            { "dustscaleLizard", new MonsterLootDef { Type = "dustscaleLizard", Exp = 238, GoldMin = 17, GoldMax = 35, ItemLevel = 17 } },
            { "cliffHarpy", new MonsterLootDef { Type = "cliffHarpy", Exp = 252, GoldMin = 18, GoldMax = 37, ItemLevel = 18 } },
            { "stonebackGuardian", new MonsterLootDef { Type = "stonebackGuardian", Exp = 448, GoldMin = 32, GoldMax = 66, ItemLevel = 20 } },
            { "ridgehornBehemoth", new MonsterLootDef { Type = "ridgehornBehemoth", Exp = 1865, GoldMin = 133, GoldMax = 273, ItemLevel = 20, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Scorpion Gorge (Lv 26-30). Same line (EXP 14L, gold L..2L+1); the boss takes the king's factor (x6.67) and his sure drops.
            { "giantScorpion", new MonsterLootDef { Type = "giantScorpion", Exp = 364, GoldMin = 26, GoldMax = 53, ItemLevel = 26 } },
            { "sandWraith", new MonsterLootDef { Type = "sandWraith", Exp = 378, GoldMin = 27, GoldMax = 55, ItemLevel = 27 } },
            { "rockBasilisk", new MonsterLootDef { Type = "rockBasilisk", Exp = 392, GoldMin = 28, GoldMax = 57, ItemLevel = 28 } },
            { "duneGolem", new MonsterLootDef { Type = "duneGolem", Exp = 406, GoldMin = 29, GoldMax = 59, ItemLevel = 29 } },
            { "duneDevourer", new MonsterLootDef { Type = "duneDevourer", Exp = 2801, GoldMin = 200, GoldMax = 407, ItemLevel = 30, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Taurus V4 (24/11/2026): Clover Slime Lv1, the same line (EXP 14L, gold L..2L+1), stone 5 % (default).
            { "tauCloverSlime", new MonsterLootDef { Type = "tauCloverSlime", Exp = 14, GoldMin = 1, GoldMax = 3, ItemLevel = 1 } },
            // Taurus V4 phase 05 (24/11/2026): the same line (EXP 14L, gold L..2L+1) x a role factor per species; the field boss (TAU-FB01) pays 3x the Lv9 boar's EXP, 2-3x its gold, an Upgrade Stone 35 %,
            // an Uncommon piece 30 % of itemLevel 10 (one step above the map) and every contributor rolls its own pile (PersonalLoot). Bramble Hide / Matriarch Tusk materials and the Matriarch card: not in the item / card tables yet.
            { "tauHornRabbit", new MonsterLootDef { Type = "tauHornRabbit", Exp = 42, GoldMin = 3, GoldMax = 7, ItemLevel = 3 } },
            { "tauReedFrog", new MonsterLootDef { Type = "tauReedFrog", Exp = 56, GoldMin = 4, GoldMax = 9, ItemLevel = 4 } },
            { "tauMossMushroom", new MonsterLootDef { Type = "tauMossMushroom", Exp = 70, GoldMin = 5, GoldMax = 11, ItemLevel = 5 } },
            { "tauBrambleBoar", new MonsterLootDef { Type = "tauBrambleBoar", Exp = 101, GoldMin = 7, GoldMax = 15, ItemLevel = 6 } },
            { "tauLeafMantis", new MonsterLootDef { Type = "tauLeafMantis", Exp = 113, GoldMin = 7, GoldMax = 15, ItemLevel = 7 } },
            { "tauRootling", new MonsterLootDef { Type = "tauRootling", Exp = 146, GoldMin = 10, GoldMax = 21, ItemLevel = 8 } },
            { "tauThornSprite", new MonsterLootDef { Type = "tauThornSprite", Exp = 139, GoldMin = 9, GoldMax = 19, ItemLevel = 9 } },
            { "tauAncientBarkling", new MonsterLootDef { Type = "tauAncientBarkling", Exp = 224, GoldMin = 14, GoldMax = 30, ItemLevel = 10, UpgradeStone = 0.08 } },
            { "tauBramblebackMatriarch", new MonsterLootDef { Type = "tauBramblebackMatriarch", Exp = 453, GoldMin = 28, GoldMax = 58, ItemLevel = 10, HpPotion = 0.6, MpPotion = 0.4, UpgradeStone = 0.35, StoneCount = 1,
                GearChance = 0.30, GearRarity = "uncommon", PersonalLoot = true } },
            // Ancient Root Shrine (phase 06): two dungeon mobs on the Lv9-10 line, and the story boss (a little stone, gold = dungeon reward; the Memory Amber Fragment is a quest flag, not an item)
            { "tauAmberSporeling", new MonsterLootDef { Type = "tauAmberSporeling", Exp = 150, GoldMin = 10, GoldMax = 21, ItemLevel = 9, UpgradeStone = 0.05 } },
            { "tauRuneBarkGuardian", new MonsterLootDef { Type = "tauRuneBarkGuardian", Exp = 246, GoldMin = 16, GoldMax = 33, ItemLevel = 10, UpgradeStone = 0.10 } },
            { "tauElderRootGuardian", new MonsterLootDef { Type = "tauElderRootGuardian", Exp = 900, GoldMin = 90, GoldMax = 160, ItemLevel = 10, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Libra Clockwork Outskirts (05/12/2026): Ruin Wisp (Lv38, 609 exp) scaled up the line to each level, tougher species a little more; the field boss on the Mirefang Hydra recipe
            { "libGearRat", new MonsterLootDef { Type = "libGearRat", Exp = 700, GoldMin = 50, GoldMax = 100, ItemLevel = 44 } },
            { "libRogueAutomaton", new MonsterLootDef { Type = "libRogueAutomaton", Exp = 800, GoldMin = 56, GoldMax = 112, ItemLevel = 46, UpgradeStone = 0.04 } },
            { "libClockworkSoldier", new MonsterLootDef { Type = "libClockworkSoldier", Exp = 960, GoldMin = 64, GoldMax = 128, ItemLevel = 48, UpgradeStone = 0.06 } },
            { "libClockworkJuggernaut", new MonsterLootDef { Type = "libClockworkJuggernaut", Exp = 4600, GoldMin = 330, GoldMax = 660, ItemLevel = 49, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Libra Hall of Judgement (05/12/2026): the same line one step on (dungeon guards a little richer than the field at the same level), the dungeon boss on the Juggernaut recipe
            { "libOathbreakerKnight", new MonsterLootDef { Type = "libOathbreakerKnight", Exp = 930, GoldMin = 62, GoldMax = 124, ItemLevel = 47, UpgradeStone = 0.05 } },
            { "libVeilboundJusticar", new MonsterLootDef { Type = "libVeilboundJusticar", Exp = 990, GoldMin = 66, GoldMax = 132, ItemLevel = 48, UpgradeStone = 0.06 } },
            { "libGravestoneExecutioner", new MonsterLootDef { Type = "libGravestoneExecutioner", Exp = 1150, GoldMin = 74, GoldMax = 148, ItemLevel = 49, UpgradeStone = 0.08 } },
            { "libAegisArbiter", new MonsterLootDef { Type = "libAegisArbiter", Exp = 5200, GoldMin = 380, GoldMax = 760, ItemLevel = 50, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2,
                GearChance = 0.30, GearRarity = "uncommon", PersonalLoot = true } },
            // Sagittarius Galecrest Frontier (05/12/2026): the same line on from the Libra field (Lv51-55), the field boss on the Juggernaut recipe
            { "sagGalefangRavager", new MonsterLootDef { Type = "sagGalefangRavager", Exp = 1080, GoldMin = 70, GoldMax = 140, ItemLevel = 51, UpgradeStone = 0.05 } },
            { "sagWindveilHuntress", new MonsterLootDef { Type = "sagWindveilHuntress", Exp = 1200, GoldMin = 76, GoldMax = 152, ItemLevel = 53, UpgradeStone = 0.06 } },
            { "sagSkyhornColossus", new MonsterLootDef { Type = "sagSkyhornColossus", Exp = 1420, GoldMin = 84, GoldMax = 168, ItemLevel = 55, UpgradeStone = 0.08 } },
            { "sagTempestChieftain", new MonsterLootDef { Type = "sagTempestChieftain", Exp = 5600, GoldMin = 400, GoldMax = 800, ItemLevel = 56, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Sagittarius Celestial Archery Grounds (05/12/2026): the line on (Lv54-56), the dungeon boss on the Arbiter recipe
            { "sagIvoryHalberdSentinel", new MonsterLootDef { Type = "sagIvoryHalberdSentinel", Exp = 1310, GoldMin = 80, GoldMax = 160, ItemLevel = 54, UpgradeStone = 0.07 } },
            { "sagAstralQuillkeeper", new MonsterLootDef { Type = "sagAstralQuillkeeper", Exp = 1380, GoldMin = 84, GoldMax = 168, ItemLevel = 55, UpgradeStone = 0.08 } },
            { "sagZephyrBastion", new MonsterLootDef { Type = "sagZephyrBastion", Exp = 1520, GoldMin = 88, GoldMax = 176, ItemLevel = 56, UpgradeStone = 0.09 } },
            { "sagAsterion", new MonsterLootDef { Type = "sagAsterion", Exp = 5900, GoldMin = 420, GoldMax = 840, ItemLevel = 57, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2,
                GearChance = 0.30, GearRarity = "uncommon", PersonalLoot = true } },
            // Cancer Lunar Reef Temple (05/12/2026): Lv24-26 sea monsters on the Amber Dunes band's curve, boss Mooncarapace Lv27 like Asterion (personal loot)
            { "canPearlGuardian", new MonsterLootDef { Type = "canPearlGuardian", Exp = 360, GoldMin = 26, GoldMax = 52, ItemLevel = 24, UpgradeStone = 0.06 } },
            { "canMoonEel", new MonsterLootDef { Type = "canMoonEel", Exp = 372, GoldMin = 27, GoldMax = 54, ItemLevel = 25, UpgradeStone = 0.07 } },
            { "canCoralbackLobster", new MonsterLootDef { Type = "canCoralbackLobster", Exp = 410, GoldMin = 29, GoldMax = 58, ItemLevel = 26, UpgradeStone = 0.08 } },
            { "canMooncarapace", new MonsterLootDef { Type = "canMooncarapace", Exp = 1950, GoldMin = 140, GoldMax = 285, ItemLevel = 27, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2,
                GearChance = 0.30, GearRarity = "uncommon", PersonalLoot = true } },
            // XIII Ophiuchus (06/12/2026, endgame Lv90): the same curve on (~0.42 L^2 exp), field boss Worldbreaker on the Chieftain recipe
            { "ophForgottenSoldier", new MonsterLootDef { Type = "ophForgottenSoldier", Exp = 3400, GoldMin = 135, GoldMax = 270, ItemLevel = 90, UpgradeStone = 0.08 } },
            { "ophMemoryDevourer", new MonsterLootDef { Type = "ophMemoryDevourer", Exp = 3300, GoldMin = 132, GoldMax = 264, ItemLevel = 90, UpgradeStone = 0.08 } },
            { "ophEternalWatcher", new MonsterLootDef { Type = "ophEternalWatcher", Exp = 4300, GoldMin = 160, GoldMax = 320, ItemLevel = 90, UpgradeStone = 0.11 } },
            { "ophNamelessBeast", new MonsterLootDef { Type = "ophNamelessBeast", Exp = 3550, GoldMin = 140, GoldMax = 280, ItemLevel = 90, UpgradeStone = 0.09 } },
            { "ophChronicleGuardian", new MonsterLootDef { Type = "ophChronicleGuardian", Exp = 3500, GoldMin = 138, GoldMax = 276, ItemLevel = 90, UpgradeStone = 0.09 } },
            { "ophNullColossus", new MonsterLootDef { Type = "ophNullColossus", Exp = 4700, GoldMin = 170, GoldMax = 340, ItemLevel = 90, UpgradeStone = 0.12 } },
            { "ophWorldbreaker", new MonsterLootDef { Type = "ophWorldbreaker", Exp = 13600, GoldMin = 900, GoldMax = 1800, ItemLevel = 90, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 3 } },
            // Leo Gilded Dunes (07/12/2026): Lv72-78, between Sagittarius (Lv51-57) and XIII (Lv90) on the same curve
            { "leoSunfangRavager", new MonsterLootDef { Type = "leoSunfangRavager", Exp = 2200, GoldMin = 105, GoldMax = 210, ItemLevel = 72, UpgradeStone = 0.07 } },
            { "leoDuneReaver", new MonsterLootDef { Type = "leoDuneReaver", Exp = 2450, GoldMin = 112, GoldMax = 224, ItemLevel = 74, UpgradeStone = 0.08 } },
            { "leoObsidianPraetorian", new MonsterLootDef { Type = "leoObsidianPraetorian", Exp = 3000, GoldMin = 125, GoldMax = 250, ItemLevel = 76, UpgradeStone = 0.1 } },
            { "leoAzrakhan", new MonsterLootDef { Type = "leoAzrakhan", Exp = 10500, GoldMin = 700, GoldMax = 1400, ItemLevel = 78, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 3 } },
            // Aries Embermaw Caldera (07/12/2026): Lv68-71, just below Leo on the same curve (~0.42 L^2 exp), field boss Magmahide Ravager on the Chieftain recipe
            { "ariCindercoilPangolin", new MonsterLootDef { Type = "ariCindercoilPangolin", Exp = 1950, GoldMin = 98, GoldMax = 196, ItemLevel = 68, UpgradeStone = 0.07 } },
            { "ariScorchmawSalamander", new MonsterLootDef { Type = "ariScorchmawSalamander", Exp = 2000, GoldMin = 100, GoldMax = 200, ItemLevel = 69, UpgradeStone = 0.07 } },
            { "ariPyrewingMoth", new MonsterLootDef { Type = "ariPyrewingMoth", Exp = 2050, GoldMin = 102, GoldMax = 204, ItemLevel = 70, UpgradeStone = 0.08 } },
            { "ariCrucibleBrute", new MonsterLootDef { Type = "ariCrucibleBrute", Exp = 2550, GoldMin = 115, GoldMax = 230, ItemLevel = 71, UpgradeStone = 0.1 } },
            { "ariMagmahideRavager", new MonsterLootDef { Type = "ariMagmahideRavager", Exp = 9200, GoldMin = 620, GoldMax = 1240, ItemLevel = 70, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 3 } },
            // Sunshore Beach (13/12/2026, Lv18-26, sunshore-monsters-final-chatgpt.png): the same line (EXP 14L, gold L..2L+1) x a role factor (elites x1.4-1.6),
            // the boss Suncrest Colossus on the king's factor (x6.67) with his sure drops
            { "sunSandyPuffle", new MonsterLootDef { Type = "sunSandyPuffle", Exp = 252, GoldMin = 18, GoldMax = 37, ItemLevel = 18 } },
            { "sunHermitBouncer", new MonsterLootDef { Type = "sunHermitBouncer", Exp = 280, GoldMin = 19, GoldMax = 39, ItemLevel = 19 } },
            { "sunCoralHopper", new MonsterLootDef { Type = "sunCoralHopper", Exp = 280, GoldMin = 20, GoldMax = 41, ItemLevel = 20 } },
            { "sunTideJelly", new MonsterLootDef { Type = "sunTideJelly", Exp = 294, GoldMin = 21, GoldMax = 43, ItemLevel = 21 } },
            { "sunMangoPuffer", new MonsterLootDef { Type = "sunMangoPuffer", Exp = 431, GoldMin = 31, GoldMax = 63, ItemLevel = 22, UpgradeStone = 0.06 } },
            { "sunReefShaman", new MonsterLootDef { Type = "sunReefShaman", Exp = 451, GoldMin = 32, GoldMax = 66, ItemLevel = 23, UpgradeStone = 0.06 } },
            { "sunCoconutBruiser", new MonsterLootDef { Type = "sunCoconutBruiser", Exp = 538, GoldMin = 38, GoldMax = 78, ItemLevel = 24, UpgradeStone = 0.08 } },
            { "sunSuncrestColossus", new MonsterLootDef { Type = "sunSuncrestColossus", Exp = 2428, GoldMin = 173, GoldMax = 353, ItemLevel = 26, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
            // Sweet Citadel map 1 (14/12/2026, Lv19-25): the same line (EXP 14L, gold L..2L+1) x the role factor (normals x1-1.05, elites x1.4-1.6),
            // the boss Duchess Marzipan on the king's factor (x6.67) with his sure drops
            { "sweetPuddingPuff", new MonsterLootDef { Type = "sweetPuddingPuff", Exp = 266, GoldMin = 19, GoldMax = 39, ItemLevel = 19 } },
            { "sweetGingerbreadGuard", new MonsterLootDef { Type = "sweetGingerbreadGuard", Exp = 294, GoldMin = 20, GoldMax = 41, ItemLevel = 20 } },
            { "sweetTeacupMimic", new MonsterLootDef { Type = "sweetTeacupMimic", Exp = 309, GoldMin = 21, GoldMax = 43, ItemLevel = 21 } },
            { "sweetMacaronHopper", new MonsterLootDef { Type = "sweetMacaronHopper", Exp = 323, GoldMin = 22, GoldMax = 45, ItemLevel = 22 } },
            { "sweetSugarKnight", new MonsterLootDef { Type = "sweetSugarKnight", Exp = 451, GoldMin = 32, GoldMax = 66, ItemLevel = 23, UpgradeStone = 0.06 } },
            { "sweetRoyalCakeGolem", new MonsterLootDef { Type = "sweetRoyalCakeGolem", Exp = 538, GoldMin = 38, GoldMax = 78, ItemLevel = 24, UpgradeStone = 0.08 } },
            { "sweetDuchessMarzipan", new MonsterLootDef { Type = "sweetDuchessMarzipan", Exp = 2335, GoldMin = 167, GoldMax = 340, ItemLevel = 25, IsBoss = true, HpPotion = 1, MpPotion = 1, UpgradeStone = 1, StoneCount = 2 } },
        };

        public static MonsterLootDef For(string type) { MonsterLootDef d; return type != null && Table.TryGetValue(type, out d) ? d : null; }

        /// <summary>Coin, potions and stone rolls in the web's rand() order (stone appended last).</summary>
        public static List<LootEntry> RollDrops(MonsterLootDef def, Rand rand)
        {
            var drops = new List<LootEntry>();
            int gold = def.GoldMin + (int)Math.Floor(rand() * (def.GoldMax - def.GoldMin + 1));
            if (gold > 0) drops.Add(new LootEntry { Kind = LootKind.Coin, Value = gold });
            if (rand() < def.HpPotion) drops.Add(new LootEntry { Kind = LootKind.HpPotion, Value = 1 });
            if (rand() < def.MpPotion) drops.Add(new LootEntry { Kind = LootKind.MpPotion, Value = 1 });
            if (rand() < def.UpgradeStone) drops.Add(new LootEntry { Kind = LootKind.UpgradeStone, Value = def.StoneCount });
            return drops;
        }

        /// <summary>Everything a kill drops: consumables + (maybe) one equipment item.</summary>
        public static List<LootEntry> RollAll(MonsterLootDef def, Rand rand)
        {
            List<LootEntry> drops = RollDrops(def, rand);
            Item gear = def.GearChance >= 0 ? RollFieldBossGear(def, rand) : ItemFactory.RollEquipmentDrop(def.ItemLevel, def.IsBoss, rand);
            if (gear != null) drops.Add(new LootEntry { Kind = LootKind.Equipment, Item = gear });
            Item hat = HeadgearCatalog.RollMonsterDrop(def.Type, rand); // the species' signature hat (1-5 %); drawn last so the rolls above keep their order
            if (hat != null) drops.Add(new LootEntry { Kind = LootKind.Equipment, Item = hat });
            return drops;
        }

        /// <summary>Field boss gear: `GearChance` of one piece of `GearRarity` at the boss's itemLevel for a random class (null otherwise).</summary>
        static Item RollFieldBossGear(MonsterLootDef def, Rand rand)
        {
            if (rand() >= def.GearChance) return null;
            string dropClass = RpgClasses.Ids[(int)Math.Floor(rand() * RpgClasses.Ids.Length)];
            return ItemFactory.Generate(rand, Math.Max(1, def.ItemLevel), null, def.GearRarity, dropClass);
        }
    }
}
