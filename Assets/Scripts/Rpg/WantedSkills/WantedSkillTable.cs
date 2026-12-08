namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// Skill tables of the daily Wanted Bosses (docs/wanted-boss-skills-design.md, ChatGPT numbers, not yet balanced). Each boss: 3 plain skills
    /// (Id 0-2) + 1 enrage skill (Id 3, Enrage = true, only once the boss is below WantedSkillClock.EnrageHpFraction). Rimeclaw Tyrant has its own
    /// art (telegraph cast rows + "rimeclawTyrant-skillN.png" impact pictures, WantedImpactArt); Glacial Colossus and Mire Hydra Queen got their cast rows on 2026-11-12; a boss without them reuses the
    /// shared telegraph pictures only (CastRow -1, no boss-specific impact picture yet) until their own art lands.
    /// </summary>
    public static class WantedSkillTable
    {
        public static readonly WantedSkillDef[] RimeclawTyrant =
        {
            new WantedSkillDef { Id = 0, Name = "Frostclaw Sweep", Hint = "A wide claw sweep. Get behind the boss.", Shape = WantedAreaShape.Cone, RadiusTiles = 4f, AngleDeg = 120f,
                TelegraphMs = 1200, CooldownMs = 9000, DamageMult = 1.5f, KnockbackTiles = 1f, CastRow = -1 },
            new WantedSkillDef { Id = 1, Name = "Broken Chain Slam", Hint = "A chain slams one hunter. Leave the red circle.", Shape = WantedAreaShape.Circle, OnPlayers = true, RadiusTiles = 2f, Count = 1,
                TelegraphMs = 1500, CooldownMs = 13000, DamageMult = 1.2f, StatusKind = StatusKind.Slow, StatusValue = 30f, StatusMs = 2000, CastRow = 0 },
            // 2026-11-12: Freeze instead of a slow (docs/wanted-boss-skills-design.md note) -- HeroController.WantedStatus.cs locks out every
            // action (move / attack / skill / dash) for StatusMs, non-stacking (max of remaining and new), no knockback while it holds.
            new WantedSkillDef { Id = 2, Name = "Frozen Ground Stomp", Hint = "The ground freezes around the boss. Back away.", Shape = WantedAreaShape.Circle, RadiusTiles = 4f,
                TelegraphMs = 1600, CooldownMs = 17000, DamageMult = 1.8f, StatusKind = StatusKind.Freeze, StatusMs = 3000, CastRow = 1 },
            new WantedSkillDef { Id = 3, Name = "Tyrant's Blizzard", Hint = "A huge blizzard. Stay in the safe lane.", Shape = WantedAreaShape.Circle, RadiusTiles = 6f, SafeArcDeg = 90f, SafeArcCount = 1,
                TelegraphMs = 2200, CooldownMs = 28000, DamageMult = 2.2f, StatusKind = StatusKind.Slow, StatusValue = 40f, StatusMs = 3000, CastRow = 2, Enrage = true },
        };

        public static readonly WantedSkillDef[] GlacialColossus =
        {
            new WantedSkillDef { Id = 0, Name = "Crystal Fissure", Hint = "A straight ice burst. Move to the side.", Shape = WantedAreaShape.Line, LengthTiles = 9f, WidthTiles = 2f,
                TelegraphMs = 1400, CooldownMs = 10000, DamageMult = 1.8f, StatusKind = StatusKind.Slow, StatusValue = 30f, StatusMs = 2000, CastRow = 0 },
            new WantedSkillDef { Id = 1, Name = "Rune Impact", Hint = "A wide frontal slam. Move out of the red area.", Shape = WantedAreaShape.Cone, RadiusTiles = 4f, AngleDeg = 100f,
                TelegraphMs = 1300, CooldownMs = 12000, DamageMult = 2.0f, KnockbackTiles = 2f, CastRow = 0 }, // same two-handed slam as the fissure
            new WantedSkillDef { Id = 2, Name = "Crystal Fall", Hint = "Multiple ice crashes. Avoid the red circles.", Shape = WantedAreaShape.Circle, OnPlayers = true, RadiusTiles = 1.5f, Count = 3,
                TelegraphMs = 1800, CooldownMs = 18000, DamageMult = 1.4f, StatusKind = StatusKind.Freeze, StatusMs = 2000, CastRow = 1 }, // 2026-11-12: freeze, not slow (the set lacked a real threat)
            new WantedSkillDef { Id = 3, Name = "Core Overload", Hint = "Massive explosion. Stay in a safe lane.", Shape = WantedAreaShape.Circle, RadiusTiles = 7f, SafeArcDeg = 60f, SafeArcCount = 2,
                TelegraphMs = 2400, CooldownMs = 30000, DamageMult = 2.5f, KnockbackTiles = 2f, CastRow = 2, Enrage = true },
        };

        public static readonly WantedSkillDef[] MireHydraQueen =
        {
            new WantedSkillDef { Id = 0, Name = "Triple Venom Breath", Hint = "A wide poison breath. Get behind the boss.", Shape = WantedAreaShape.Cone, RadiusTiles = 6f, AngleDeg = 120f,
                TelegraphMs = 1600, CooldownMs = 11000, DamageMult = 1.2f, StatusKind = StatusKind.Poison, StatusValue = 15f, StatusMs = 4000, CastRow = 0 },
            new WantedSkillDef { Id = 1, Name = "Poison Bloom", Hint = "Poison blooms under hunters. Avoid the red circles.", Shape = WantedAreaShape.Circle, OnPlayers = true, RadiusTiles = 2f, Count = 3,
                TelegraphMs = 1900, CooldownMs = 15000, DamageMult = 0.8f, StatusKind = StatusKind.Poison, StatusValue = 15f, StatusMs = 4000, CastRow = 0 }, // same venom breath pose
            new WantedSkillDef { Id = 2, Name = "Serpent Tail Crush", Hint = "The tail crushes all around. Back away.", Shape = WantedAreaShape.Circle, RadiusTiles = 4f,
                TelegraphMs = 1500, CooldownMs = 16000, DamageMult = 1.7f, KnockbackTiles = 2f, CastRow = 1 },
            new WantedSkillDef { Id = 3, Name = "Queen's Toxic Reign", Hint = "Poison rains on five hunters. Avoid the red circles.", Shape = WantedAreaShape.Circle, OnPlayers = true, RadiusTiles = 2f, Count = 5,
                TelegraphMs = 2200, CooldownMs = 30000, DamageMult = 1.5f, StatusKind = StatusKind.Poison, StatusValue = 20f, StatusMs = 5000, CastRow = 2, Enrage = true },
            // 2026-11-19 user: "cho nó 1 skill khi xài sẽ rút độc máu của người chơi". A 5th plain skill (Id 4, after the enrage one so ids stay
            // put), numbers from ChatGPT (Tay, chat 6aff091a, not balanced yet): circle 6 tiles round the boss, 2.0 s, only poisoned heroes,
            // 0.8x, poison removed, boss heals 50 % of the HP taken, capped at 2 % of its max HP per cast, 22 s cooldown.
            new WantedSkillDef { Id = 4, Name = "Venom Drain", Hint = "The queen drains poisoned hunters. Leave the circle.", Shape = WantedAreaShape.Circle, RadiusTiles = 6f,
                TelegraphMs = 2000, CooldownMs = 22000, DamageMult = 0.8f, CastRow = 0, DrainPoisoned = true, DrainHealShare = 0.5f, DrainHealCap = 0.02f },
        };

        /// <summary>
        /// Ambercap Warden, Rootburrow's dungeon boss (21/11/2026, MonsterDef.SkillBoss, not a Wanted boss): ChatGPT's four skills
        /// (docs/reference/rootburrow-dark-25d/rootburrow-dark-dungeon-art-direction-chatgpt.md section D) with the reach scaled to the boss's own body
        /// (1.8 heroes: ChatGPT's 1.8 m pulse would sit under its cap), the hall (12 x 5 tiles + corridors) and the user's 21/11 rule that boss skills stay GRAND
        /// (sizes at the top of their band, docs/sprite-rules.md rule 3). Rootline Burst is one line toward the
        /// target (the line shape is anchored at the boss here, not on players). Light FX: CaveBossLightFx + AmbercapLightCasts (particles / meshes / shaders, no sprites).
        /// Cast rows of ambercapWarden-cast.png: 0 spore puff (fan), 1 root slam (pulse + rootline), 2 cap bloom (enrage), 3 defeat.
        /// </summary>
        public static readonly WantedSkillDef[] AmbercapWarden =
        {
            new WantedSkillDef { Id = 0, Name = "Amber Pulse", Hint = "An amber ring bursts round the boss. Step out of it.", Shape = WantedAreaShape.Circle, RadiusTiles = 3.5f,
                TelegraphMs = 1300, CooldownMs = 7000, DamageMult = 1.25f, StatusKind = StatusKind.Slow, StatusValue = 25f, StatusMs = 2000, CastRow = 1 },
            new WantedSkillDef { Id = 1, Name = "Spore Fan", Hint = "A fan of spores in front. Get to the side.", Shape = WantedAreaShape.Cone, RadiusTiles = 5.5f, AngleDeg = 90f,
                TelegraphMs = 1500, CooldownMs = 10000, DamageMult = 1.4f, StatusKind = StatusKind.Poison, StatusValue = 12f, StatusMs = 3000, CastRow = 0 },
            new WantedSkillDef { Id = 2, Name = "Rootline Burst", Hint = "Roots burst along a line. Move out of it.", Shape = WantedAreaShape.Line, LengthTiles = 8f, WidthTiles = 1.8f,
                TelegraphMs = 1700, CooldownMs = 13000, DamageMult = 1.65f, KnockbackTiles = 1f, CastRow = 1 },
            new WantedSkillDef { Id = 3, Name = "Bloom of the Hollow", Hint = "The hall blooms with light. Stand in the safe lane.", Shape = WantedAreaShape.Circle, RadiusTiles = 6.5f, SafeArcDeg = 90f, SafeArcCount = 1,
                TelegraphMs = 2300, CooldownMs = 22000, DamageMult = 2.2f, StatusKind = StatusKind.Freeze, StatusMs = 1200, CastRow = 2, Enrage = true },
        };

        /// <summary>
        /// Aetherglyph Owl, Rootburrow's Wanted boss (21/11/2026, ChatGPT section B, docs/reference/rootburrow-dark-25d/): the reach at the top of its band
        /// (user: grand) and the 17 x 17 arena. Crystal Judgment is one line toward the target (lines are anchored at the boss here). Light FX:
        /// CaveBossLightFx + AetherglyphOwlLightCasts. Cast rows of aetherglyphOwl-cast.png: 0 wings folded focus (starfall), 1 wings spread (wingstorm,
        /// judgment), 2 wings arched + crown blazing (eclipse), 3 defeat.
        /// </summary>
        public static readonly WantedSkillDef[] AetherglyphOwl =
        {
            new WantedSkillDef { Id = 0, Name = "Rune Starfall", Hint = "Light falls on five hunters. Leave the red circles.", Shape = WantedAreaShape.Circle, OnPlayers = true, RadiusTiles = 2f, Count = 5,
                TelegraphMs = 1600, CooldownMs = 9000, DamageMult = 1.35f, StatusKind = StatusKind.Slow, StatusValue = 25f, StatusMs = 2000, CastRow = 0 },
            new WantedSkillDef { Id = 1, Name = "Astral Wingstorm", Hint = "A storm of wings in front. Get behind the owl.", Shape = WantedAreaShape.Cone, RadiusTiles = 7f, AngleDeg = 110f,
                TelegraphMs = 1800, CooldownMs = 13000, DamageMult = 1.65f, KnockbackTiles = 1.2f, CastRow = 1 },
            new WantedSkillDef { Id = 2, Name = "Crystal Judgment", Hint = "Crystals burst along a line. Step out of it.", Shape = WantedAreaShape.Line, LengthTiles = 10f, WidthTiles = 1.8f,
                TelegraphMs = 2000, CooldownMs = 16000, DamageMult = 1.85f, StatusKind = StatusKind.Freeze, StatusMs = 1000, CastRow = 1 },
            new WantedSkillDef { Id = 3, Name = "Eclipse of Runes", Hint = "The whole arena erupts. Stand in the safe lane.", Shape = WantedAreaShape.Circle, RadiusTiles = 8f, SafeArcDeg = 150f, SafeArcCount = 1,
                TelegraphMs = 2800, CooldownMs = 28000, DamageMult = 2.5f, StatusKind = StatusKind.Slow, StatusValue = 40f, StatusMs = 3000, CastRow = 2, Enrage = true },
        };

        /// <summary>
        /// Brambleback Matriarch, Clover Meadows field boss TAU-FB01 (ChatGPT docs/reference/world-design/taurus-field-boss-chatgpt.txt; numbers = H 20.5 units, 16 units per tile): Bramble Charge (rectangle 1.4H wide, 4H long, 1.1 s
        /// warning, locked direction, 0.5 s dash, 12 s) and Thorn Stomp (circle 1.8H round the boss, 1.4 s, 16 s). The plain melee (Heavy Tusk, 0.4 s windup) is the monster's ordinary attack. No enrage skill: Bramble Fury is a
        /// look only (the badge below 30 % HP). Cast row -1: no dedicated cast picture yet (temporary boar stand-in sheet).
        /// </summary>
        public static readonly WantedSkillDef[] BramblebackMatriarch =
        {
            new WantedSkillDef { Id = 0, Name = "Bramble Charge", Hint = "She paws the ground, then rushes in a straight line. Step to the side.", Shape = WantedAreaShape.Line, LengthTiles = 5.1f, WidthTiles = 1.8f,
                TelegraphMs = 1100, CooldownMs = 12000, DamageMult = 1.5f, KnockbackTiles = 1f, ChargeMs = 500, CastRow = -1, PoseSheetSuffix = "-charge" },
            new WantedSkillDef { Id = 1, Name = "Thorn Stomp", Hint = "She stomps and thorns burst around her. Back out of the circle.", Shape = WantedAreaShape.Circle, RadiusTiles = 2.3f,
                TelegraphMs = 1400, CooldownMs = 16000, DamageMult = 1.3f, KnockbackTiles = 1f, CastRow = -1, PoseSheetSuffix = "-stomp" },
        };

        /// <summary>
        /// Elder Root Guardian, the Ancient Root Shrine boss (ChatGPT part2 III + part3 XIII + the animation spec): Root Slam is its plain attack (MonsterDef windup 0.5 s). Ancient Sweep: cone 120 degrees, 1.2 s warning,
        /// about 10 s (9-12). Amber Pulse: circle round the body, 1.5 s, about 16 s (14-18). Awakening: once, below 30 % HP, a 1.0 s phase change (the boss stands still, the core flares, nobody is hit) after which
        /// every gap and cooldown is 13 % shorter (MonsterDef.EnrageRate 0.87, "10-15 %", damage does not grow). Radii in tiles: the boss is 3.75H tall (77 units), its arms reach 5 tiles, the pulse spans 5.5 tiles.
        /// Pose sheets: -sweep / -pulse / -awaken (F1-F2 warning, F3 impact, F4 hold).
        /// </summary>
        public static readonly WantedSkillDef[] ElderRootGuardian =
        {
            new WantedSkillDef { Id = 0, Name = "Ancient Sweep", Hint = "He spreads his huge arms and sweeps a wide fan in front of him. Slip behind or beside him.", Shape = WantedAreaShape.Cone, RadiusTiles = 5f, AngleDeg = 120f,
                TelegraphMs = 1200, CooldownMs = 10000, DamageMult = 1.5f, KnockbackTiles = 1.2f, CastRow = -1, PoseSheetSuffix = "-sweep" },
            new WantedSkillDef { Id = 1, Name = "Amber Pulse", Hint = "The amber core flares and a ring of energy bursts round his body. Run out of the circle.", Shape = WantedAreaShape.Circle, RadiusTiles = 5.5f,
                TelegraphMs = 1500, CooldownMs = 16000, DamageMult = 1.4f, KnockbackTiles = 1f, CastRow = -1, PoseSheetSuffix = "-pulse" },
            new WantedSkillDef { Id = 2, Name = "Awakening", Hint = "Below 30% HP the core blazes and he fights faster. Hold on.", Shape = WantedAreaShape.Circle, RadiusTiles = 1f,
                TelegraphMs = 1000, CooldownMs = 3600000, DamageMult = 0f, CastRow = -1, PoseSheetSuffix = "-awaken", Enrage = true, Transition = true },
        };

        /// <summary>
        /// Aegis Arbiter, the Hall of Judgement boss (Lv50, 05/12/2026; ChatGPT design docs/reference/world-design/hall-of-judgement/hall-of-judgement-design-chatgpt.txt, user: "làm skill boss luôn").
        /// Three phases: The Trial (100-70 % HP) Verdict Slash + Divine Sentence; The Judgement (below 70 %, UnlockHpFraction) adds Weight of Sin + Rain of Judgement; The Final Verdict
        /// (below 30 %, Enrage) adds Final Verdict and every gap / cooldown is 20 % shorter (MonsterDef.EnrageRate 0.8). Shapes from the design, fitted to the 24 x 14 hall round the boss's post:
        /// Verdict Slash cone 120 deg / 4.5 tiles (warning 0.9 s, the design's 0.65 s lengthened so it reads at Lv50 speeds), Divine Sentence a 2 x 12 line (1 s), Weight of Sin the half of the
        /// hall the scale tips to (circle 11 with a 180 deg safe half, 2.0 s), Rain of Judgement 5 light swords on / round the hunters (1.6-tile circles, ScatterTiles 4, 1.2 s, slow),
        /// Final Verdict nearly the whole hall but one safe lane (circle 12, 50 deg lane = ~5 tiles wide 6 tiles out, 2.8 s; Weight of Sin / Final Verdict warnings lengthened after ChatGPT's in-game review 7,4/10). Damage x the boss's Atk (305): 1.3 / 1.6 / 1.5 / 1.2 / 2.0,
        /// a little under the Rootburrow bosses because every Arbiter skill covers more ground. FX: CaveBossLightFx + AegisArbiterLightCasts (shaders / meshes / particles, no sprites).
        /// </summary>
        public static readonly WantedSkillDef[] AegisArbiter =
        {
            new WantedSkillDef { Id = 0, Name = "Verdict Slash", Hint = "He swings the judgement sword in a wide fan. Step behind or beside him.", Shape = WantedAreaShape.Cone, RadiusTiles = 4.5f, AngleDeg = 120f,
                TelegraphMs = 900, CooldownMs = 8000, DamageMult = 1.3f, KnockbackTiles = 1f, CastRow = -1 },
            new WantedSkillDef { Id = 1, Name = "Divine Sentence", Hint = "A long blade of light cuts straight ahead. Move out of the line.", Shape = WantedAreaShape.Line, LengthTiles = 12f, WidthTiles = 2f,
                TelegraphMs = 1000, CooldownMs = 12000, DamageMult = 1.6f, CastRow = -1 },
            new WantedSkillDef { Id = 2, Name = "Weight of Sin", Hint = "The scale tips and half the hall is judged. Run to the safe half.", Shape = WantedAreaShape.Circle, RadiusTiles = 11f, SafeArcDeg = 180f, SafeArcCount = 1,
                TelegraphMs = 2000, CooldownMs = 18000, DamageMult = 1.5f, CastRow = -1, UnlockHpFraction = 0.7f },
            new WantedSkillDef { Id = 3, Name = "Rain of Judgement", Hint = "Five swords of light fall on marked spots. Leave the circles.", Shape = WantedAreaShape.Circle, OnPlayers = true, RadiusTiles = 1.6f, Count = 5, ScatterTiles = 4f,
                TelegraphMs = 1200, CooldownMs = 14000, DamageMult = 1.2f, StatusKind = StatusKind.Slow, StatusValue = 30f, StatusMs = 2000, CastRow = -1, UnlockHpFraction = 0.7f },
            new WantedSkillDef { Id = 4, Name = "Final Verdict", Hint = "Judgement falls on the whole hall. Stand in the one safe lane.", Shape = WantedAreaShape.Circle, RadiusTiles = 12f, SafeArcDeg = 50f, SafeArcCount = 1,
                TelegraphMs = 2800, CooldownMs = 26000, DamageMult = 2.0f, KnockbackTiles = 1.5f, CastRow = -1, Enrage = true },
        };

        /// <summary>
        /// Clockwork Juggernaut, the Clockwork Outskirts field boss (Lv49, 05/12/2026; user: "tạm thời boss map 2 skill": a map boss gets 2 skills, ChatGPT
        /// docs/reference/world-design/boss-skill-count-chatgpt.txt: one AOE that forces a dodge + one signature). The design's moves (clockwork-outskirts-design-chatgpt.txt:
        /// "đấm đất AOE, xoay tay quét vòng, bắn tia năng lượng từ ngực"): its plain attack is the fist; Piston Quake = the ground punch, a ring of 4.5 tiles round the body
        /// (1.5 s, knockback); Furnace Beam = the signature, the red-orange chest core fires a 2.4 x 11 beam at the target (1.3 s charge, burns 3 s). No phase, no enrage.
        /// FX: CaveBossLightFx + ClockworkJuggernautLightCasts (particles / meshes / shaders, no sprites).
        /// </summary>
        public static readonly WantedSkillDef[] ClockworkJuggernaut =
        {
            new WantedSkillDef { Id = 0, Name = "Piston Quake", Hint = "Its fists pound the ground and a quake bursts round it. Back out of the circle.", Shape = WantedAreaShape.Circle, RadiusTiles = 4.5f,
                TelegraphMs = 1500, CooldownMs = 13000, DamageMult = 1.5f, KnockbackTiles = 1.5f, CastRow = -1 },
            new WantedSkillDef { Id = 1, Name = "Furnace Beam", Hint = "The chest core fires a burning beam. Step out of the line.", Shape = WantedAreaShape.Line, LengthTiles = 11f, WidthTiles = 2.4f,
                TelegraphMs = 1300, CooldownMs = 11000, DamageMult = 1.7f, StatusKind = StatusKind.Burn, StatusValue = 10f, StatusMs = 3000, CastRow = -1 },
        };

        /// <summary>
        /// Tempest Chieftain, the Galecrest Frontier field boss (Lv56 glaive centaur, 05/12/2026; user: a map boss gets 2 skills). Two of the four wind skills of its
        /// ChatGPT design (galecrest-frontier-design-chatgpt.txt): Gale Prison = the AOE that forces a dodge, a ring of wind walls (6.5 tiles) round the boss with a calm
        /// 2.5-tile eye at its feet (InnerSafeTiles: run IN, unlike every other boss circle), 1.5 s; Stampede = the signature, the centaur charges down a 3-tile corridor
        /// (1.1 s warning, 0.55 s dash, ChargeMs). Tempest Sweep is left out (its plain attack is already a wide glaive swing), Wrath of the Highlands for a later
        /// Wanted version. FX: CaveBossLightFx + TempestChieftainLightCasts (wind ribbons, dust, grass particles; no sprites, no gold / violet columns).
        /// </summary>
        public static readonly WantedSkillDef[] TempestChieftain =
        {
            new WantedSkillDef { Id = 0, Name = "Gale Prison", Hint = "A ring of wind walls closes round him. Run into the calm centre.", Shape = WantedAreaShape.Circle, RadiusTiles = 6.5f, InnerSafeTiles = 2.5f,
                TelegraphMs = 1500, CooldownMs = 14000, DamageMult = 1.4f, KnockbackTiles = 1.5f, CastRow = -1 },
            new WantedSkillDef { Id = 1, Name = "Stampede", Hint = "He paws the ground, then charges down a corridor. Step to the side.", Shape = WantedAreaShape.Line, LengthTiles = 8f, WidthTiles = 3f,
                TelegraphMs = 1100, CooldownMs = 12000, DamageMult = 1.6f, KnockbackTiles = 2f, ChargeMs = 550, CastRow = -1 },
        };

        /// <summary>
        /// Asterion, the Celestial Ballista, the Celestial Archery Grounds boss (Lv57 living four-legged ballista, 05/12/2026; user: a map / dungeon boss gets exactly 2 skills; ChatGPT design
        /// docs/reference/world-design/celestial-archery-grounds/celestial-archery-grounds-design-chatgpt.txt E). Plain attack = a ballista bolt (MonsterRangedProfile.AsterionBolt).
        /// Celestial Arrowfall = the AOE that forces a dodge: it locks one hunter's spot and a rain of arrows falls on a 3-tile circle there (1.4 s); Heaven's Piercer = the signature, the
        /// ballista charges and fires a giant star javelin down a 2 x 10 corridor through everyone on it (1.8 s; the design's 12 shortened after ChatGPT's in-game review so it stays inside the court and spares the Bastion camp next door). No phase; below 30 % a light enrage (MonsterDef.EnrageRate 0.85), no extra skill.
        /// Damage: the design's 220 % / 300 % ATK kept as ×2.2 / ×3.0 (user 05/12: "keep the design damage"; long 1.4 / 1.8 s warnings make them dodgeable). Warning wine red #A21840 / #E63B59 (not pale gold / white /
        /// sky blue: they melt into the court's ivory paving). FX: CaveBossLightFx + AsterionLightCasts (meshes / particles / shaders, no sprites).
        /// </summary>
        public static readonly WantedSkillDef[] Asterion =
        {
            new WantedSkillDef { Id = 0, Name = "Celestial Arrowfall", Hint = "It marks a hunter's spot and arrows rain down on it. Run out of the circle.", Shape = WantedAreaShape.Circle, OnPlayers = true, RadiusTiles = 3f, Count = 1,
                TelegraphMs = 1400, CooldownMs = 12000, DamageMult = 2.2f, CastRow = -1 },
            new WantedSkillDef { Id = 1, Name = "Heaven's Piercer", Hint = "The ballista charges a giant star javelin. Step out of its line.", Shape = WantedAreaShape.Line, LengthTiles = 10f, WidthTiles = 2f,
                TelegraphMs = 1800, CooldownMs = 18000, DamageMult = 3.0f, KnockbackTiles = 1.5f, CastRow = -1 },
        };

        /// <summary>
        /// Mooncarapace, the Lunar Reef Temple boss (Lv27 temple crab, 05/12/2026; user: a map / dungeon boss gets exactly 2 skills; ChatGPT design
        /// docs/reference/world-design/lunar-reef-temple/lunar-reef-temple-design-chatgpt.txt E). Plain attack = "Crescent Claw" (MonsterSwingStyle.CrescentClaw).
        /// Lunar Undertow = the AOE that forces a dodge: it raises a claw, the shell pearl lights and it slams the floor, two pressure waves run out over a 5.5-tile circle round it
        /// (1.5 s); Moonclaw Eclipse = the signature: both claws sweep two 92 deg fans of 7 tiles left and right of its facing, a 26 deg safe corridor straight ahead (and behind it)
        /// (TwinGapDeg; 1.8 s, locked on the target when the warning starts). No phase, no enrage (ChatGPT: a farm dungeon). Damage as the other dungeon bosses' ×1.6 / ×2.0 (the design's
        /// 24 % / 32 % of a Lv26 hero's HP are balance targets, not fixed-percent hits). Warnings: coral red #D84B54 a0.40 / rim #FFB0A0 and coral orange #D8793D a0.45 / rim #FFD1A0,
        /// safe corridor rim jade #A1E9C9 (they read on the deep-blue / jade sea floor). FX: CaveBossLightFx + MooncarapaceLightCasts (meshes / particles / shaders, no sprites).
        /// </summary>
        public static readonly WantedSkillDef[] Mooncarapace =
        {
            new WantedSkillDef { Id = 0, Name = "Lunar Undertow", Hint = "Its shell pearl flares and a claw slams the floor. Get out of the circle round it.", Shape = WantedAreaShape.Circle, RadiusTiles = 5.5f,
                TelegraphMs = 1500, CooldownMs = 12000, DamageMult = 1.6f, KnockbackTiles = 1f, CastRow = -1 },
            new WantedSkillDef { Id = 1, Name = "Moonclaw Eclipse", Hint = "Both claws sweep wide to its sides. Step into the gap in front of it, behind it, or out of reach.", Shape = WantedAreaShape.Cone, RadiusTiles = 7f, AngleDeg = 92f, TwinGapDeg = 26f,
                TelegraphMs = 1800, CooldownMs = 18000, DamageMult = 2.0f, CastRow = -1 },
        };

        /// <summary>
        /// Worldbreaker Abomination, the Nullstar Wastes field boss (Lv90 six-limbed void beast, XIII Ophiuchus, 06/12/2026; user: a map boss gets exactly 2 skills; ChatGPT design
        /// docs/reference/world-design/xiii-forgotten-realm/xiii-region-design-chatgpt.txt section 6). Plain attack = a front claw sweep (MonsterSwingStyle.WorldbreakerClaw).
        /// Worldfracture = the AOE that forces a dodge: both fore-claws slam down and three void cracks (8 x 2 tiles, 40 deg apart) tear open toward the target, locked when the
        /// warning shows (1.8 s, cooldown 8 s, 220 % ATK; FanLines, one hit per cast even where two cracks cross); Death of a Star = the signature: the dead-star core swells and a
        /// gravity RING (6.5 tiles, calm eye of 3 tiles at its feet: run in or run out) collapses into it (2.5 s, cooldown 16 s, 320 % ATK). The design's light pull (0.8 tile/s in the
        /// last second) is left out for now (server movement, not in the shared skill rules). No phase, no enrage. Warnings: void red #9F5368 fill / deep wine rim (they read on the
        /// pale ash-silver ground), the calm eye jade. FX: CaveBossLightFx + WorldbreakerLightCasts (meshes / particles / shaders, no sprites).
        /// </summary>
        public static readonly WantedSkillDef[] Worldbreaker =
        {
            new WantedSkillDef { Id = 0, Name = "Worldfracture", Hint = "Its fore-claws tear the ground open in three cracks. Step into a gap between them or out of reach.", Shape = WantedAreaShape.Line, LengthTiles = 8f, WidthTiles = 2f,
                FanLines = 3, FanSpreadDeg = 40f, TelegraphMs = 1800, CooldownMs = 8000, DamageMult = 2.2f, CastRow = -1 },
            new WantedSkillDef { Id = 1, Name = "Death of a Star", Hint = "The dead star in its chest swells and the ring round it collapses. Run into the calm centre or out of the ring.", Shape = WantedAreaShape.Circle, RadiusTiles = 6.5f, InnerSafeTiles = 3f,
                TelegraphMs = 2500, CooldownMs = 16000, DamageMult = 3.2f, CastRow = -1 },
        };

        /// <summary>
        /// Azrakhan, the Gilded Tyrant, the Gilded Dunes field boss (Lv78 four-legged war lion, Leo, 07/12/2026; user: a map boss gets exactly 2 skills; ChatGPT design
        /// docs/reference/world-design/leo-solara-desert/leo-region-design-chatgpt.txt section 6 lists four: Royal Rend, Tyrant's Charge, Solar Roar, Falling Suns). Plain attack = a fore-paw
        /// swipe (MonsterSwingStyle.TyrantClaw), which already covers Royal Rend's fan; Solar Roar's ring with a calm centre is the Chieftain's / Worldbreaker's mechanic, so the two kept are
        /// Tyrant's Charge = the signature: it lowers its head and charges straight down a 3-tile corridor, 10 tiles (1.2 s warning, 0.6 s dash, ChargeMs, knockback); Falling Suns = the AOE that
        /// forces a dodge: five small burning suns drop out of its sun wheel on / round the hunters (1.5-tile circles, ScatterTiles 4, 1.8 s, burn). No phase, no enrage.
        /// FX: CaveBossLightFx + AzrakhanLightCasts (meshes / particles / shaders, no sprites).
        /// </summary>
        public static readonly WantedSkillDef[] Azrakhan =
        {
            new WantedSkillDef { Id = 0, Name = "Tyrant's Charge", Hint = "He lowers his maned head, then charges straight down a corridor. Step to the side.", Shape = WantedAreaShape.Line, LengthTiles = 10f, WidthTiles = 3f,
                TelegraphMs = 1200, CooldownMs = 12000, DamageMult = 1.8f, KnockbackTiles = 2f, ChargeMs = 600, CastRow = -1 },
            new WantedSkillDef { Id = 1, Name = "Falling Suns", Hint = "Five small suns fall from his sun wheel onto marked spots. Leave the circles.", Shape = WantedAreaShape.Circle, OnPlayers = true, RadiusTiles = 1.5f, Count = 5, ScatterTiles = 4f,
                TelegraphMs = 1800, CooldownMs = 14000, DamageMult = 2.0f, StatusKind = StatusKind.Burn, StatusValue = 12f, StatusMs = 3000, CastRow = -1 },
        };

        /// <summary>
        /// Magmahide Ravager, the Embermaw Caldera field boss (Lv70 lava rhinoceros, Aries, 07/12/2026; user: a map boss gets exactly 2 skills; ChatGPT design
        /// docs/reference/world-design/aries-embermaw-caldera/embermaw-design-chatgpt.txt section 4). Plain attack = a sideways horn hook (MonsterSwingStyle.MagmaHornHook).
        /// Caldera Stampede = the dodge-sideways skill: it scrapes its hind feet, lowers the horn and charges straight down a 3-tile corridor, 6 tiles (1.8 s warning, 0.55 s dash, ChargeMs,
        /// knockback 1.5); Heart of the Volcano = the change-your-distance skill: it rears on its hind legs, its lava seams brighten, then it slams down and the whole RING (4 tiles, calm
        /// centre of 2 tiles at its feet) erupts in short magma spouts (2.6 s, cooldown 19 s). The design's "shorten the corridor at the arena edge" is left out (the charge is a warned
        /// shape, the body does not travel). ChatGPT's map review 07/12 (P0): the painted Magmaheart Arena is ~12 x 8 tiles, not the design's 22 x 18, so the 11 x 4 corridor /
        /// 7.5-tile ring (calm 3) shrank to 6 x 3 / 4 (calm 2) and the boss to 2.7H. No phase, no enrage. Warnings: hot pink #C82E69 fill / #FF447C rim (orange / gold melt into the magma), calm centre jade #16C9AE.
        /// FX: CaveBossLightFx + MagmahideRavagerLightCasts (meshes / particles / shaders, no sprites).
        /// </summary>
        public static readonly WantedSkillDef[] MagmahideRavager =
        {
            new WantedSkillDef { Id = 0, Name = "Caldera Stampede", Hint = "It scrapes the ground and lowers its horn, then charges straight down a corridor. Step to the side.", Shape = WantedAreaShape.Line, LengthTiles = 6f, WidthTiles = 3f,
                TelegraphMs = 1800, CooldownMs = 12000, DamageMult = 2.0f, KnockbackTiles = 1.5f, ChargeMs = 550, CastRow = -1 },
            new WantedSkillDef { Id = 1, Name = "Heart of the Volcano", Hint = "It rears up and its lava seams glow; the ring round it erupts. Run into the calm centre or out of the ring.", Shape = WantedAreaShape.Circle, RadiusTiles = 4f, InnerSafeTiles = 2f,
                TelegraphMs = 2600, CooldownMs = 19000, DamageMult = 3.0f, CastRow = -1 },
        };

        /// <summary>The skill table (4 skills; Mire Hydra Queen 5) of a wanted boss type, or null when it has none (every other monster).</summary>
        public static WantedSkillDef[] For(string bossType)
        {
            switch (bossType)
            {
                case "rimeclawTyrant": return RimeclawTyrant;
                case "glacialColossus": return GlacialColossus;
                case "mireHydraQueen": return MireHydraQueen;
                case "ambercapWarden": return AmbercapWarden;
                case "aetherglyphOwl": return AetherglyphOwl;
                case "tauBramblebackMatriarch": return BramblebackMatriarch;
                case "tauElderRootGuardian": return ElderRootGuardian;
                case "libAegisArbiter": return AegisArbiter;
                case "libClockworkJuggernaut": return ClockworkJuggernaut;
                case "sagTempestChieftain": return TempestChieftain;
                case "sagAsterion": return Asterion;
                case "canMooncarapace": return Mooncarapace;
                case "ophWorldbreaker": return Worldbreaker;
                case "leoAzrakhan": return Azrakhan;
                case "ariMagmahideRavager": return MagmahideRavager;
                default: return null;
            }
        }
    }
}
