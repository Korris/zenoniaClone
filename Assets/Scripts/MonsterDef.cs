using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Stat block copied from the web monster-definitions (speed px/s, ranges px, times ms).</summary>
    public sealed class MonsterDef
    {
        public readonly string Sheet;       // Resources/Sprites/monsters/<Sheet>.png (+ "-attack"); also the monster TYPE id (loot, quests, cards)
        /// <summary>Path under Resources/Sprites/monsters/ when the art sits in a sub-folder (Taurus: "taurus/tauCloverSlime/tauCloverSlime"); null = Sheet.</summary>
        public string SheetFile;
        public string File { get { return SheetFile ?? Sheet; } }
        public readonly string Name;
        public readonly float Atk, Def, Speed;
        readonly float hpBase;
        /// <summary>Max HP. An event boss (IsWanted) takes the WantedHpScale test override (--wanted-hp-scale, 1 in production); no other monster does.</summary>
        public float Hp { get { return IsWanted ? hpBase * WantedHpScale : hpBase; } }
        public static float WantedHpScale = 1f;
        public readonly float AggroRange, LeashRange, AttackRange, WindupMs, CooldownMs;
        public readonly float HitW, HitH;
        public readonly float BodyHeightUnits; // painted body height, for the HP bar (web bodyHeight px / 8)
        public readonly int ItemLevel;
        public float RenderScale = 1f;         // boss draws larger (web renderScale)
        public bool Stationary;                // web stationaryUntilAggro: waits at its post until the hero comes close
        public bool IsBoss;
        /// <summary>Taurus rule (BIBLE XII): after losing the target past its leash it walks home taking no damage and is at full HP on arrival (set for every `tau*` sheet).</summary>
        public readonly bool ResetOnReturn;
        public bool IsWanted;                  // daily Wanted Boss (event raid boss): behaves like a boss (HP bar, stationary, no shoving) but is not the map boss: no boss flags, own respawn clock (WantedBossSpawn)
        /// <summary>A map / dungeon boss with telegraphed skills (Rpg.WantedSkillTable.For(Sheet)) like the event bosses: same Telegraph / Execute states,
        /// cast bar and enraged badge, but it stays the map's own boss (no Wanted credit, board or route). First: Ambercap Warden, Rootburrow (21/11/2026).</summary>
        public bool SkillBoss;
        /// <summary>Runs the boss skill AI and its client display (event bosses and skill bosses).</summary>
        public bool UsesSkills { get { return IsWanted || SkillBoss; } }
        public int WalkCellPx = 192, AttackCellPx = 256; // sheet cell sizes; event bosses draw 384 / 512 cells at doubled pixels per unit (Monster.LoadSheets)
        public string FallbackSheet;           // existing sheet drawn (tinted) until Resources/Sprites/monsters/<Sheet>.png lands; see Monster.LoadSheets
        public Color FallbackTint = Color.white;
        public Rpg.MonsterRangedProfile Ranged; // null = melee. Set = stops at its range and fires a projectile when the windup ends (Monster.Ranged.cs); AttackRange is then unused
        /// <summary>Weapon swing look of a melee monster (pose pacing round the strike, Mesh Trail, impact; Monster.Swing.cs, 05/12/2026); null = the old even 4-frame pacing.</summary>
        public MonsterSwingStyle Swing;

        public MonsterDef(string name, string sheet, float hp, float atk, float def, float speed, int itemLevel, float aggro = 70f, float leash = 150f,
            float attackRange = 12f, float windupMs = 350f, float cooldownMs = 1200f, float hitW = 12f, float hitH = 10f, float bodyHeightPx = 152f)
        {
            // Farm balance: double health for every monster, including bosses, on both authority and client.
            Name = name; Sheet = sheet; ResetOnReturn = sheet.StartsWith("tau"); hpBase = hp * 2f; Atk = atk; Def = def; Speed = speed; ItemLevel = itemLevel;
            AggroRange = aggro; LeashRange = leash; AttackRange = attackRange; WindupMs = windupMs; CooldownMs = cooldownMs;
            HitW = hitW; HitH = hitH;
            BodyHeightUnits = bodyHeightPx / GameConfig.FramePpu;
        }

        // web monster-definitions.js (Frost Hollow block) + asset-atlas-hd-monsters.js bodyHeight. World Map 2.0 step 1 (13/11/2026): frost slime is Frost Hollow's own Lv11 (its old valley); ice goblin
        // and spectral wolf now sit at Frostfang Den's Lv16-20 band (they also seed Frost Hollow's old valley and south-west outer zone, so those pockets show the Den's level too). Frostfang King,
        // Frost Hollow's own boss, is Lv15. All four recomputed from the same curve at their new level, keeping each one's old role factor (see Wanted() below for the frozen pre-rebalance basis).
        public static readonly MonsterDef FrostSlime = new MonsterDef("Frost Slime", "frostSlime", 256f, 47f, 12f, 30f, 11, hitH: 8f, bodyHeightPx: 104f);
        public static readonly MonsterDef IceGoblin = new MonsterDef("Ice Goblin", "iceGoblin", 366f, 67f, 17f, 44f, 16, bodyHeightPx: 152f);
        public static readonly MonsterDef SpectralWolf = new MonsterDef("Spectral Wolf", "spectralWolf", 339f, 68f, 6f, 62f, 18, aggro: 95f, cooldownMs: 900f, hitW: 14f, hitH: 8f, bodyHeightPx: 156f);
        public static readonly MonsterDef FrostfangKing = new MonsterDef("Frostfang King", "frostfangKing", 2494f, 139f, 12f, 36f, 15, aggro: 85f, leash: 120f,
            attackRange: 20f, windupMs: 650f, cooldownMs: 1500f, hitW: 22f, hitH: 14f, bodyHeightPx: 170f) { RenderScale = 1.65f, Stationary = true, IsBoss = true };

        // Amber Dunes (Lv 21-30, no boss; World Map 2.0 step 1 stretched the old Lv 21-26 band to fill the route). Frost Slime = Lv 1 and Ice Goblin = Lv 2 (their ItemLevel) give the line HP 14+22L, Atk 3+4L, Def 1+L;
        // each block takes its mid level and a role factor; the fast ones also take Spectral Wolf's low Def, speed and short cooldown.
        public static readonly MonsterDef DuneScarab = new MonsterDef("Dune Scarab", "duneScarab", 380f, 70f, 7f, 62f, 21, aggro: 95f, cooldownMs: 900f, hitH: 8f, bodyHeightPx: 102f)
            { FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.78f, 0.45f) };
        public static readonly MonsterDef SandRaider = new MonsterDef("Sand Raider", "sandRaider", 822f, 108f, 43f, 44f, 26, bodyHeightPx: 146f)
            { FallbackSheet = "iceGoblin", FallbackTint = new Color(1f, 0.82f, 0.6f) };
        public static readonly MonsterDef AmberWisp = new MonsterDef("Amber Wisp", "amberWisp", 575f, 144f, 10f, 72f, 30, aggro: 110f, leash: 170f, windupMs: 300f, cooldownMs: 850f, bodyHeightPx: 114f)
            { FallbackSheet = "spectralWolf", FallbackTint = new Color(1f, 0.72f, 0.3f) };

        // Emberfen Marsh (Lv 31-35, no boss; World Map 2.0 step 1 stretched the old Lv 28-34 band) and Sunken Reliquary (ruin wisp Lv 38, hydra boss Lv 40): the same line and role factors. The fast
        // ones take Amber Wisp's timings; Ruin Wisp is melee because the monster AI has no ranged attacks. Bosses (Frostfang Den Lv 20, Reliquary Lv 40) take the line at their level with the king's
        // HP factor (about x7) and Def factor (x0.75), the king's timings, and Atk x1.5: his Atk factor (x2.2) would two-shot a hero of that level, because the line grows faster than hero HP.
        public static readonly MonsterDef GlacierWarden = new MonsterDef("Glacier Warden", "glacierWarden", 3200f, 125f, 16f, 36f, 20, aggro: 85f, leash: 120f,
            attackRange: 20f, windupMs: 650f, cooldownMs: 1500f, hitW: 22f, hitH: 14f, bodyHeightPx: 164f) { RenderScale = 1.65f, Stationary = true, IsBoss = true, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.55f, 0.8f, 1f) };
        public static readonly MonsterDef BogSlime = new MonsterDef("Bog Slime", "bogSlime", 558f, 94f, 13f, 30f, 31, hitH: 8f, bodyHeightPx: 97f)
            { FallbackSheet = "frostSlime", FallbackTint = new Color(0.62f, 0.9f, 0.5f) };
        public static readonly MonsterDef MireToad = new MonsterDef("Mire Toad", "mireToad", 893f, 133f, 43f, 44f, 33, bodyHeightPx: 110f)
            { FallbackSheet = "iceGoblin", FallbackTint = new Color(0.6f, 0.85f, 0.45f) };
        public static readonly MonsterDef MarshStalker = new MonsterDef("Marsh Stalker", "marshStalker", 669f, 170f, 10f, 72f, 35, aggro: 110f, leash: 170f, windupMs: 300f, cooldownMs: 850f, hitW: 14f, hitH: 8f, bodyHeightPx: 144f)
            { FallbackSheet = "spectralWolf", FallbackTint = new Color(0.55f, 0.75f, 0.4f) };
        public static readonly MonsterDef RuinWisp = new MonsterDef("Ruin Wisp", "ruinWisp", 681f, 173f, 13f, 62f, 38, aggro: 95f, cooldownMs: 900f, bodyHeightPx: 119f)
            { FallbackSheet = "spectralWolf", FallbackTint = new Color(0.55f, 0.9f, 0.85f) };
        public static readonly MonsterDef MirefangHydra = new MonsterDef("Mirefang Hydra", "mirefangHydra", 6272f, 245f, 31f, 36f, 40, aggro: 95f, leash: 140f,
            attackRange: 24f, windupMs: 650f, cooldownMs: 1500f, hitW: 26f, hitH: 16f, bodyHeightPx: 166f) { RenderScale = 1.85f, Stationary = true, IsBoss = true, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.5f, 0.85f, 0.55f) };

        // Willowbrook meadow monsters (sheets from Tools/build-meadow-monsters.py), same line HP 14+22L, Atk 3+4L, Def 1+L, EXP 14L, gold L..2L+1.
        // World Map 2.1 (13/11/2026): Willowbrook is Lv 1-5 (slime 1, rabbit 3, boar 5); mantis (6) and treant (8) belong to Bramblewood Forest Lv 6-10. Same line and role factors, new level.
        // Horn Rabbit (Lv 3): low HP and Def, fast, short cooldown, like Spectral Wolf. Thorn Boar (Lv 5): heavy (HP x1.3, Atk x1.15), slower than Ice Goblin, long windup, wide hitbox, low aggro.
        public static readonly MonsterDef HornRabbit = new MonsterDef("Horn Rabbit", "hornRabbit", 64f, 14f, 1f, 64f, 3, aggro: 90f, cooldownMs: 900f, hitW: 12f, hitH: 8f, bodyHeightPx: 128f);
        public static readonly MonsterDef ThornBoar = new MonsterDef("Thorn Boar", "thornBoar", 161f, 26f, 6f, 40f, 5, aggro: 55f, attackRange: 16f, windupMs: 450f, cooldownMs: 1400f, hitW: 18f, hitH: 10f, bodyHeightPx: 180f);
        // Lv 1-10 line (World Map 2.0 step 1 pushed mantis and treant up to fill the top of the band): Meadow Slime = Frost Slime x0.9 (weak, slow). Meadow Mantis (Lv 6): fast and sharp
        // (HP x0.8, Atk x1.3, Def 2), like Spectral Wolf timings. Bramble Treant (Lv 8): tanky and slow (HP x1.8, Atk x1.3, Def x1.45), long windup and cooldown, wide hitbox; drawn 1.2x because
        // the 192 walk cell caps the sheet at about boar height (RenderScale also scales the HP bar and name position).
        public static readonly MonsterDef MeadowSlime = new MonsterDef("Meadow Slime", "meadowSlime", 32f, 6f, 1f, 28f, 1, hitH: 8f, bodyHeightPx: 112f);
        public static readonly MonsterDef MeadowMantis = new MonsterDef("Meadow Mantis", "meadowMantis", 117f, 35f, 3f, 68f, 6, aggro: 100f, cooldownMs: 900f, windupMs: 300f, hitW: 12f, hitH: 8f, bodyHeightPx: 178f);
        public static readonly MonsterDef BrambleTreant = new MonsterDef("Bramble Treant", "brambleTreant", 342f, 46f, 13f, 28f, 8, aggro: 55f, attackRange: 18f, windupMs: 650f, cooldownMs: 1700f, hitW: 22f, hitH: 14f, bodyHeightPx: 172f)
            { RenderScale = 1.2f };

        // Frost Hollow ice monsters (Lv 13-15, the large field's far side; World Map 2.0 step 1 band is now Lv 11-15), same line HP 14+22L, Atk 3+4L, Def 1+L, EXP 14L. Real sheets come later
        // (Tools/build-ice-monsters.py); until then the fallback sheet is tinted. Ice Wraith: fast and brittle (HP x0.8, Atk x1.2, Def 4) with Spectral Wolf timings. Frostbite Yeti: heavy
        // (HP x1.4, Atk x1.2, Def 9), slow, long windup, wide hitbox. Crystal Golem: tank (HP x1.8, Atk x1.1, Def 16), slowest, longest windup and cooldown. RenderScale also scales the HP bar and name position.
        public static readonly MonsterDef IceWraith = new MonsterDef("Ice Wraith", "iceWraith", 239f, 66f, 7f, 66f, 13, aggro: 100f, cooldownMs: 900f, windupMs: 300f, hitW: 12f, hitH: 8f, bodyHeightPx: 140f)
            { FallbackSheet = "spectralWolf", FallbackTint = new Color(0.7f, 0.9f, 1f) };
        public static readonly MonsterDef FrostbiteYeti = new MonsterDef("Frostbite Yeti", "frostbiteYeti", 451f, 71f, 15f, 34f, 14, aggro: 60f, attackRange: 18f, windupMs: 600f, cooldownMs: 1500f, hitW: 22f, hitH: 14f, bodyHeightPx: 176f)
            { RenderScale = 1.2f, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.95f, 0.97f, 1f) };
        public static readonly MonsterDef CrystalGolem = new MonsterDef("Crystal Golem", "crystalGolem", 620f, 69f, 26f, 26f, 15, aggro: 50f, attackRange: 18f, windupMs: 700f, cooldownMs: 1800f, hitW: 24f, hitH: 14f, bodyHeightPx: 168f)
            { RenderScale = 1.25f, FallbackSheet = "frostSlime", FallbackTint = new Color(0.45f, 0.7f, 1f) };

        // Frost Hollow lower tiers (Lv 11-13, the fields between the old valley and the deep ice; World Map 2.0 step 1 band is now Lv 11-15), same line. Snow Fox (Lv 12): fast and brittle
        // (HP x0.8, Atk x1.2, Def 2) with Spectral Wolf timings; its sheet is installed. Ice Imp (Lv 12): middle weight (Atk x1.15, Def 5), quicker than the goblin, short reach. Frost Bear
        // (Lv 13): tanky and slow (HP x1.5, Atk x1.2, Def 8), long windup and cooldown, wide hitbox, drawn 1.15x. Ice Imp and Frost Bear draw a tinted fallback sheet until their own sheets land
        // (python Tools/build-meadow-monsters.py iceImp|frostBear).
        public static readonly MonsterDef SnowFox = new MonsterDef("Snow Fox", "snowFox", 222f, 61f, 7f, 66f, 12, aggro: 100f, cooldownMs: 900f, windupMs: 300f, hitW: 12f, hitH: 8f, bodyHeightPx: 123f);
        public static readonly MonsterDef IceImp = new MonsterDef("Ice Imp", "iceImp", 278f, 59f, 13f, 50f, 12, aggro: 80f, attackRange: 14f, windupMs: 400f, cooldownMs: 1100f, hitW: 14f, hitH: 9f, bodyHeightPx: 138f);
        public static readonly MonsterDef FrostBear = new MonsterDef("Frost Bear", "frostBear", 450f, 67f, 19f, 32f, 13, aggro: 55f, attackRange: 18f, windupMs: 600f, cooldownMs: 1500f, hitW: 22f, hitH: 14f, bodyHeightPx: 178f)
            { RenderScale = 1.15f };

        // Daily Wanted Bosses (event raid bosses, WantedBoss.Rotation): big stationary monsters hit by many players at once, so HP is FIXED (never scales with the player count).
        // One table to tune: HP = WantedHpFactor x the map boss of the level band (ctor input, so the farm x2 applies to both: King 580 -> 17400 declared), Atk = WantedAtkFactor x that boss,
        // drawn WantedRenderScale (about 3 hero bodies: 164 px of a 192 cell = 20.5 units, 3 x = 61.5 = a 170 px boss body x 2.9) with a hit box and reach to match. Art lands later as
        // Sprites/monsters/<type>.png (4x4 cells of 384) + <type>-attack.png (4x4 cells of 512, feet 448 px down); until then the map boss's sheet is drawn tinted.
        public const float WantedHpFactor = 30f, WantedAtkFactor = 1.5f, WantedRenderScale = 2.5f, WantedHitW = 43f, WantedHitH = 25f, WantedAttackRange = 37f; // 2.5 hero bodies since 2026-11-17 (user OK'd matching Ragnarok Midgard Senki, where an MVP is 1.5-2 heroes; was 4.5 since 11-12, numbers ran off the screen); hit box and reach scaled with it
        /// <summary>basisHp / basisAtk / basisDef / basisSpeed are the map boss's own ctor inputs (pre-double hp), taken as a frozen snapshot: World Map 2.0 step 1 (13/11/2026) re-leveled Frostfang King
        /// and Mirefang Hydra, but the Wanted bosses must keep their old numbers ("giữ như cũ"), so each call below passes the PRE-rebalance stats of its basis boss, not the live MonsterDef (which would
        /// silently drift every time the map boss's level changes again).</summary>
        /// <summary>drawMul: picture-only size on top of WantedRenderScale (hit box, reach and every server number unchanged).</summary>
        static MonsterDef Wanted(string name, string sheet, float basisHp, float basisAtk, float basisDef, float basisSpeed, int itemLevel, Color tint, float drawMul = 1f)
        {
            return new MonsterDef(name, sheet, basisHp * WantedHpFactor, basisAtk * WantedAtkFactor, basisDef, basisSpeed, itemLevel, aggro: 110f, leash: 160f,
                attackRange: WantedAttackRange, windupMs: 800f, cooldownMs: 1800f, hitW: WantedHitW, hitH: WantedHitH, bodyHeightPx: 164f)
                { RenderScale = WantedRenderScale * drawMul, WantedDrawMul = drawMul, Stationary = true, IsBoss = true, IsWanted = true, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = tint };
        }
        /// <summary>Per-boss picture multiplier over WantedRenderScale (Wanted(..., drawMul)); kept so ApplyWantedRenderScale does not drop it.</summary>
        public float WantedDrawMul = 1f;
        /// <summary>--wanted-render-scale test hook (NetLaunchArgs): every Wanted Boss drawn `factor` x WantedRenderScale. Sets, never multiplies, so a second parse cannot compound it.</summary>
        public static void ApplyWantedRenderScale(float factor)
        {
            foreach (MonsterDef d in new[] { RimeclawTyrant, GlacialColossus, MireHydraQueen, AetherglyphOwl }) d.RenderScale = WantedRenderScale * d.WantedDrawMul * factor;
        }

        // Frozen basis (hp, atk, def, speed): Frostfang King Lv3 (580/33/3/36) and Mirefang Hydra Lv35 (5500/215/27/36) as they stood before the step 1 level rebalance; Glacier Warden did not change.
        // 2026-11-20: the crowned ice wolf Tyrant is drawn as big as the queen (user: "cho to như con hydra queen"). Picture + the foot core / melee body
        // that follow the painted height (BodyCollisionRules.FootRadius, Monster.MeleeBody); HP, damage, skill radii unchanged.
        public static readonly MonsterDef RimeclawTyrant = Wanted("Rimeclaw Tyrant", "rimeclawTyrant", 580f, 33f, 3f, 36f, 10, new Color(0.75f, 0.9f, 1f), drawMul: 2f);
        public static readonly MonsterDef GlacialColossus = Wanted("Glacial Colossus", "glacialColossus", 3200f, 125f, 16f, 36f, 25, new Color(0.4f, 0.65f, 1f));
        // 2026-11-19: the v2 queen (RO Soft Fantasy) is drawn twice the other wanted bosses (user: "to gấp 2 lần, còn nhỏ quá"; the arena is 4x since the same day). Picture only.
        public static readonly MonsterDef MireHydraQueen = Wanted("Mire Hydra Queen", "mireHydraQueen", 5500f, 215f, 27f, 36f, 40, new Color(0.45f, 0.95f, 0.5f), drawMul: 2f);
        // 2026-11-21: Rootburrow's Wanted boss in the arena at the bottom of the dark violet cave (user: the mushroom stays the map boss, "design thêm 1 con wanted
        // boss khác ở đó"). Basis between the Lv12 Ambercap Warden and the Lv20 bosses (2400 / 100 / 13 / 32), Lv20; drawn 1.4 x the Wanted scale (wings wide, the arena is 17 x 17).
        public static readonly MonsterDef AetherglyphOwl = Wanted("Aetherglyph Owl", "aetherglyphOwl", 2400f, 100f, 13f, 32f, 20, new Color(0.7f, 0.6f, 1f), drawMul: 1.4f);

        // World Map 2.1 (13/11/2026) new monsters, sheets cut by Tools/build-meadow-monsters.py. Same line HP 14+22L, Atk 3+4L, Def 1+L and the role factors already used above.
        // Bramblewood Forest (Lv 6-10, with Meadow Mantis 6 and Bramble Treant 8). Forest Wolf (Lv 7): Spectral Wolf's role (HP x0.83, Atk x0.9, low Def, fast, short cooldown).
        // Thorn Sprite (Lv 9): Ice Wraith's role (HP x0.8, Atk x1.2, fast and brittle). Thornfang Alpha (Lv 10, map boss) and Thornheart Treant (Lv 10, Rootburrow dungeon boss): the boss
        // rule of Glacier Warden / Mirefang Hydra (HP x7, Atk x1.5, Def x0.75); the wolf is the quicker one, the treant slower with a wider reach and drawn bigger (dungeon boss).
        public static readonly MonsterDef ForestWolf = new MonsterDef("Forest Wolf", "forestWolf", 139f, 28f, 3f, 62f, 7, aggro: 95f, cooldownMs: 900f, hitW: 14f, hitH: 8f, bodyHeightPx: 150f) { RenderScale = 1.1f };
        public static readonly MonsterDef ThornSprite = new MonsterDef("Thorn Sprite", "thornSprite", 170f, 47f, 3f, 66f, 9, aggro: 100f, cooldownMs: 900f, windupMs: 300f, hitW: 12f, hitH: 8f, bodyHeightPx: 142f);
        public static readonly MonsterDef ThornfangAlpha = new MonsterDef("Thornfang Alpha", "thornfangAlpha", 1638f, 65f, 8f, 44f, 10, aggro: 85f, leash: 120f,
            attackRange: 20f, windupMs: 550f, cooldownMs: 1300f, hitW: 22f, hitH: 14f, bodyHeightPx: 185f) { RenderScale = 1.65f, Stationary = true, IsBoss = true };
        public static readonly MonsterDef ThornheartTreant = new MonsterDef("Thornheart Treant", "thornheartTreant", 1638f, 65f, 8f, 28f, 10, aggro: 95f, leash: 140f,
            attackRange: 26f, windupMs: 750f, cooldownMs: 1700f, hitW: 28f, hitH: 16f, bodyHeightPx: 181f) { RenderScale = 2.0f, Stationary = true, IsBoss = true };

        // Sunbreak Foothills (Lv 16-20). Highland Ibex (Lv 16): middle weight ram (Atk x1.1), a little quicker than the goblin. Dustscale Lizard (Lv 17): fast and brittle (HP x0.8, Atk x1.2, low Def)
        // with Spectral Wolf timings. Cliff Harpy (Lv 18): feather shooter (13/11/2026, ranged like the Sand Wraith: Ranged profile, Monster.Ranged.cs), brittle (HP x0.75, Atk x1.15);
        // its Atk is unchanged from its melee days, each feather can be sidestepped. Stoneback Guardian (Lv 20): Crystal Golem's role (HP x1.8, Atk x1.1, Def x1.6), slowest, longest windup. Ridgehorn Behemoth (Lv 20, map boss): Glacier Warden's numbers.
        public static readonly MonsterDef HighlandIbex = new MonsterDef("Highland Ibex", "highlandIbex", 366f, 74f, 17f, 48f, 16, aggro: 75f, attackRange: 14f, windupMs: 400f, cooldownMs: 1200f, hitW: 16f, hitH: 10f, bodyHeightPx: 170f);
        public static readonly MonsterDef DustscaleLizard = new MonsterDef("Dustscale Lizard", "dustscaleLizard", 310f, 85f, 6f, 66f, 17, aggro: 100f, cooldownMs: 900f, windupMs: 300f, hitW: 14f, hitH: 8f, bodyHeightPx: 140f) { RenderScale = 1.15f };
        public static readonly MonsterDef CliffHarpy = new MonsterDef("Cliff Harpy", "cliffHarpy", 308f, 86f, 6f, 58f, 18, aggro: 110f, leash: 170f, attackRange: 22f, windupMs: 400f, cooldownMs: 1100f, hitW: 14f, hitH: 10f, bodyHeightPx: 165f)
            { Ranged = Rpg.MonsterRangedProfile.CliffHarpyFeather };
        public static readonly MonsterDef StonebackGuardian = new MonsterDef("Stoneback Guardian", "stonebackGuardian", 817f, 91f, 34f, 26f, 20, aggro: 50f, attackRange: 18f, windupMs: 700f, cooldownMs: 1800f, hitW: 24f, hitH: 14f, bodyHeightPx: 166f) { RenderScale = 1.4f };
        public static readonly MonsterDef RidgehornBehemoth = new MonsterDef("Ridgehorn Behemoth", "ridgehornBehemoth", 3200f, 125f, 16f, 36f, 20, aggro: 85f, leash: 120f,
            attackRange: 22f, windupMs: 650f, cooldownMs: 1500f, hitW: 24f, hitH: 14f, bodyHeightPx: 184f) { RenderScale = 1.8f, Stationary = true, IsBoss = true };

        // Scorpion Gorge (Lv 26-30, World Map 2.1 region 3). Giant Scorpion (Lv 26): the line itself (Atk x1.1), first monster past the Amber Dunes gate, like Highland Ibex. Sand Wraith (Lv 27):
        // Ice Wraith's role (HP x0.8, Atk x1.2, low Def), floats and throws a sand orb but the AI has no ranged attacks yet so it fights melee (Ruin Wisp precedent) with a slightly longer reach.
        // Rock Basilisk (Lv 28): the line again, low and quick. Dune Golem (Lv 29): Crystal Golem's role (HP x1.8, Atk x1.1, Def x1.6), slow and heavy. Dune Devourer (Lv 30, map boss):
        // Glacier Warden / Ridgehorn's boss rule (HP x7, Atk x1.5, Def x0.75), fills its tile like Ridgehorn.
        public static readonly MonsterDef GiantScorpion = new MonsterDef("Giant Scorpion", "giantScorpion", 586f, 118f, 27f, 50f, 26, aggro: 75f, attackRange: 16f, windupMs: 400f, cooldownMs: 1200f, hitW: 20f, hitH: 10f, bodyHeightPx: 150f);
        public static readonly MonsterDef SandWraith = new MonsterDef("Sand Wraith", "sandWraith", 486f, 133f, 14f, 60f, 27, aggro: 100f, attackRange: 14f, windupMs: 300f, cooldownMs: 900f, hitW: 14f, hitH: 10f, bodyHeightPx: 160f)
            { Ranged = Rpg.MonsterRangedProfile.SandWraithOrb }; // throws sand orbs like the Cliff Harpy's feathers (user, 13/11: designed as ranged)
        public static readonly MonsterDef RockBasilisk = new MonsterDef("Rock Basilisk", "rockBasilisk", 630f, 127f, 29f, 60f, 28, aggro: 80f, attackRange: 14f, windupMs: 350f, cooldownMs: 1200f, hitW: 16f, hitH: 8f, bodyHeightPx: 130f);
        public static readonly MonsterDef DuneGolem = new MonsterDef("Dune Golem", "duneGolem", 1174f, 131f, 48f, 26f, 29, aggro: 50f, attackRange: 18f, windupMs: 700f, cooldownMs: 1800f, hitW: 24f, hitH: 14f, bodyHeightPx: 178f) { RenderScale = 1.3f };
        public static readonly MonsterDef DuneDevourer = new MonsterDef("Dune Devourer", "duneDevourer", 4718f, 185f, 23f, 36f, 30, aggro: 85f, leash: 120f,
            attackRange: 22f, windupMs: 650f, cooldownMs: 1500f, hitW: 26f, hitH: 16f, bodyHeightPx: 186f) { RenderScale = 1.9f, Stationary = true, IsBoss = true };

        // Rootburrow dark dungeon boss (21/11/2026, ChatGPT "Ambercap Warden": a giant amber-capped mushroom guarding its nest, docs/reference/rootburrow-dark-25d/):
        // Lv12 on the boss rule (line HP 14+22L = 278 x7, Atk 3+4L = 51 x1.5, Def 1+L = 13 x0.75), slow tank with Thornheart's reach. Drawn from 384 / 512 cells
        // like the event bosses (twice the pixels per unit; RenderScale 2.4 reads as ~1.8 heroes in the 2.5D view, 1.8 looked hardly bigger than the hero, 21/11) and casts the four skills of WantedSkillTable.AmbercapWarden.
        // 21/11/2026 V4 (three floors): the Warden guards 3F, Lv14 (line HP 322 x7, Atk 59 x1.5, Def 15 x0.75).
        public static readonly MonsterDef AmbercapWarden = new MonsterDef("Ambercap Warden", "ambercapWarden", 2254f, 88f, 11f, 28f, 14, aggro: 95f, leash: 130f,
            attackRange: 24f, windupMs: 700f, cooldownMs: 1600f, hitW: 28f, hitH: 16f, bodyHeightPx: 164f)
            { RenderScale = 2.4f, Stationary = true, IsBoss = true, SkillBoss = true, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "thornheartTreant", FallbackTint = new Color(1f, 0.8f, 0.6f) };

        // Rootburrow 2F-3F cave dwellers (V4, 21/11/2026): the forest monsters grown in the dark, same role factors at their deeper level (line HP 14+22L,
        // Atk 3+4L, Def 1+L): Cave Mantis Lv10 (mantis role), Gloom Wolf Lv11 (wolf role), Crystal Sprite Lv12 (sprite role), Hollow Treant Lv13 (treant
        // role). No own sheets yet: the forest sheet drawn with a violet tint (FallbackSheet), the RO Soft cave look until their art lands.
        public static readonly MonsterDef CaveMantis = new MonsterDef("Cave Mantis", "caveMantis", 187f, 56f, 3f, 68f, 10, aggro: 100f, cooldownMs: 900f, windupMs: 300f, hitW: 12f, hitH: 8f, bodyHeightPx: 178f)
            { FallbackSheet = "meadowMantis", FallbackTint = new Color(0.78f, 0.7f, 1f) };
        public static readonly MonsterDef GloomWolf = new MonsterDef("Gloom Wolf", "gloomWolf", 212f, 42f, 4f, 62f, 11, aggro: 95f, cooldownMs: 900f, hitW: 14f, hitH: 8f, bodyHeightPx: 150f)
            { RenderScale = 1.1f, FallbackSheet = "forestWolf", FallbackTint = new Color(0.72f, 0.66f, 0.95f) };
        public static readonly MonsterDef CrystalSprite = new MonsterDef("Crystal Sprite", "crystalSprite", 222f, 61f, 4f, 66f, 12, aggro: 100f, cooldownMs: 900f, windupMs: 300f, hitW: 12f, hitH: 8f, bodyHeightPx: 142f)
            { FallbackSheet = "thornSprite", FallbackTint = new Color(0.8f, 0.72f, 1f) };
        public static readonly MonsterDef HollowTreant = new MonsterDef("Hollow Treant", "hollowTreant", 540f, 72f, 20f, 28f, 13, aggro: 55f, attackRange: 18f, windupMs: 650f, cooldownMs: 1700f, hitW: 22f, hitH: 14f, bodyHeightPx: 172f)
            { RenderScale = 1.25f, FallbackSheet = "brambleTreant", FallbackTint = new Color(0.74f, 0.68f, 0.96f) };

        // Taurus V4 (24/11/2026, phase 02): Clover Slime Lv1 (BIBLE MON-T01): tutorial monster, 0.65x speed, melee, strike every 2 s, aggro 2 m, leash 4.5 m. Line HP 14+22L / Atk 3+4L / Def 1+L
        // at Lv1 then x0.9 like Meadow Slime (weak). Its C01 camp is passive (Zone.Passive). Sheet from ChatGPT (Tools/build-taurus-monsters.py), 0.55 H body already drawn into the cells.
        public static readonly MonsterDef TauCloverSlime = new MonsterDef("Clover Slime", "tauCloverSlime", 64f, 6f, 1f, 20f, 1, aggro: 32f, leash: 72f, windupMs: 450f, cooldownMs: 1550f, hitH: 8f, bodyHeightPx: 90f)
            { SheetFile = "taurus/tauCloverSlime/tauCloverSlime", FallbackSheet = "frostSlime", FallbackTint = new Color(0.6f, 1f, 0.55f) };

        // Taurus V4 phase 05 (24/11/2026): the other 8 species of Clover Meadows + the field boss (BIBLE part1 VI, part3 XII). Line HP 14+22L / Atk 3+4L / Def 1+L at each species level, then a role factor; HP then tuned so a Lv-appropriate Warrior / Wizard / Cleric with the starter weapon kills in the BIBLE time-to-kill band (TaurusMeadowMonsterSpecTests, 24/11).
        // Speed = BIBLE factor x 30.8 (Slime 20 = 0.65x); aggro = metres x 16; leash by family (Slime / Rabbit / Frog 4.5 m, Mushroom / Boar / Mantis 5.5 m, Rootling / Sprite / Barkling 6.5 m);
        // windup + cooldown = the BIBLE attack interval; hit boxes per the hitbox table (feet ellipse, no ears / blades / wings). bodyHeightPx = the species share of H (164 px) already drawn into
        // the cells by Tools/build-taurus-monsters.py. Sheets live in Sprites/monsters/taurus/<id>/. Mushroom + Sprite shoot (MonsterRangedProfile.SporeShot / ThornSeed, drawn as particles).
        const string TauSheets = "taurus/";
        public static readonly MonsterDef TauHornRabbit = new MonsterDef("Horn Rabbit", "tauHornRabbit", 116f, 15f, 3f, 34f, 3, aggro: 40f, leash: 72f, windupMs: 350f, cooldownMs: 1350f, hitW: 11f, hitH: 8f, bodyHeightPx: 118f)
            { SheetFile = TauSheets + "tauHornRabbit/tauHornRabbit", FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.92f, 0.75f) };
        public static readonly MonsterDef TauReedFrog = new MonsterDef("Reed Frog", "tauReedFrog", 127f, 18f, 4f, 28f, 4, aggro: 37f, leash: 72f, windupMs: 400f, cooldownMs: 1500f, hitW: 13f, hitH: 7f, bodyHeightPx: 98f)
            { SheetFile = TauSheets + "tauReedFrog/tauReedFrog", FallbackSheet = "frostSlime", FallbackTint = new Color(0.7f, 0.85f, 0.4f) };
        public static readonly MonsterDef TauMossMushroom = new MonsterDef("Moss Mushroom", "tauMossMushroom", 180f, 21f, 3f, 20f, 5, aggro: 64f, leash: 88f, windupMs: 600f, cooldownMs: 1800f, hitW: 12f, hitH: 9f, bodyHeightPx: 123f)
            { SheetFile = TauSheets + "tauMossMushroom/tauMossMushroom", FallbackSheet = "frostSlime", FallbackTint = new Color(0.75f, 0.55f, 0.4f), Ranged = Rpg.MonsterRangedProfile.SporeShot };
        public static readonly MonsterDef TauBrambleBoar = new MonsterDef("Bramble Boar", "tauBrambleBoar", 249f, 27f, 7f, 26f, 6, aggro: 48f, leash: 88f, attackRange: 16f, windupMs: 550f, cooldownMs: 1650f, hitW: 20f, hitH: 10f, bodyHeightPx: 148f)
            { SheetFile = TauSheets + "tauBrambleBoar/tauBrambleBoar", FallbackSheet = "frostSlime", FallbackTint = new Color(0.7f, 0.45f, 0.35f) };
        public static readonly MonsterDef TauLeafMantis = new MonsterDef("Leaf Mantis", "tauLeafMantis", 207f, 36f, 4f, 32f, 7, aggro: 48f, leash: 88f, attackRange: 16f, windupMs: 300f, cooldownMs: 1200f, hitW: 11f, hitH: 8f, bodyHeightPx: 139f)
            { SheetFile = TauSheets + "tauLeafMantis/tauLeafMantis", FallbackSheet = "frostSlime", FallbackTint = new Color(0.5f, 0.9f, 0.4f) };
        public static readonly MonsterDef TauRootling = new MonsterDef("Rootling", "tauRootling", 320f, 35f, 11f, 18f, 8, aggro: 40f, leash: 104f, attackRange: 16f, windupMs: 700f, cooldownMs: 1900f, hitW: 14f, hitH: 10f, bodyHeightPx: 139f)
            { SheetFile = TauSheets + "tauRootling/tauRootling", FallbackSheet = "frostSlime", FallbackTint = new Color(0.65f, 0.5f, 0.35f) };
        public static readonly MonsterDef TauThornSprite = new MonsterDef("Thorn Sprite", "tauThornSprite", 296f, 45f, 4f, 29f, 9, aggro: 72f, leash: 104f, windupMs: 450f, cooldownMs: 1650f, hitW: 10f, hitH: 8f, bodyHeightPx: 123f)
            { SheetFile = TauSheets + "tauThornSprite/tauThornSprite", FallbackSheet = "frostSlime", FallbackTint = new Color(0.4f, 0.95f, 0.75f), Ranged = Rpg.MonsterRangedProfile.ThornSeed };
        // Ancient Barkling 1.20H = 197 px does not fit the 192 cell: the sheet holds ~186 px, RenderScale 1.06 gives 1.20H for walk AND attack alike (ChatGPT review 24/11, no redraw).
        public static readonly MonsterDef TauAncientBarkling = new MonsterDef("Ancient Barkling", "tauAncientBarkling", 471f, 47f, 16f, 17f, 10, aggro: 48f, leash: 104f, attackRange: 22f, windupMs: 800f, cooldownMs: 2000f, hitW: 22f, hitH: 14f, bodyHeightPx: 186f)
            { SheetFile = TauSheets + "tauAncientBarkling/tauAncientBarkling", RenderScale = 1.06f, FallbackSheet = "frostSlime", FallbackTint = new Color(0.6f, 0.5f, 0.35f) };
        // TAU-FB01 Brambleback Matriarch (docs/reference/world-design/taurus-field-boss-chatgpt.txt): HP 1413 (ctor; shown 2826 after the farm x2 of the ctor, the old 1500 showed "3000 / 3000") = exactly 3x the toughest common monster of the map (Ancient Barkling 471 / 942 shown; the user spec 24/11), ~3.9x a Bramble Boar at Lv9; a Lv10 solo hero needs
        // ~25 s of pure hitting (30-60 s with the dodging) per ChatGPT; Atk x1.25 of the Lv9 boar, Def x1.1, 0.9 speed, 0.9 attack rate; 2.1H tall.
        // Art (ChatGPT, landed 24/11): walk 192 + attack 256 cells in taurus/tauBramblebackMatriarch/, RenderScale 2.21 reads 2.1H (art note in docs/pending-tasks.md); the -charge / -stomp sheets are not played yet (the skill poses stay on the walk frame).
        // Skills: Bramble Charge + Thorn Stomp (WantedSkillTable.BramblebackMatriarch).
        public static readonly MonsterDef TauBramblebackMatriarch = new MonsterDef("Brambleback Matriarch", "tauBramblebackMatriarch", 1413f, 49f, 11f, 23.5f, 9, aggro: 80f, leash: 104f,
            attackRange: 30f, windupMs: 400f, cooldownMs: 2040f, hitW: 40f, hitH: 20f, bodyHeightPx: 156f)
            { SheetFile = TauSheets + "tauBramblebackMatriarch/tauBramblebackMatriarch", RenderScale = 2.21f, Stationary = true, IsBoss = true, SkillBoss = true, FallbackSheet = "frostSlime", FallbackTint = new Color(0.7f, 0.45f, 0.35f) };

        // Taurus V4 phase 06 (24/11/2026): the Ancient Root Shrine (BIBLE part2 II-III). Same line (HP 14+22L / Atk 3+4L / Def 1+L) at the dungeon level, then a role factor; the ctor doubles HP (farm rule).
        // Amber Sporeling Lv9 0.75H ranged (profile AmberSpore: a slow glowing spore, plain bolt); Rune Bark Guardian Lv10 1.30H slow tanky melee (3 stand at the gate of the sanctuary); sheets 192 / 256 cells,
        // RenderScale lifts the guardian from the cell-capped body (184 px) to 1.30H. Elder Root Guardian: below.
        public static readonly MonsterDef TauAmberSporeling = new MonsterDef("Amber Sporeling", "tauAmberSporeling", 135f, 40f, 6f, 24f, 9, aggro: 72f, leash: 104f, windupMs: 500f, cooldownMs: 1900f, hitW: 10f, hitH: 8f, bodyHeightPx: 123f)
            { SheetFile = TauSheets + "tauAmberSporeling/tauAmberSporeling", FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.8f, 0.3f), Ranged = Rpg.MonsterRangedProfile.AmberSpore };
        public static readonly MonsterDef TauRuneBarkGuardian = new MonsterDef("Rune Bark Guardian", "tauRuneBarkGuardian", 560f, 47f, 18f, 17f, 10, aggro: 48f, leash: 112f, attackRange: 24f, windupMs: 800f, cooldownMs: 2100f, hitW: 24f, hitH: 14f, bodyHeightPx: 184f)
            { SheetFile = TauSheets + "tauRuneBarkGuardian/tauRuneBarkGuardian", RenderScale = 1.16f, FallbackSheet = "frostSlime", FallbackTint = new Color(0.55f, 0.75f, 0.65f) };
        // Elder Root Guardian (story boss Lv10, 3.75H): 384 / 512 cells re-cut from the ChatGPT originals (Tools/build-taurus-monsters.py CELL_MUL) so the 3.34x draw stays sharp. Root Slam = its plain attack (windup 0.5 s),
        // Ancient Sweep + Amber Pulse + Awakening (below 30 % HP, EnrageRate 0.87 = 13 % shorter gaps) in WantedSkillTable.ElderRootGuardian. HP: solo Lv10 90-150 s (TaurusShrineMonsterSpecTests), very slow walker.
        public static readonly MonsterDef TauElderRootGuardian = new MonsterDef("Elder Root Guardian", "tauElderRootGuardian", 6200f, 52f, 14f, 15f, 10, aggro: 112f, leash: 288f,
            attackRange: 56f, windupMs: 500f, cooldownMs: 2100f, hitW: 64f, hitH: 30f, bodyHeightPx: 184f)
            { SheetFile = TauSheets + "tauElderRootGuardian/tauElderRootGuardian", RenderScale = 3.34f, Stationary = true, IsBoss = true, SkillBoss = true, WalkCellPx = 384, AttackCellPx = 512, EnrageRate = 0.87f,
              FallbackSheet = "thornheartTreant", FallbackTint = new Color(0.8f, 0.7f, 0.4f) };
        // Libra Clockwork Outskirts (05/12/2026, Lv 43-50, ChatGPT design docs/reference/world-design/clockwork-outskirts/clockwork-outskirts-design-chatgpt.txt): the same line
        // (HP 14+22L / Atk 3+4L / Def 1+L at the species level) and role factors as the legacy bands (Ruin Wisp Lv38, Mirefang Hydra Lv40). Gear Rat (V2: Ironfang Hound) Lv44 fast and frail (Spectral Wolf
        // timings, HP x0.7, Def x0.3); Rogue Automaton (V2: Chrono Sentinel) Lv46 ranged (HP x0.8, Def x0.5, slow, CogCannonOrb); Clockwork Soldier Lv48 heavy melee (HP x1.25, Atk x1.1, Def x0.9, big sword reach).
        // Clockwork Juggernaut Lv49 = the field boss (Hydra's recipe: line HP x7, Atk x1.5, Def x0.75, boss timings); 2 skills since 05/12/2026 (WantedSkillTable.ClockworkJuggernaut: Piston Quake + Furnace Beam, user: map boss = 2 skills). The ctor doubles HP (farm rule).
        // Sheets (Tools/build-taurus-monsters.py, region libra): walk 192 / attack 256 cells in Sprites/monsters/libra/<id>/; bodyHeightPx = the share of H (164 px) drawn into the cells.
        const string LibSheets = "libra/";
        // V2 05/12/2026 (user after playing: "mấy con quái vật nhìn hơi chán nhất là mấy con chuột và con robot càng cua, làm con nào trông ngầu hơn và to hơn đi"): ChatGPT redesigned both
        // (docs/reference/world-design/clockwork-outskirts/clockwork-monsters-v2-design-chatgpt.txt). Ids, wire indexes, levels, stats and camps unchanged; only the look, name, size and hit box:
        // libGearRat = Ironfang Hound (mechanical wolf, 1.10H tall, ~1.6H long, pounce / bite), libRogueAutomaton = Chrono Sentinel (hovering clockwork mage, 1.25H, arm cannon).
        // Both cut at double cells (384 / 512) like the bosses; RenderScale lifts the cell-capped body to the designed height.
        public static readonly MonsterDef LibGearRat = new MonsterDef("Ironfang Hound", "libGearRat", 690f, 170f, 14f, 62f, 44, aggro: 90f, leash: 120f, attackRange: 18f, windupMs: 300f, cooldownMs: 900f, hitW: 22f, hitH: 10f, bodyHeightPx: 135f)
            { SheetFile = LibSheets + "libGearRat/libGearRat", RenderScale = 1.33f, Swing = MonsterSwingStyle.Claw, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.85f, 0.6f, 0.35f) };
        public static readonly MonsterDef LibRogueAutomaton = new MonsterDef("Chrono Sentinel", "libRogueAutomaton", 820f, 187f, 24f, 30f, 46, aggro: 96f, leash: 130f, windupMs: 500f, cooldownMs: 1700f, hitW: 16f, hitH: 10f, bodyHeightPx: 177f)
            { SheetFile = LibSheets + "libRogueAutomaton/libRogueAutomaton", RenderScale = 1.16f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.6f, 0.85f, 0.9f), Ranged = Rpg.MonsterRangedProfile.CogCannonOrb };
        public static readonly MonsterDef LibClockworkSoldier = new MonsterDef("Clockwork Soldier", "libClockworkSoldier", 1338f, 215f, 44f, 36f, 48, aggro: 80f, leash: 130f, attackRange: 20f, windupMs: 650f, cooldownMs: 1500f, hitW: 16f, hitH: 10f, bodyHeightPx: 187f)
            { SheetFile = LibSheets + "libClockworkSoldier/libClockworkSoldier", RenderScale = 1.04f, Swing = MonsterSwingStyle.Spear, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.7f, 0.7f, 0.8f) };
        public static readonly MonsterDef LibClockworkJuggernaut = new MonsterDef("Clockwork Juggernaut", "libClockworkJuggernaut", 7644f, 298f, 37f, 26f, 49, aggro: 100f, leash: 160f,
            attackRange: 30f, windupMs: 700f, cooldownMs: 1700f, hitW: 40f, hitH: 20f, bodyHeightPx: 170f)
            { SheetFile = LibSheets + "libClockworkJuggernaut/libClockworkJuggernaut", RenderScale = 2.71f, Stationary = true, IsBoss = true, SkillBoss = true, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.85f, 0.7f, 0.45f) };

        // Libra Hall of Judgement (05/12/2026, dungeon behind Clockwork's NW arch, ChatGPT design docs/reference/world-design/hall-of-judgement/hall-of-judgement-design-chatgpt.txt): three NEW
        // species, one per level (user: no species at several levels), all big (1.5-1.9H), same line (HP 14+22L / Atk 3+4L / Def 1+L) and role factors as Clockwork. Oathbreaker Knight Lv47
        // aggressive greatsword melee (HP x1.1, Atk x1.1, Def x0.8, fast walker, long reach); Veilbound Justicar Lv48 hovering ranged judge (HP x0.8, Def x0.5, SoulVerdictBlade);
        // Gravestone Executioner Lv49 heavy axe melee (HP x1.45, Atk x1.2, slow, longest reach, slow windup). Aegis Arbiter Lv50 = the dungeon boss (Juggernaut's recipe: line HP x7,
        // Atk x1.5, Def x0.75), plain attack = its sword swing; its 5 skills in WantedSkillTable.AegisArbiter (phases at 70 % / 30 %, EnrageRate 0.8 = +20 % pace in the last phase). ChatGPT in-game review (8,6/10): Executioner drawn 15 % and the boss 10 % above the tool's RenderScale (1.68 / 2.69) so the size steps read (its 5 skills of the design are not in WantedSkillTable yet). The ctor doubles HP (farm rule).
        // Sheets: Tools/build-taurus-monsters.py (region libra, double cells 384 / 512 like the Clockwork V2 pair; RenderScale lifts the cell-capped body to the designed height).
        public static readonly MonsterDef LibOathbreakerKnight = new MonsterDef("Oathbreaker Knight", "libOathbreakerKnight", 1153f, 210f, 38f, 44f, 47, aggro: 88f, leash: 130f, attackRange: 24f, windupMs: 500f, cooldownMs: 1400f, hitW: 20f, hitH: 12f, bodyHeightPx: 180f)
            { SheetFile = LibSheets + "libOathbreakerKnight/libOathbreakerKnight", RenderScale = 1.37f, Swing = MonsterSwingStyle.Greatsword, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.6f, 0.6f, 0.7f) };
        public static readonly MonsterDef LibVeilboundJusticar = new MonsterDef("Veilbound Justicar", "libVeilboundJusticar", 856f, 195f, 25f, 30f, 48, aggro: 96f, leash: 130f, windupMs: 550f, cooldownMs: 1700f, hitW: 18f, hitH: 12f, bodyHeightPx: 171f)
            { SheetFile = LibSheets + "libVeilboundJusticar/libVeilboundJusticar", RenderScale = 1.68f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.7f, 0.55f, 0.9f), Ranged = Rpg.MonsterRangedProfile.SoulVerdictBlade };
        public static readonly MonsterDef LibGravestoneExecutioner = new MonsterDef("Gravestone Executioner", "libGravestoneExecutioner", 1583f, 239f, 50f, 28f, 49, aggro: 80f, leash: 130f, attackRange: 28f, windupMs: 700f, cooldownMs: 1800f, hitW: 24f, hitH: 14f, bodyHeightPx: 184f)
            { SheetFile = LibSheets + "libGravestoneExecutioner/libGravestoneExecutioner", RenderScale = 1.93f, Swing = MonsterSwingStyle.Greataxe, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.45f, 0.4f, 0.55f) };
        public static readonly MonsterDef LibAegisArbiter = new MonsterDef("Aegis Arbiter", "libAegisArbiter", 7798f, 305f, 38f, 24f, 50, aggro: 110f, leash: 200f,
            attackRange: 36f, windupMs: 650f, cooldownMs: 1700f, hitW: 44f, hitH: 22f, bodyHeightPx: 179f)
            { SheetFile = LibSheets + "libAegisArbiter/libAegisArbiter", RenderScale = 2.96f, Stationary = true, IsBoss = true, SkillBoss = true, EnrageRate = 0.8f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.9f, 0.85f, 0.7f) };

        // Sagittarius Galecrest Frontier (05/12/2026, first Sagittarius hunting map east of Clockwork, ChatGPT design docs/reference/world-design/galecrest-frontier/galecrest-frontier-design-chatgpt.txt):
        // three NEW species, one per level, big highland beasts / ancient wind hunters (1.6-2H), same line (HP 14+22L / Atk 3+4L / Def 1+L) and role factors as Libra. Galefang Ravager Lv51
        // horned sabre-lion (HP x0.9, Atk x1.05, Def x0.6, fast, claw swing); Windveil Huntress Lv53 masked archer (HP x0.8, Def x0.5, CrescentWindshot); Skyhorn Colossus Lv55 goat-giant with
        // a stone cleaver (HP x1.45, Atk x1.2, slow, long reach). Tempest Chieftain Lv56 = the field boss (Juggernaut's recipe: line HP x7, Atk x1.5, Def x0.75), a glaive centaur on the Crown
        // of the Gale (drawn 20 % above the tool's RenderScale, ChatGPT in-game review: the boss must tower over the Colossus; Colossus leash 100 so it does not chase up the plaza stair); 2 of its 4 designed wind skills since 05/12/2026 (WantedSkillTable.TempestChieftain: Gale Prison + Stampede, user: map boss = 2 skills). The ctor doubles HP (farm rule).
        // Sheets: Tools/build-taurus-monsters.py (region sagittarius, double cells 384 / 512 like Libra; RenderScale lifts the cell-capped body to the designed height).
        const string SagSheets = "sagittarius/";
        public static readonly MonsterDef SagGalefangRavager = new MonsterDef("Galefang Ravager", "sagGalefangRavager", 1022f, 217f, 31f, 58f, 51, aggro: 90f, leash: 130f, attackRange: 22f, windupMs: 420f, cooldownMs: 1200f, hitW: 26f, hitH: 12f, bodyHeightPx: 141f)
            { SheetFile = SagSheets + "sagGalefangRavager/sagGalefangRavager", RenderScale = 1.86f, Swing = MonsterSwingStyle.GaleClaw, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.6f, 0.5f, 0.4f) };
        public static readonly MonsterDef SagWindveilHuntress = new MonsterDef("Windveil Huntress", "sagWindveilHuntress", 944f, 215f, 27f, 32f, 53, aggro: 100f, leash: 130f, windupMs: 550f, cooldownMs: 1700f, hitW: 16f, hitH: 12f, bodyHeightPx: 188f)
            { SheetFile = SagSheets + "sagWindveilHuntress/sagWindveilHuntress", RenderScale = 1.57f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.4f, 0.8f, 0.75f), Ranged = Rpg.MonsterRangedProfile.CrescentWindshot };
        public static readonly MonsterDef SagSkyhornColossus = new MonsterDef("Skyhorn Colossus", "sagSkyhornColossus", 1775f, 268f, 56f, 30f, 55, aggro: 82f, leash: 100f, attackRange: 28f, windupMs: 650f, cooldownMs: 1800f, hitW: 24f, hitH: 14f, bodyHeightPx: 184f)
            { SheetFile = SagSheets + "sagSkyhornColossus/sagSkyhornColossus", RenderScale = 1.78f, Swing = MonsterSwingStyle.StoneCleaver, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.5f, 0.55f, 0.6f) };
        public static readonly MonsterDef SagTempestChieftain = new MonsterDef("Tempest Chieftain", "sagTempestChieftain", 8722f, 341f, 43f, 26f, 56, aggro: 110f, leash: 180f,
            attackRange: 36f, windupMs: 700f, cooldownMs: 1700f, hitW: 44f, hitH: 22f, bodyHeightPx: 173f)
            { SheetFile = SagSheets + "sagTempestChieftain/sagTempestChieftain", RenderScale = 3.2f, Stationary = true, IsBoss = true, SkillBoss = true, Swing = MonsterSwingStyle.TempestGlaive, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.55f, 0.75f, 0.75f) };

        // Sagittarius Celestial Archery Grounds (05/12/2026, the dungeon behind Galecrest's east gate, ChatGPT design docs/reference/world-design/celestial-archery-grounds/celestial-archery-grounds-design-chatgpt.txt):
        // three NEW species, one per level, celestial guardians of the old range (no horns / white fur / turquoise cloth like Galecrest), same line (HP 14+22L / Atk 3+4L / Def 1+L):
        // Ivory Halberd Sentinel Lv54 porcelain-armoured guard with a gold halberd (HP x1.1, Atk x1.1, Def x0.8, level sweep, long reach), 1.65H; Astral Quillkeeper Lv55 astronomer owl with a
        // U-shaped needle launcher (HP x0.8, Def x0.5, AstralNeedle), 1.45H; Zephyr Bastion Lv56 floating white-stone guardian with two shield arms (HP x1.45, Atk x1.2, slow, shield slam), 1.95H.
        // Asterion, the Celestial Ballista Lv57 = the dungeon boss (Arbiter's recipe: line HP x7, Atk x1.5, Def x0.75), a four-legged living ballista, 2.8H tall / 3.5H wide; plain attack = a
        // ballista bolt (AsterionBolt), exactly 2 skills (WantedSkillTable.Asterion: Celestial Arrowfall + Heaven's Piercer), a light enrage below 30 % (EnrageRate 0.85). The ctor doubles HP.
        public static readonly MonsterDef SagIvoryHalberdSentinel = new MonsterDef("Ivory Halberd Sentinel", "sagIvoryHalberdSentinel", 1322f, 241f, 44f, 40f, 54, aggro: 90f, leash: 130f, attackRange: 26f, windupMs: 480f, cooldownMs: 1300f, hitW: 20f, hitH: 12f, bodyHeightPx: 182f)
            { SheetFile = SagSheets + "sagIvoryHalberdSentinel/sagIvoryHalberdSentinel", RenderScale = 1.48f, Swing = MonsterSwingStyle.HalberdSweep, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.95f, 0.9f, 0.8f) };
        public static readonly MonsterDef SagAstralQuillkeeper = new MonsterDef("Astral Quillkeeper", "sagAstralQuillkeeper", 979f, 223f, 28f, 32f, 55, aggro: 104f, leash: 130f, windupMs: 560f, cooldownMs: 1700f, hitW: 20f, hitH: 12f, bodyHeightPx: 184f)
            { SheetFile = SagSheets + "sagAstralQuillkeeper/sagAstralQuillkeeper", RenderScale = 1.29f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.55f, 0.6f, 0.75f), Ranged = Rpg.MonsterRangedProfile.AstralNeedle };
        public static readonly MonsterDef SagZephyrBastion = new MonsterDef("Zephyr Bastion", "sagZephyrBastion", 1807f, 272f, 57f, 28f, 56, aggro: 82f, leash: 110f, attackRange: 28f, windupMs: 650f, cooldownMs: 1800f, hitW: 26f, hitH: 14f, bodyHeightPx: 173f)
            { SheetFile = SagSheets + "sagZephyrBastion/sagZephyrBastion", RenderScale = 1.85f, Swing = MonsterSwingStyle.ShieldSlam, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.85f, 0.85f, 0.85f) };
        public static readonly MonsterDef SagAsterion = new MonsterDef("Asterion", "sagAsterion", 8876f, 347f, 44f, 24f, 57, aggro: 120f, leash: 200f,
            attackRange: 36f, windupMs: 700f, cooldownMs: 1800f, hitW: 52f, hitH: 24f, bodyHeightPx: 166f)
            { SheetFile = SagSheets + "sagAsterion/sagAsterion", RenderScale = 2.77f, Stationary = true, IsBoss = true, SkillBoss = true, EnrageRate = 0.85f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.9f, 0.85f, 0.7f), Ranged = Rpg.MonsterRangedProfile.AsterionBolt };

        // Cancer Lunar Reef Temple (05/12/2026, the sunken coral dungeon, ChatGPT design docs/reference/world-design/lunar-reef-temple/lunar-reef-temple-design-chatgpt.txt): three NEW sea
        // species, one per level, three silhouettes (an upright shell, a coiled eel, a crawling crustacean), same line (HP 14+22L / Atk 3+4L / Def 1+L) and role factors as before:
        // Pearl Guardian Lv24 stubborn clam (HP x1.25, Def x1.1, slow, "Shell Clap" swing), 1.4H; Moon Eel Lv25 hovering eel (HP x0.8, Def x0.5, PearlPulse: a chain of hollow pressure
        // rings), 1.7H; Coralback Lobster Lv26 hot-headed lobster (HP x1.45, Atk x1.2, Def x0.9, slow, "Reef Crusher" claw slam), 1.9H. Mooncarapace Lv27 = the dungeon boss (Asterion's
        // recipe: line HP x7, Atk x1.5, Def x0.75), a temple crab with a crescent nacre shell, 2.8H; plain attack "Crescent Claw" (a wide claw sweep), exactly 2 skills
        // (WantedSkillTable.Mooncarapace: Lunar Undertow + Moonclaw Eclipse), no phase / enrage (ChatGPT: a farm dungeon). The ctor doubles HP (farm rule).
        // Sheets: Tools/build-taurus-monsters.py (region cancer, double cells 384 / 512; RenderScale lifts the cell-capped body to the designed height).
        const string CanSheets = "cancer/";
        public static readonly MonsterDef CanPearlGuardian = new MonsterDef("Pearl Guardian", "canPearlGuardian", 678f, 99f, 28f, 26f, 24, aggro: 72f, leash: 120f, attackRange: 22f, windupMs: 300f, cooldownMs: 1300f, hitW: 20f, hitH: 12f, bodyHeightPx: 184f)
            { SheetFile = CanSheets + "canPearlGuardian/canPearlGuardian", RenderScale = 1.25f, Swing = MonsterSwingStyle.ShellClap, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.85f, 0.85f) };
        public static readonly MonsterDef CanMoonEel = new MonsterDef("Moon Eel", "canMoonEel", 451f, 103f, 13f, 32f, 25, aggro: 96f, leash: 120f, windupMs: 400f, cooldownMs: 1700f, hitW: 16f, hitH: 12f, bodyHeightPx: 174f)
            { SheetFile = CanSheets + "canMoonEel/canMoonEel", RenderScale = 1.61f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.6f, 0.55f, 0.9f), Ranged = Rpg.MonsterRangedProfile.PearlPulse };
        public static readonly MonsterDef CanCoralbackLobster = new MonsterDef("Coralback Lobster", "canCoralbackLobster", 850f, 128f, 24f, 28f, 26, aggro: 80f, leash: 120f, attackRange: 28f, windupMs: 420f, cooldownMs: 1700f, hitW: 24f, hitH: 14f, bodyHeightPx: 156f)
            { SheetFile = CanSheets + "canCoralbackLobster/canCoralbackLobster", RenderScale = 1.99f, Swing = MonsterSwingStyle.ReefCrusher, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(1f, 0.6f, 0.45f) };
        public static readonly MonsterDef CanMooncarapace = new MonsterDef("Mooncarapace", "canMooncarapace", 4256f, 167f, 21f, 22f, 27, aggro: 120f, leash: 200f,
            attackRange: 44f, windupMs: 450f, cooldownMs: 1750f, hitW: 56f, hitH: 26f, bodyHeightPx: 149f)
            { SheetFile = CanSheets + "canMooncarapace/canMooncarapace", RenderScale = 3.09f, Stationary = true, IsBoss = true, SkillBoss = true, Swing = MonsterSwingStyle.CrescentClaw, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.85f, 0.8f, 0.95f) };

        // XIII Ophiuchus "The Forgotten Realm" (06/12/2026, endgame Lv90; user: "thêm 1 agent làm các map cuối tinh vệ 13 và cả quái"; ChatGPT design
        // docs/reference/world-design/xiii-forgotten-realm/xiii-region-design-chatgpt.txt): six NEW species with unnatural bodies (not old monsters tinted violet), all Lv90, set apart by role.
        // Line at Lv90: HP 14+22L = 1994, Atk 3+4L = 363, Def 1+L = 91; ChatGPT's factors (Soldier = 100 %): Ruins of the First World: Forgotten Soldier (cracked porcelain warrior, broken
        // stone sword, 1.55H, melee), Memory Devourer (masked spindle with six mirror arms, 1.85H, HP x0.8 Atk x1.1, MemoryShard), Eternal Watcher (celestial stone pillar with a floating eye,
        // 2.4H, HP x2.1 Atk x1.35, slow); Nullstar Wastes: Nameless Beast (unstable shadow beast, bone mask, 1.6H tall 2.1H long, HP x1.1 Atk x1.15, fast lunge), Chronicle Guardian (floating
        // arc of stone pages round a square core, 1.9H, HP x0.9 Atk x1.25, ErasedScripture), Null Colossus (inverted triangle of five floating rock slabs round a tiny black hole, 2.7H, HP x2.6
        // Atk x1.5, very slow). Field B leashes kept short (Beast 110, Guardian 90, Colossus 70; ChatGPT in-game review 06/12: camp monsters must not chase into Worldbreaker's Rest). Worldbreaker Abomination = the Nullstar field boss (Juggernaut's recipe: line HP x7, Atk x1.5, Def x0.75), a six-limbed void beast with a dead-star core, 3.5H tall /
        // 4.8H wide, exactly 2 skills (WantedSkillTable.Worldbreaker: Worldfracture + Death of a Star). The ctor doubles HP (farm rule).
        // Sheets: Tools/build-taurus-monsters.py (region ophiuchus, double cells 384 / 512; RenderScale lifts the cell-capped body to the designed height).
        const string OphSheets = "ophiuchus/";
        public static readonly MonsterDef OphForgottenSoldier = new MonsterDef("Forgotten Soldier", "ophForgottenSoldier", 1994f, 363f, 73f, 40f, 90, aggro: 90f, leash: 130f, attackRange: 24f, windupMs: 450f, cooldownMs: 1300f, hitW: 20f, hitH: 12f, bodyHeightPx: 182f)
            { SheetFile = OphSheets + "ophForgottenSoldier/ophForgottenSoldier", RenderScale = 1.51f, Swing = MonsterSwingStyle.ShatteredBlade, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.75f, 0.76f, 0.82f) };
        public static readonly MonsterDef OphMemoryDevourer = new MonsterDef("Memory Devourer", "ophMemoryDevourer", 1595f, 399f, 46f, 32f, 90, aggro: 104f, leash: 130f, windupMs: 560f, cooldownMs: 1700f, hitW: 22f, hitH: 12f, bodyHeightPx: 184f)
            { SheetFile = OphSheets + "ophMemoryDevourer/ophMemoryDevourer", RenderScale = 1.70f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.66f, 0.6f, 0.72f), Ranged = Rpg.MonsterRangedProfile.MemoryShard };
        public static readonly MonsterDef OphEternalWatcher = new MonsterDef("Eternal Watcher", "ophEternalWatcher", 4187f, 490f, 100f, 22f, 90, aggro: 80f, leash: 110f, attackRange: 30f, windupMs: 900f, cooldownMs: 2000f, hitW: 26f, hitH: 14f, bodyHeightPx: 184f)
            { SheetFile = OphSheets + "ophEternalWatcher/ophEternalWatcher", RenderScale = 2.49f, Swing = MonsterSwingStyle.AncientPressure, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.7f, 0.7f, 0.68f) };
        public static readonly MonsterDef OphNamelessBeast = new MonsterDef("Nameless Beast", "ophNamelessBeast", 2193f, 417f, 64f, 54f, 90, aggro: 90f, leash: 110f, attackRange: 26f, windupMs: 400f, cooldownMs: 1300f, hitW: 26f, hitH: 12f, bodyHeightPx: 150f)
            { SheetFile = OphSheets + "ophNamelessBeast/ophNamelessBeast", RenderScale = 2.02f, Swing = MonsterSwingStyle.UnformLunge, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.35f, 0.32f, 0.4f) };
        public static readonly MonsterDef OphChronicleGuardian = new MonsterDef("Chronicle Guardian", "ophChronicleGuardian", 1795f, 454f, 46f, 34f, 90, aggro: 100f, leash: 90f, windupMs: 560f, cooldownMs: 1700f, hitW: 22f, hitH: 12f, bodyHeightPx: 184f)
            { SheetFile = OphSheets + "ophChronicleGuardian/ophChronicleGuardian", RenderScale = 1.79f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.68f, 0.7f, 0.74f), Ranged = Rpg.MonsterRangedProfile.ErasedScripture };
        public static readonly MonsterDef OphNullColossus = new MonsterDef("Null Colossus", "ophNullColossus", 5184f, 545f, 100f, 18f, 90, aggro: 64f, leash: 70f, attackRange: 34f, windupMs: 1100f, cooldownMs: 2200f, hitW: 30f, hitH: 16f, bodyHeightPx: 184f)
            { SheetFile = OphSheets + "ophNullColossus/ophNullColossus", RenderScale = 2.46f, Swing = MonsterSwingStyle.GravityCollapse, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.32f, 0.3f, 0.38f) };
        public static readonly MonsterDef OphWorldbreaker = new MonsterDef("Worldbreaker Abomination", "ophWorldbreaker", 13958f, 545f, 68f, 24f, 90, aggro: 120f, leash: 200f,
            attackRange: 44f, windupMs: 700f, cooldownMs: 1800f, hitW: 60f, hitH: 26f, bodyHeightPx: 160f)
            { SheetFile = OphSheets + "ophWorldbreaker/ophWorldbreaker", RenderScale = 3.70f, Stationary = true, IsBoss = true, SkillBoss = true, Swing = MonsterSwingStyle.WorldbreakerClaw, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.3f, 0.27f, 0.33f) };

        // Leo "Solara Desert, the Kingdom of the Dying Sun" (07/12/2026, Lv72-78; user approved the Leo designs and asked for them to be built; ChatGPT design
        // docs/reference/world-design/leo-solara-desert/leo-region-design-chatgpt.txt section 5, lineup Assets/ArtLibrary/maps/leo/concepts/leo-monsters-lineup-chatgpt-4.png):
        // Gilded Dunes field species, one per zone, same line (HP 14+22L / Atk 3+4L / Def 1+L) and role factors as before. Sunspine Ravager Lv72 (id leoSunfangRavager kept; redesigned 07/12 by ChatGPT from a sabre-tooth lion into a four-legged desert basilisk with obsidian back spikes and a
        // gold-tipped curled tail, because the user said it read as the same creature as the lion boss Azrakhan) (Sunfang Basin;
        // HP x0.9, Atk x1.05, Def x0.6, fast pounce, 1.8H), Dune Reaver Lv74 jackal-headed warrior with two curved greatblades (Obelisk Fields; HP x1.0, Atk x1.1, Def x0.8, wide twin sweep,
        // 2.1H), Obsidian Praetorian Lv76 obsidian guard with a lava core and a stone mace (Lion King's Necropolis; HP x1.45, Atk x1.2, Def x0.9, slow, mace slam + shock, 2.5H).
        // Azrakhan, the Gilded Tyrant Lv78 = the field boss (Juggernaut's recipe: line HP x7, Atk x1.5, Def x0.75), a four-legged war lion with a black flame mane, half-broken gold mask and a
        // sun wheel behind its shoulders, 3.4H tall / ~4.5H wide; 2 of its 4 designed skills (WantedSkillTable.Azrakhan; user: a map boss gets exactly 2 skills). The ctor doubles HP (farm rule).
        // Sheets: Tools/build-taurus-monsters.py (region leo, double cells 384 / 512; RenderScale lifts the cell-capped body to the designed height).
        const string LeoSheets = "leo/";
        public static readonly MonsterDef LeoSunfangRavager = new MonsterDef("Sunspine Ravager", "leoSunfangRavager", 1438f, 306f, 44f, 58f, 72, aggro: 90f, leash: 130f, attackRange: 24f, windupMs: 420f, cooldownMs: 1200f, hitW: 26f, hitH: 12f, bodyHeightPx: 156f)
            { SheetFile = LeoSheets + "leoSunfangRavager/leoSunfangRavager", RenderScale = 1.90f, Swing = MonsterSwingStyle.SunfangPounce, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.85f, 0.7f, 0.45f) };
        public static readonly MonsterDef LeoDuneReaver = new MonsterDef("Dune Reaver", "leoDuneReaver", 1642f, 329f, 60f, 40f, 74, aggro: 90f, leash: 130f, attackRange: 28f, windupMs: 480f, cooldownMs: 1300f, hitW: 22f, hitH: 12f, bodyHeightPx: 185f)
            { SheetFile = LeoSheets + "leoDuneReaver/leoDuneReaver", RenderScale = 1.86f, Swing = MonsterSwingStyle.ReaverTwinBlades, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.8f, 0.65f, 0.4f) };
        public static readonly MonsterDef LeoObsidianPraetorian = new MonsterDef("Obsidian Praetorian", "leoObsidianPraetorian", 2445f, 368f, 69f, 28f, 76, aggro: 80f, leash: 110f, attackRange: 32f, windupMs: 900f, cooldownMs: 2000f, hitW: 28f, hitH: 16f, bodyHeightPx: 184f)
            { SheetFile = LeoSheets + "leoObsidianPraetorian/leoObsidianPraetorian", RenderScale = 2.23f, Swing = MonsterSwingStyle.ObsidianMace, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.3f, 0.27f, 0.33f) };
        public static readonly MonsterDef LeoAzrakhan = new MonsterDef("Azrakhan, the Gilded Tyrant", "leoAzrakhan", 12110f, 473f, 59f, 24f, 78, aggro: 120f, leash: 200f,
            attackRange: 44f, windupMs: 700f, cooldownMs: 1800f, hitW: 56f, hitH: 26f, bodyHeightPx: 184f)
            { SheetFile = LeoSheets + "leoAzrakhan/leoAzrakhan", RenderScale = 3.2f, Stationary = true, IsBoss = true, SkillBoss = true, Swing = MonsterSwingStyle.TyrantClaw, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.9f, 0.7f, 0.35f) };

        // Aries Embermaw Caldera (07/12/2026, Lv68-71; ChatGPT design docs/reference/world-design/aries-embermaw-caldera/embermaw-design-chatgpt.txt section 3-4, lineup
        // Assets/ArtLibrary/monsters/aries/concepts/): four new species, same line (HP 14+22L / Atk 3+4L / Def 1+L) and role factors as the other regions. Cindercoil Pangolin Lv68
        // (volcanic pangolin, basalt scales; rolls into a spiked ball 2.5 tiles at its target; HP x1.0, Def x0.9, 1.25H), Scorchmaw Salamander Lv69 (upright lava salamander, two quick claw
        // swipes; HP x0.95, Atk x1.1, Def x0.7, fast, 1.65H), Pyrewing Moth Lv70 (giant volcanic moth, ranged: one solid glowing ember clot, EmberClotShotFx; HP x0.8, Atk x1.1, Def x0.5,
        // 1.5H with its hover), Crucible Brute Lv71 (four-armed charred brute, two-handed ground slam; HP x1.5, Atk x1.25, Def x0.9, slow, 2.05H). Magmahide Ravager Lv70 = the field boss
        // (Juggernaut's recipe: line HP x7, Atk x1.5, Def x0.75), a lava rhinoceros with a volcanic-stone horn and basalt plates on its back, 2.7H tall / ~3.8H long (design 3.1H, shrunk after ChatGPT's map review: the arena is ~12 x 8 tiles); exactly 2 skills
        // (WantedSkillTable.MagmahideRavager). The ctor doubles HP (farm rule). Sheets: Tools/build-taurus-monsters.py (region aries, double cells 384 / 512).
        const string AriSheets = "aries/";
        public static readonly MonsterDef AriCindercoilPangolin = new MonsterDef("Cindercoil Pangolin", "ariCindercoilPangolin", 1510f, 275f, 62f, 44f, 68, aggro: 90f, leash: 130f, attackRange: 26f, windupMs: 520f, cooldownMs: 1400f, hitW: 24f, hitH: 12f, bodyHeightPx: 133f)
            { SheetFile = AriSheets + "ariCindercoilPangolin/ariCindercoilPangolin", RenderScale = 1.54f, Swing = MonsterSwingStyle.PangolinRoll, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.45f, 0.3f, 0.25f) };
        public static readonly MonsterDef AriScorchmawSalamander = new MonsterDef("Scorchmaw Salamander", "ariScorchmawSalamander", 1455f, 307f, 49f, 56f, 69, aggro: 90f, leash: 130f, attackRange: 24f, windupMs: 420f, cooldownMs: 1200f, hitW: 20f, hitH: 12f, bodyHeightPx: 187f)
            { SheetFile = AriSheets + "ariScorchmawSalamander/ariScorchmawSalamander", RenderScale = 1.45f, Swing = MonsterSwingStyle.SalamanderClaws, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.8f, 0.3f, 0.2f) };
        public static readonly MonsterDef AriPyrewingMoth = new MonsterDef("Pyrewing Moth", "ariPyrewingMoth", 1243f, 311f, 36f, 34f, 70, aggro: 100f, leash: 120f, windupMs: 560f, cooldownMs: 1700f, hitW: 22f, hitH: 12f, bodyHeightPx: 142f)
            { SheetFile = AriSheets + "ariPyrewingMoth/ariPyrewingMoth", RenderScale = 1.74f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.4f, 0.25f, 0.35f), Ranged = Rpg.MonsterRangedProfile.EmberClot };
        public static readonly MonsterDef AriCrucibleBrute = new MonsterDef("Crucible Brute", "ariCrucibleBrute", 2364f, 359f, 65f, 26f, 71, aggro: 80f, leash: 110f, attackRange: 32f, windupMs: 900f, cooldownMs: 2000f, hitW: 28f, hitH: 16f, bodyHeightPx: 160f)
            { SheetFile = AriSheets + "ariCrucibleBrute/ariCrucibleBrute", RenderScale = 2.11f, Swing = MonsterSwingStyle.BruteSlam, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.3f, 0.22f, 0.2f) };
        public static readonly MonsterDef AriMagmahideRavager = new MonsterDef("Magmahide Ravager", "ariMagmahideRavager", 10878f, 425f, 53f, 24f, 70, aggro: 120f, leash: 200f,
            attackRange: 40f, windupMs: 450f, cooldownMs: 1800f, hitW: 60f, hitH: 26f, bodyHeightPx: 140f)
            { SheetFile = AriSheets + "ariMagmahideRavager/ariMagmahideRavager", RenderScale = 3.18f, Stationary = true, IsBoss = true, SkillBoss = true, Swing = MonsterSwingStyle.MagmaHornHook, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(0.4f, 0.25f, 0.2f) };

        // Sunshore Beach (13/12/2026, Lv18-26, the user's final lineup docs/reference/art-direction/beach-tone/sunshore-beach/sunshore-monsters-final-chatgpt.png):
        // same line (HP 14+22L / Atk 3+4L / Def 1+L) x a role factor; Normal = Puffle (x1), Hermit Bouncer (tanky shell: HP x1.1 Def x1.2), Coral Hopper (fast:
        // HP x0.9 Atk x1.05 Def x0.7), Tide Jelly (floating, soft: HP x0.85 Def x0.6); Elite = Mango Puffer (floating pufferfish, belly bash; replaced the Azure Bladefin 13/12 at the user's request: HP x1.3 Atk x1.2), Reef Shaman (HP x1.2
        // Atk x1.2; melee for now, no projectile of its own yet), Coconut Bruiser (slow tank: HP x1.6 Atk x1.25); boss Suncrest Colossus Lv26 on the Juggernaut
        // recipe (line HP x7, Atk x1.5, Def x0.75), no skills yet. The ctor doubles HP (farm rule). Sheets: Tools/build-sunshore-monsters.py (walk + IDLE, cells 384,
        // no attack sheet yet: the FallbackSheet only matters while the walk sheet is missing, attacks show the standing frame).
        const string SunSheets = "sunshore/";
        public static readonly MonsterDef SunSandyPuffle = new MonsterDef("Sandy Puffle", "sunSandyPuffle", 410f, 75f, 19f, 32f, 18, hitH: 8f, bodyHeightPx: 104f)
            { SheetFile = SunSheets + "sunSandyPuffle/sunSandyPuffle", WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.85f, 0.55f) };
        public static readonly MonsterDef SunHermitBouncer = new MonsterDef("Hermit Bouncer", "sunHermitBouncer", 475f, 79f, 24f, 34f, 19, hitW: 14f, hitH: 9f, bodyHeightPx: 120f)
            { SheetFile = SunSheets + "sunHermitBouncer/sunHermitBouncer", WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.6f, 0.45f) };
        public static readonly MonsterDef SunCoralHopper = new MonsterDef("Coral Hopper", "sunCoralHopper", 409f, 87f, 15f, 52f, 20, aggro: 90f, cooldownMs: 900f, hitW: 14f, hitH: 8f, bodyHeightPx: 112f)
            { SheetFile = SunSheets + "sunCoralHopper/sunCoralHopper", RenderScale = 1.07f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.9f, 0.75f, 1f) };
        public static readonly MonsterDef SunTideJelly = new MonsterDef("Tide Jelly", "sunTideJelly", 405f, 87f, 13f, 30f, 21, hitH: 10f, bodyHeightPx: 140f)
            { SheetFile = SunSheets + "sunTideJelly/sunTideJelly", WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(0.6f, 0.85f, 1f) };
        public static readonly MonsterDef SunMangoPuffer = new MonsterDef("Mango Puffer", "sunMangoPuffer", 647f, 109f, 18f, 40f, 22, aggro: 95f, attackRange: 18f, cooldownMs: 1100f, hitW: 18f, hitH: 10f, bodyHeightPx: 150f)
            { SheetFile = SunSheets + "sunMangoPuffer/sunMangoPuffer", RenderScale = 1.10f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.8f, 0.3f) };
        public static readonly MonsterDef SunReefShaman = new MonsterDef("Reef Shaman", "sunReefShaman", 624f, 114f, 19f, 34f, 23, aggro: 90f, windupMs: 450f, cooldownMs: 1400f, hitW: 14f, hitH: 10f, bodyHeightPx: 164f)
            { SheetFile = SunSheets + "sunReefShaman/sunReefShaman", WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.8f, 0.9f, 1f) };
        public static readonly MonsterDef SunCoconutBruiser = new MonsterDef("Coconut Bruiser", "sunCoconutBruiser", 867f, 124f, 25f, 26f, 24, aggro: 80f, attackRange: 18f, windupMs: 600f, cooldownMs: 1600f, hitW: 20f, hitH: 12f, bodyHeightPx: 180f)
            { SheetFile = SunSheets + "sunCoconutBruiser/sunCoconutBruiser", RenderScale = 1.15f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.8f, 0.6f, 0.4f) };
        public static readonly MonsterDef SunSuncrestColossus = new MonsterDef("Suncrest Colossus", "sunSuncrestColossus", 4102f, 160f, 20f, 20f, 26, aggro: 90f, leash: 130f,
            attackRange: 32f, windupMs: 800f, cooldownMs: 1800f, hitW: 44f, hitH: 20f, bodyHeightPx: 184f)
            { SheetFile = SunSheets + "sunSuncrestColossus/sunSuncrestColossus", RenderScale = 2.49f, Stationary = true, IsBoss = true, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(1f, 0.9f, 0.7f) };

        // Sweet Citadel map 1 (14/12/2026, Lv19-25, approved monster sheet docs/reference/art-direction/sweet-citadel-map/sweet-citadel-monster-sheet-v1.1.png,
        // ChatGPT plan sweet-citadel-plan-chatgpt.txt): same line (HP 14+22L / Atk 3+4L / Def 1+L) x a role factor like Sunshore. Normal = Pudding Puff
        // (slow bouncy blob, x1), Gingerbread Guard (sword + shield: HP x1.1 Def x1.2), Teacup Mimic (ambusher, hits hard: Atk x1.1), Macaron Hopper (fast:
        // HP x0.9 Atk x1.05 Def x0.7); Elite = Sugar Knight (HP x1.4 Atk x1.25 Def x1.2), Royal Cake Golem (slow tank: HP x1.6 Atk x1.25); boss Duchess
        // Marzipan Lv25 on the Juggernaut recipe (line HP x7, Atk x1.5, Def x0.75), no skills yet. All melee for now. Heights in H = the Astral Kin hero (user 14/12: Pudding 0.8, Macaron 0.85, Teacup 0.9, Gingerbread 1.0, Knight 1.3, Golem 1.5, Duchess 2.5)
        // (35.65 units, engine scale in sweet-citadel-master-layout-chatgpt.txt): sheets are cut at the 384 cell cap and RenderScale makes the height
        // (Tools/build-sweet-citadel-monsters.py prints RenderScale + bodyHeightPx). Not on any map yet (the map is being built): test with
        // --dummies N --dummy-types sweetGingerbreadGuard,... . The ctor doubles HP (farm rule).
        // 16/12/2026 sizes (user: "chỉnh lại cỡ quái"; ChatGPT v5-map2-rpg-critique, hero = 140 px on screen): Macaron 90-115 px, Knight 115-145, Golem 150-180,
        // Duchess 230-285. Measured on Sweet Citadel 2 (hero ~155 px): Macaron 1.19H, Knight 1.94H, Golem 2.1H, Duchess ~3.7H, so RenderScale x ~0.5-0.56
        // (after a second in-game check: Macaron 0.82, Knight 0.93, Golem 1.54, Duchess 1.98) to land mid-range (0.73H / 0.93H / 1.18H / 1.84H); hit boxes and the Duchess reach shrink with them; the Golem reach grows 20 -> 26 so its slot ring clears the hero. Pudding / Gingerbread / Teacup unchanged.
        const string SweetSheets = "sweet-citadel/";
        public static readonly MonsterDef SweetPuddingPuff = new MonsterDef("Pudding Puff", "sweetPuddingPuff", 432f, 79f, 20f, 30f, 19, hitW: 14f, hitH: 9f, bodyHeightPx: 150f)
            { SheetFile = SweetSheets + "sweetPuddingPuff/sweetPuddingPuff", RenderScale = 1.53f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.9f, 0.55f) };
        public static readonly MonsterDef SweetGingerbreadGuard = new MonsterDef("Gingerbread Guard", "sweetGingerbreadGuard", 499f, 83f, 25f, 34f, 20, attackRange: 16f, hitW: 16f, hitH: 10f, bodyHeightPx: 176f)
            { SheetFile = SweetSheets + "sweetGingerbreadGuard/sweetGingerbreadGuard", RenderScale = 1.63f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.85f, 0.6f, 0.4f) };
        public static readonly MonsterDef SweetTeacupMimic = new MonsterDef("Teacup Mimic", "sweetTeacupMimic", 476f, 96f, 22f, 30f, 21, aggro: 80f, windupMs: 420f, hitW: 16f, hitH: 10f, bodyHeightPx: 158f)
            { SheetFile = SweetSheets + "sweetTeacupMimic/sweetTeacupMimic", RenderScale = 1.62f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.85f, 0.9f) };
        public static readonly MonsterDef SweetMacaronHopper = new MonsterDef("Macaron Hopper", "sweetMacaronHopper", 448f, 96f, 16f, 52f, 22, aggro: 90f, cooldownMs: 900f, hitW: 10f, hitH: 7f, bodyHeightPx: 166f)
            { SheetFile = SweetSheets + "sweetMacaronHopper/sweetMacaronHopper", RenderScale = 0.82f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostSlime", FallbackTint = new Color(1f, 0.7f, 0.8f) };
        public static readonly MonsterDef SweetSugarKnight = new MonsterDef("Sugar Knight", "sweetSugarKnight", 728f, 119f, 29f, 36f, 23, aggro: 90f, attackRange: 20f, windupMs: 450f, cooldownMs: 1300f, hitW: 12f, hitH: 9f, bodyHeightPx: 178f)
            { SheetFile = SweetSheets + "sweetSugarKnight/sweetSugarKnight", RenderScale = 0.93f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(1f, 0.75f, 0.85f) };
        public static readonly MonsterDef SweetRoyalCakeGolem = new MonsterDef("Royal Cake Golem", "sweetRoyalCakeGolem", 867f, 124f, 25f, 26f, 24, aggro: 80f, attackRange: 26f, windupMs: 600f, cooldownMs: 1600f, hitW: 15f, hitH: 10f, bodyHeightPx: 156f)
            { SheetFile = SweetSheets + "sweetRoyalCakeGolem/sweetRoyalCakeGolem", RenderScale = 1.54f, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "iceGoblin", FallbackTint = new Color(0.9f, 0.75f, 0.6f) };
        public static readonly MonsterDef SweetDuchessMarzipan = new MonsterDef("Duchess Marzipan", "sweetDuchessMarzipan", 3948f, 155f, 20f, 20f, 25, aggro: 90f, leash: 130f,
            attackRange: 22f, windupMs: 800f, cooldownMs: 1800f, hitW: 26f, hitH: 12f, bodyHeightPx: 180f)
            { SheetFile = SweetSheets + "sweetDuchessMarzipan/sweetDuchessMarzipan", RenderScale = 1.98f, Stationary = true, IsBoss = true, WalkCellPx = 384, AttackCellPx = 512, FallbackSheet = "frostfangKing", FallbackTint = new Color(1f, 0.8f, 0.85f) };

        /// <summary>Awakening: once below 30 % HP (WantedSkillClock.EnrageHpFraction) the gaps and cooldowns of this skill boss shrink to this fraction (1 = unchanged, every other boss).</summary>
        public float EnrageRate = 1f;

        /// <summary>Wire index of a definition (Spawn message Type byte): append only, existing indices must not move.</summary>
        public static readonly MonsterDef[] All = { FrostSlime, IceGoblin, SpectralWolf, FrostfangKing, DuneScarab, SandRaider, AmberWisp, GlacierWarden, BogSlime, MireToad, MarshStalker, RuinWisp, MirefangHydra, HornRabbit, ThornBoar, MeadowSlime, MeadowMantis, BrambleTreant, IceWraith, FrostbiteYeti, CrystalGolem, SnowFox, IceImp, FrostBear, RimeclawTyrant, GlacialColossus, MireHydraQueen,
            ForestWolf, ThornSprite, ThornfangAlpha, ThornheartTreant, HighlandIbex, DustscaleLizard, CliffHarpy, StonebackGuardian, RidgehornBehemoth,
            GiantScorpion, SandWraith, RockBasilisk, DuneGolem, DuneDevourer, AmbercapWarden, AetherglyphOwl, CaveMantis, GloomWolf, CrystalSprite, HollowTreant,
            TauCloverSlime, TauHornRabbit, TauReedFrog, TauMossMushroom, TauBrambleBoar, TauLeafMantis, TauRootling, TauThornSprite, TauAncientBarkling, TauBramblebackMatriarch,
            TauAmberSporeling, TauRuneBarkGuardian, TauElderRootGuardian, // Taurus: append only (phase 06 appended the last three)
            LibGearRat, LibRogueAutomaton, LibClockworkSoldier, LibClockworkJuggernaut, // Libra Clockwork Outskirts (05/12/2026): append only
            LibOathbreakerKnight, LibVeilboundJusticar, LibGravestoneExecutioner, LibAegisArbiter, // Libra Hall of Judgement (05/12/2026): append only
            SagGalefangRavager, SagWindveilHuntress, SagSkyhornColossus, SagTempestChieftain, // Sagittarius Galecrest Frontier (05/12/2026): append only
            SagIvoryHalberdSentinel, SagAstralQuillkeeper, SagZephyrBastion, SagAsterion, // Sagittarius Celestial Archery Grounds (05/12/2026): append only
            CanPearlGuardian, CanMoonEel, CanCoralbackLobster, CanMooncarapace, // Cancer Lunar Reef Temple (05/12/2026): append only
            OphForgottenSoldier, OphMemoryDevourer, OphEternalWatcher, OphNamelessBeast, OphChronicleGuardian, OphNullColossus, OphWorldbreaker, // XIII Ophiuchus (06/12/2026): append only
            LeoSunfangRavager, LeoDuneReaver, LeoObsidianPraetorian, LeoAzrakhan, // Leo Gilded Dunes (07/12/2026): append only
            AriCindercoilPangolin, AriScorchmawSalamander, AriPyrewingMoth, AriCrucibleBrute, AriMagmahideRavager, // Aries Embermaw Caldera (07/12/2026): append only
            SunSandyPuffle, SunHermitBouncer, SunCoralHopper, SunTideJelly, SunMangoPuffer, SunReefShaman, SunCoconutBruiser, SunSuncrestColossus, // Sunshore Beach (13/12/2026): append only
            SweetPuddingPuff, SweetGingerbreadGuard, SweetTeacupMimic, SweetMacaronHopper, SweetSugarKnight, SweetRoyalCakeGolem, SweetDuchessMarzipan }; // Sweet Citadel map 1 (14/12/2026): append only
        public static int IndexOf(MonsterDef d) { return System.Array.IndexOf(All, d); }
        public static MonsterDef ByIndex(int i) { return i >= 0 && i < All.Length ? All[i] : null; }

        public static MonsterDef ByType(string type)
        {
            switch (type)
            {
                case "frostSlime": return FrostSlime;
                case "iceGoblin": return IceGoblin;
                case "spectralWolf": return SpectralWolf;
                case "frostfangKing": return FrostfangKing;
                case "duneScarab": return DuneScarab;
                case "sandRaider": return SandRaider;
                case "amberWisp": return AmberWisp;
                case "glacierWarden": return GlacierWarden;
                case "bogSlime": return BogSlime;
                case "mireToad": return MireToad;
                case "marshStalker": return MarshStalker;
                case "ruinWisp": return RuinWisp;
                case "mirefangHydra": return MirefangHydra;
                case "hornRabbit": return HornRabbit;
                case "thornBoar": return ThornBoar;
                case "meadowSlime": return MeadowSlime;
                case "meadowMantis": return MeadowMantis;
                case "brambleTreant": return BrambleTreant;
                case "iceWraith": return IceWraith;
                case "frostbiteYeti": return FrostbiteYeti;
                case "crystalGolem": return CrystalGolem;
                case "snowFox": return SnowFox;
                case "iceImp": return IceImp;
                case "frostBear": return FrostBear;
                case "rimeclawTyrant": return RimeclawTyrant;
                case "glacialColossus": return GlacialColossus;
                case "mireHydraQueen": return MireHydraQueen;
                case "forestWolf": return ForestWolf;
                case "thornSprite": return ThornSprite;
                case "thornfangAlpha": return ThornfangAlpha;
                case "thornheartTreant": return ThornheartTreant;
                case "highlandIbex": return HighlandIbex;
                case "dustscaleLizard": return DustscaleLizard;
                case "cliffHarpy": return CliffHarpy;
                case "stonebackGuardian": return StonebackGuardian;
                case "ridgehornBehemoth": return RidgehornBehemoth;
                case "giantScorpion": return GiantScorpion;
                case "sandWraith": return SandWraith;
                case "rockBasilisk": return RockBasilisk;
                case "duneGolem": return DuneGolem;
                case "duneDevourer": return DuneDevourer;
                case "ambercapWarden": return AmbercapWarden;
                case "aetherglyphOwl": return AetherglyphOwl;
                case "caveMantis": return CaveMantis;
                case "gloomWolf": return GloomWolf;
                case "crystalSprite": return CrystalSprite;
                case "hollowTreant": return HollowTreant;
                case "tauCloverSlime": return TauCloverSlime;
                case "tauHornRabbit": return TauHornRabbit;
                case "tauReedFrog": return TauReedFrog;
                case "tauMossMushroom": return TauMossMushroom;
                case "tauBrambleBoar": return TauBrambleBoar;
                case "tauLeafMantis": return TauLeafMantis;
                case "tauRootling": return TauRootling;
                case "tauThornSprite": return TauThornSprite;
                case "tauAncientBarkling": return TauAncientBarkling;
                case "tauBramblebackMatriarch": return TauBramblebackMatriarch;
                case "tauAmberSporeling": return TauAmberSporeling;
                case "tauRuneBarkGuardian": return TauRuneBarkGuardian;
                case "tauElderRootGuardian": return TauElderRootGuardian;
                case "libGearRat": return LibGearRat;
                case "libRogueAutomaton": return LibRogueAutomaton;
                case "libClockworkSoldier": return LibClockworkSoldier;
                case "libClockworkJuggernaut": return LibClockworkJuggernaut;
                case "libOathbreakerKnight": return LibOathbreakerKnight;
                case "libVeilboundJusticar": return LibVeilboundJusticar;
                case "libGravestoneExecutioner": return LibGravestoneExecutioner;
                case "libAegisArbiter": return LibAegisArbiter;
                case "sagGalefangRavager": return SagGalefangRavager;
                case "sagWindveilHuntress": return SagWindveilHuntress;
                case "sagSkyhornColossus": return SagSkyhornColossus;
                case "sagTempestChieftain": return SagTempestChieftain;
                case "sagIvoryHalberdSentinel": return SagIvoryHalberdSentinel;
                case "sagAstralQuillkeeper": return SagAstralQuillkeeper;
                case "sagZephyrBastion": return SagZephyrBastion;
                case "sagAsterion": return SagAsterion;
                case "canPearlGuardian": return CanPearlGuardian;
                case "canMoonEel": return CanMoonEel;
                case "canCoralbackLobster": return CanCoralbackLobster;
                case "canMooncarapace": return CanMooncarapace;
                case "ophForgottenSoldier": return OphForgottenSoldier;
                case "ophMemoryDevourer": return OphMemoryDevourer;
                case "ophEternalWatcher": return OphEternalWatcher;
                case "ophNamelessBeast": return OphNamelessBeast;
                case "ophChronicleGuardian": return OphChronicleGuardian;
                case "ophNullColossus": return OphNullColossus;
                case "ophWorldbreaker": return OphWorldbreaker;
                case "leoSunfangRavager": return LeoSunfangRavager;
                case "leoDuneReaver": return LeoDuneReaver;
                case "leoObsidianPraetorian": return LeoObsidianPraetorian;
                case "leoAzrakhan": return LeoAzrakhan;
                case "ariCindercoilPangolin": return AriCindercoilPangolin;
                case "ariScorchmawSalamander": return AriScorchmawSalamander;
                case "ariPyrewingMoth": return AriPyrewingMoth;
                case "ariCrucibleBrute": return AriCrucibleBrute;
                case "ariMagmahideRavager": return AriMagmahideRavager;
                case "sunSandyPuffle": return SunSandyPuffle;
                case "sunHermitBouncer": return SunHermitBouncer;
                case "sunCoralHopper": return SunCoralHopper;
                case "sunTideJelly": return SunTideJelly;
                case "sunMangoPuffer": return SunMangoPuffer;
                case "sunReefShaman": return SunReefShaman;
                case "sunCoconutBruiser": return SunCoconutBruiser;
                case "sunSuncrestColossus": return SunSuncrestColossus;
                case "sweetPuddingPuff": return SweetPuddingPuff;
                case "sweetGingerbreadGuard": return SweetGingerbreadGuard;
                case "sweetTeacupMimic": return SweetTeacupMimic;
                case "sweetMacaronHopper": return SweetMacaronHopper;
                case "sweetSugarKnight": return SweetSugarKnight;
                case "sweetRoyalCakeGolem": return SweetRoyalCakeGolem;
                case "sweetDuchessMarzipan": return SweetDuchessMarzipan;
                default: return null;
            }
        }
    }
}
