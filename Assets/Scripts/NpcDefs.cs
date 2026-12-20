using System.Collections.Generic;

namespace ZenoniaProto
{
    /// <summary>One villager: name, facing row of the HD idle sheet (0 down, 1 left, 2 right), chatter pages and whether he runs the quest.</summary>
    public sealed class NpcDef
    {
        public string Id, Name;
        /// <summary>File name of the idle sheet and face in Sprites/village/npcs: the Id.</summary>
        public string Art;
        public int Facing;
        public string[] Lines;
        /// <summary>True = talking opens the quest dialogue (ElderNpc) instead of the idle chatter, and he shows quest markers. QuestDef.GiverNpcId says which quests.</summary>
        public bool QuestGiver;
    }

    /// <summary>
    /// Oakhaven villagers from the web src/data/npc-definitions.js, then Sunspire's townsfolk (the other maps' NPCs come with their maps). Potion sellers
    /// (PotionShops) open the shop; roles without a game system yet (healing, fishing, crafting, bounties) are dialogue-only, as in the web. The web's village elder Rowan is
    /// the quest giver Elder Thomas here: same spot, same HD art, the existing Frost Slime quest and dialogue window.
    /// </summary>
    public static class NpcDefs
    {
        const int Down = 0, Left = 1, Right = 2;

        static readonly Dictionary<string, NpcDef> Defs = new Dictionary<string, NpcDef>
        {
            { "elderRowan", Def("elderRowan", "Elder Rowan", Down, true, "Welcome to Willowbrook, young adventurer! Every great journey begins with a small step.", "Come closer, my child. I have a little task to help you begin your adventure.") }, // Taurus: the village elder, quest giver (V5 art 27/11, Tools/build-taurus-v5-npc-sprites.py)
            { "villagerMia", Def("villagerMia", "Mia", Down, false,
                "Did you know? Spending skill points raises your power a lot.", "Press TAB to open the skill tree.") },
            { "hunterLena", Def("hunterLena", "Hunter Lena", Left, false,
                "The bats near the south woods keep stealing my arrows.", "Press J four times fast for a full combo!") },
            { "merchantDale", Def("merchantDale", "Merchant Dale", Down, false,
                "Potions, trinkets, odds and ends...", "Gold from the slimes spends just fine here.") },
            { "fishermanRoy", Def("fishermanRoy", "Fisherman Roy", Right, false,
                "The river runs clear past the dock. Best bite is at dawn.", "Mind the current east of the bridge.") },
            { "carpenterBrol", Def("carpenterBrol", "Carpenter Brol", Left, false,
                "Oak for beams, pine for kindling. Everything here I cut myself.", "Bring me good timber and I might sharpen that sword of yours.") },
            { "farmerGuri", Def("farmerGuri", "Farmer Guri", Down, false,
                "Turnips, carrots and the odd pumpkin. The slimes keep trampling the rows.", "Shut the gate behind you, would you?") },
            { "guardRook", Def("guardRook", "Guard Rook", Down, false,
                "Halt... ah, it is you. The south road leads to Frost Hollow.", "Nothing gets past this gate without my say-so.") },
            { "childTim", Def("childTim", "Tim", Down, false,
                "Are you a real adventurer? Can I see your sword?", "Mum says I am not allowed past the bridge.") },
            { "healerNina", Def("healerNina", "Nina", Down, false,
                "Herbs from the riverbank, honey from the woods. Rest here if you are hurt.", "Red potions mend the body, blue ones the spirit.") },
            // Sunspire Oasis
            { "elderSahir", Def("elderSahir", "Elder Sahir", Down, false,
                "Peace on your road, traveller. The pool has never run dry, and neither has our welcome.", "Caravans still leave at dawn, though fewer come back from the dunes.") },
            { "apothecaryNara", Def("apothecaryNara", "Nara", Down, false,
                "Desert aloe and date syrup: nothing better when the heat gets into your bones.", "Fresh bottles every morning, friend.") },
            { "blacksmithKhaled", Def("blacksmithKhaled", "Khaled", Left, false,
                "Sand gets into everything, even the bellows. Clean your blade every night.", "Desert steel, tempered for the dunes. Have a look at the rack.") },
            { "bountyLeila", Def("bountyLeila", "Leila", Left, false,
                "Every name on this board once cost a merchant his cargo.", "Nothing worth your time is posted today. Ask me again later.\n(Bounties: coming soon)") },
            // Thatchwick Village (world-map-2 step 1, plans/261113-0106-world-map-step1): herbalist, two blacksmith tiers and a market broker.
            // Reused portraits, no new art: Wren = apothecaryNara's basket-and-herbs look, Holt = guardRook's armoured look, Pell = elderSahir's trader look.
            { "herbalistWren", DefArt("herbalistWren", "Wren", "apothecaryNara", Down, false,
                "Frostmint and riverbank root, the hill folk swear by both.", "A draught a day keeps the frostbite at bay, or so they say.") },
            { "smithHolt", DefArt("smithHolt", "Holt", "guardRook", Down, false,
                "Thatchwick steel outlasts anything from the lowland forges.", "Come back once you've climbed higher. I will have better on the rack.") },
            { "brokerPell", DefArt("brokerPell", "Pell", "elderSahir", Down, false,
                "This square is the only market worth the name between here and the dunes.", "Stand in the square if you want to trade with another traveller. I only point the way.") },
            // Thatchwick pet keeper (Pet Companion + pet gacha, 16/11/2026): talking opens the pet gacha (PetGachaWindow, also key G). Reuses Mia's look, no new art.
            { "petKeeperLumi", DefArt("petKeeperLumi", "Lumi", "villagerMia", Down, false,
                "Every companion here was found on the road, never sold for real coin.", "Bring me Pet Tickets and see who answers your call.") },
            // Bramblewood Forest, outside Rootburrow's gate (Rootburrow V5, 21/11/2026): the "Secrets Beneath Rootburrow" quest chain (RootburrowQuests). Reuses Hunter Lena's look.
            { "caveResearcherElara", DefArt("caveResearcherElara", "Elara", "hunterLena", Down, true,
                "Rootburrow goes deeper than anyone thinks. Three floors, at least.") },
            // Oakhaven's Card Master (Monster Card phase 08, 23/11/2026): by the south gate. He gives the quest "The First Card Duel" and practice duels (CardMasterTalk); once that is done, talking runs these pages, then offers a practice duel or the Card window. Real Card Duels are still player vs player only.
            { "cardMaster", Def("cardMaster", "Card Master Orin", Down, true,
                "Welcome, traveller. I am Orin, keeper of Monster Cards. Defeat monsters and they may leave a card of their kind behind.",
                "Open More > Cards. My Cards holds every copy you own. The Monster Album marks each monster the first time you hold its card, and its milestones pay rewards.",
                "Spare cards turn into Soul Gems at the Convert page. Socket a gem into your gear for bonus stats, or take it out again for a small fee.",
                "Card Duel is a 4x4 board with an 8-card deck: place a card, flip the rival cards it beats. It needs another player online, level 30 or higher. In a casual duel the winner takes 1 card from the loser's deck. A draw costs nobody anything.",
                "Ranked duels take no cards: win to climb the leagues of a 30-day season. Ready? Tap to go on, or press Esc to just leave.") },
            // Willowbrook Village (Taurus V4, phase 02). Own V5 art (27/11/2026, ChatGPT lineup, Tools/build-taurus-v5-npc-sprites.py). Bram: gear shop + the First Upgrade quest; Lumi: dialogue only until the
            // Taurus pet pool exists (phase 08, the gacha is closed); Mira: potion shop; Finn: directions. Elder Rowan and Card Master Orin keep their old ids.
            { "tauBram", Def("tauBram", "Blacksmith Bram", Down, true,
                "Need better gear? You've come to the right forge!", "Even the finest blade can grow stronger. Let me teach you how to enhance your gear!") },
            { "tauLumi", Def("tauLumi", "Pet Keeper Lumi", Down, false,
                "Hello there! Aren't little creatures the sweetest companions?", "Our pet garden isn't quite ready yet. Come back someday for a furry little friend!") },
            { "tauMira", Def("tauMira", "Potion Merchant Mira", Down, false,
                "Fresh potions for brave adventurers! A little preparation goes a long way.", "Don't wait until you're in trouble to buy a potion, sweetheart!") },
            { "tauFinn", Def("tauFinn", "Gatekeeper Finn", Down, false,
                "The east gate leads to Clover Meadows. Watch out for those little Clover Slimes!", "The ancient forest beyond the meadows is dangerous. Don't venture too far unprepared!") },
            // Solara Oasis (Leo, Lv72-78 trade city, 07/12/2026): art reused from the old Sunspire Oasis desert folk (no new art yet). Zahra: potion shop; Karim: T7 gear shop;
            // Amun / Riya / Tariq: dialogue (the airship to Skydrift Isles, Cinderfall and Gilded Dunes are not built yet).
            { "solaraZahra", DefArt("solaraZahra", "Zahra", "apothecaryNara", Down, false,
                "Oasis water, desert aloe and sunflower honey: the dunes forgive no one who walks out thirsty.", "Large bottles for the long road south, friend.") },
            { "solaraKarim", DefArt("solaraKarim", "Smith Karim", "blacksmithKhaled", Left, false,
                "Sunsteel, folded in the heat of a dying sun. Nothing finer this side of Cinderfall.", "The beasts of the Gilded Dunes bite through lesser armour. Choose well.") },
            { "solaraElderAmun", DefArt("solaraElderAmun", "Elder Amun", "elderSahir", Down, false,
                "Welcome to Solara, traveller. Our lake is the last gift of the old Sun Empire.", "The palace above remembers the kings who ruled before the sun began to fade.") },
            { "solaraCaptainRiya", DefArt("solaraCaptainRiya", "Captain Riya", "bountyLeila", Down, false,
                "This airship flies to Aetherhaven, the city above the clouds. Step into the light by the gangway when you're ready.", "Hold on to something. The winds over the Skydrift Isles are kind, but never gentle.") },
            { "solaraGuardTariq", DefArt("solaraGuardTariq", "Gate Guard Tariq", "guardRook", Down, false,
                "Beyond the sun gate lie the Gilded Dunes. Sunfang beasts hunt there, and worse.", "The gate stays shut until the scouts return.\n(Gilded Dunes: coming soon)") },
            // Aetherhaven (Aquarius "Skydrift Isles", Lv79-84 cloud city with the airship dock, 07/12/2026): art reused from the Taurus / Oakhaven folk (no new art yet).
            // Celeste: potion shop (Nimbus Bazaar); Brannoc: T8 gear (Cloudsteel Forge); Aurelian / Zephyra / Kael: dialogue (Skydrift Archipelago not built yet).
            { "aetherCeleste", DefArt("aetherCeleste", "Celeste", "healerNina", Down, false,
                "Cloud dew, sky lily and a drop of the Aquarius spring: nothing heals cleaner up here.", "The air is thin above the clouds. Carry more than you think you need.") },
            { "aetherBrannoc", DefArt("aetherBrannoc", "Smith Brannoc", "tauBram", Down, false,
                "Cloudsteel, tempered in wind instead of water. Light as a feather, hard as a mountain.", "The beasts of the Skydrift Isles strike from every side. Armour up before you leave the city.") },
            { "aetherElderAurelian", DefArt("aetherElderAurelian", "Elder Aurelian", "elderRowan", Down, false,
                "Welcome to Aetherhaven, traveller. The Bearer of Waters watches over every soul above the clouds.", "Our spring never runs dry. Where its water falls, it turns to crystal and holds these isles in the sky.") },
            { "aetherCaptainZephyra", DefArt("aetherCaptainZephyra", "Captain Zephyra", "merchantDale", Down, false,
                "The Zephyr sails for Solara Oasis whenever you're ready. Step into the light by the gangway.", "Down there the sun is dying, they say. Up here we just call it a warm afternoon.") },
            { "aetherSkyguardKael", DefArt("aetherSkyguardKael", "Skyguard Kael", "guardRook", Down, false,
                "The Westwind Gate leads to the Skydrift Archipelago. The wind bridges are sealed for now.", "Storm rifts tore the outer isles apart. Nobody crosses until the bridges hold again.\n(Skydrift Archipelago: coming soon)") },
            // Oakhaven's blacksmith (world-map-2 step 1): same look as the carpenter, a hammer at the forge.
            { "harborNoelle", Def("harborNoelle", "Noelle", Down, false,
                "A warming potion for the road? I brew these with winter berries.") },
            { "harborFinn", Def("harborFinn", "Finn", Down, false,
                "The morning boat brought fresh gear. Take a look!") },
            { "smithBram", DefArt("smithBram", "Bram", "carpenterBrol", Down, false,
                "Steel and leather, nothing fancy, but it holds an edge.", "Oakhaven forges plain gear. Good enough until you see higher country.") },
        };

        static NpcDef Def(string id, string name, int facing, bool questGiver, params string[] lines)
        {
            return new NpcDef { Id = id, Name = name, Art = id, Facing = facing, QuestGiver = questGiver, Lines = lines };
        }

        /// <summary>Same as Def, but reusing another villager's sprite sheet / face (no new art drawn for this NPC).</summary>
        static NpcDef DefArt(string id, string name, string art, int facing, bool questGiver, params string[] lines)
        {
            return new NpcDef { Id = id, Name = name, Art = art, Facing = facing, QuestGiver = questGiver, Lines = lines };
        }

        public static NpcDef Get(string id)
        {
            NpcDef d;
            return Defs.TryGetValue(id, out d) ? d : null;
        }
    }
}
