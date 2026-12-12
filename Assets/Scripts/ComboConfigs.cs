namespace ZenoniaProto
{
    /// <summary>Combo chains per class, copied from the web hero-stats-config.js (COMBO_CONFIG, WIZARD_COMBO_CONFIG, MECHANIC_COMBO_CONFIG).</summary>
    public static class ComboConfigs
    {
        // Knockback (7th number) 2026-11-15, chosen with ChatGPT (docs/reference/combo-knockback-chatgpt.md; user: every hit shoved the monster so it
        // never hit back): hits 1-3 never push (0), only the finisher does. Finisher push = knockback x 1.35 x 0.17 s, about Warrior 25, Fighter 22,
        // Assassin 14, Wizard 18, Mechanic 20, Cleric 16 units; a crit no longer doubles it. Shared with the server: rebuild it.
        // Warrior 2026-11-20 .. 12-06: one 400 ms lock slash, 1.75x on one monster (4.375x per second).
        // Warrior 2026-12-07 (ChatGPT "Thiết kế combo RPG 2D", docs/reference/combat/basic-combo-design-chatgpt.txt, user approved Warrior first): a
        // 4-hit chain where EVERY hit cleaves. It still locks a monster (Rpg/LockTargetRules, HeroController.LockTarget.cs: reach 12 + slack 4 to its
        // body edge, AttackChase walks him there) and turns to it; the blow then hits every live monster in a fan from the chest toward it
        // (Rpg/CleaveRules): 100 / 120 / 100 / 160 degrees, radius 24 / 24 / 26 / 32 to the body edge (1 tile = 16). The locked one takes 100 %,
        // the others 75 %, at most 6 monsters a hit. No knockback on any hit (the old combo's push made him chase monsters).
        // Steps 320 / 320 / 360 / 600 ms = 1.6 s a chain; the blow at 30 % of each step (the 8-frame "attack" art's impact frame f4 sits at 120/400 of
        // WarriorSlashFeel's table, which scales with the step). Damage 1.4 / 1.4 / 1.75 / 2.45 = 7.0x per 1.6 s = 4.375x per second on one target,
        // exactly the old single slash (1.75x / 0.4 s): single-target DPS unchanged, crowds take more. Hit-stop (the picture holding the impact frame,
        // never a global freeze) 35 / 40 / 45 / 75 ms; camera kick 1.5-2 px on hits 1-3, 4 px for 120 ms on hit 4 (own hits only).
        // Chain window 900 ms, input buffer 180 ms (CleaveRules); a skill resets the chain to hit 1. Shared with the server: rebuild it.
        // Combo feel pass 2026-12-08 (user: attacks looked boring next to the unityorigin branch): hit 4 pushes again, short (knockback 26 x 1.35 x
        // 0.17 s = ~6 units, away from the hero, cancels the monster's windup) and gets the finisher impact; its kick 5 px / 150 ms.
        public static readonly ComboHit[] WarriorHits =
        {
            new ComboHit(96f, 72f, 152f, 1.4f, 12f, 32f, 0f, 4f, 1.5f, null, 1, new CleaveDef(100f, 24f, 0.75f, 6, 35f, 1.5f, 70f)),
            new ComboHit(96f, 72f, 152f, 1.4f, 12f, 32f, 0f, 4f, 1.5f, null, 1, new CleaveDef(120f, 24f, 0.75f, 6, 40f, 1.8f, 75f)),
            new ComboHit(108f, 81f, 171f, 1.75f, 12f, 32f, 0f, 4f, 1.5f, null, 1, new CleaveDef(100f, 26f, 0.75f, 6, 45f, 2f, 80f)),
            new ComboHit(180f, 135f, 285f, 2.45f, 12f, 32f, 26f, 4f, 1.5f, null, 1, new CleaveDef(160f, 32f, 0.75f, 6, 75f, 5f, 150f)),
        };

        // Battlemage gauntlet combo (09/12/2026, user chose option D: docs/reference/wizard-redesign/attack-vfx-preview-D-gauntlets.png, ChatGPT's hybrid):
        // every hit is a punch; a monster within 0.4 H (PunchReach 10 units of flight, the fist still at arm's length) takes the direct punch +20 %
        // and a short stagger (push 10 -> ~2 units, cancels its windup); beyond, the punch launches an ice blast reaching 0.9 / 1.2 / 1.6 H
        // (H ~ 26 units: flights 24 / 32 / 42 from the hand, the hand is 12 ahead of the body). Hit 4 "Băng Chấn" slams the ground: a circular ice
        // shockwave round the hero (r 40), knockback 78 kept (finisher push ~18 units, ComboKnockbackTests). Timing / damage as the old staff combo.
        // 09/12 user: "attack range của battlemage đang gần quá" -> blasts 5 / 5.4 / 5.75 m (80 / 86 / 92 units, was 24 / 32 / 42; hit 1 >= the 80-unit stand-off of AutoBattle / ClickMove for ranged classes), slam r 48 (was 40):
        // a mid-range brawler, under the Mechanic (5.5-6 m) and the Archer (7-7.5 m). Shared with the server: rebuild it.
        // 10/12 user: "đường đạn đang bay nhanh quá làm cho tui ko biết cái gì bay ra" -> ChatGPT combo v2 ("Astral Frost Combo",
        // docs/reference/vfx-hybrid-recipe/battlemage-combo-v2/design-chatgpt.md): blasts slower and slower 260 / 260 / 280 -> 200 / 180 / 160 u/s
        // (full reach in 400 / 478 / 575 ms, several shots in the air at once), reach unchanged. The hit lands later; step timing / DPS unchanged.
        // Shared with the server: rebuild it.
        // 10/12 user: "đồng nhất kích thước cú đấm ... kích thước của attack 2 cho mọi cú đấm trừ combo" -> hits 1-3 share hit 2's hit box (13) and scale
        // (was 12 / 13 / 15); and "sửa lại đòn attack 4 combo nó ko đánh lan ra xung quanh nữa mà sẽ là 1 đợt sóng đi thẳng tới trước dính tới những con
        // đằng sau" -> hit 4 is no longer the slam round the hero (r 48 burst centred on the feet, knockback away from him) but ChatGPT's "Glacial
        // Breakwave" (same design chat, docs/reference/vfx-hybrid-recipe/battlemage-combo-v2/breakwave-design-chatgpt.md): ONE ice wave leaving the
        // muzzle (12 ahead) straight along the aim, flying 84 units (reach 96 from the hero, ChatGPT; hit 3 ends at 104) at 210 u/s (400 ms; ChatGPT
        // said 764 u/s to fit the 110 ms active window, overruled: the user rejected unreadably fast shots), PIERCING: every live monster its oriented
        // box (10 deep along the flight x 30 wide, Rpg/PierceWaveRules) touches takes the hit once, 2.2x each, pushed along the wave (knockback 78 =
        // ~18 units). Step timing (180 / 110 / 350 ms) and multiplier unchanged: one target takes what the slam dealt, a line takes it on each.
        // Shared with the server: rebuild it.
        public const string FrostShardSprite = "frostShard", GlacierSpikesSprite = "glacierSpikes"; // painted wizard-v4 rows (no-shader fallback only)
        public const string PunchSprite1 = "bmPunch1", PunchSprite2 = "bmPunch2", PunchSprite3 = "bmPunch3", WaveSprite = "bmWave";
        const float PunchReach = 10f, PunchBonus = 1.2f, PunchStagger = 10f;
        // 10/12 r2 (user: "làn sóng cao cao lên, coi sóng gì nhỏ xíu vậy"; the wave is now drawn 2.7 H tall): ChatGPT widened the box to match the
        // bigger picture, 10 x 30 -> 12 deep x 34 wide (never past 36: it would catch monsters off the lane). Shared with the server: rebuild it.
        public const float WaveSpeed = 158f, WaveRange = 84f, WaveDepth = 12f, WaveWidth = 54f; // width 34 -> 54 (user 10/12: monsters right beside the wave path must be hit too)
        // 10/12 user "chỉnh cả 4 attack chậm lại, đạn bay lẹ quá": then "giảm 1/4 so với nãy thôi": -25 % of the old speeds: punches 200/180/160 -> 150/135/120 u/s, wave 210 -> 158 u/s (reach unchanged)
        static readonly BoltDef IcePunch1 = new BoltDef(150f, 80f, PunchSprite1, 0.9f, 13f, 13f, 0f, null, null, BoltStyle.Arcane, PunchReach, PunchBonus, PunchStagger);
        static readonly BoltDef IcePunch2 = new BoltDef(135f, 86f, PunchSprite2, 0.9f, 13f, 13f, 0f, null, null, BoltStyle.Arcane, PunchReach, PunchBonus, PunchStagger);
        static readonly BoltDef IcePunch3 = new BoltDef(120f, 92f, PunchSprite3, 0.9f, 13f, 13f, 0f, null, null, BoltStyle.Arcane, PunchReach, PunchBonus, PunchStagger);
        static readonly BoltDef IceWave = new BoltDef(WaveSpeed, WaveRange, WaveSprite, 1.3f, WaveDepth, WaveWidth, 0f, null, null, BoltStyle.Arcane, 0f, 1f, 0f, true); // W = depth along the flight, H = width across (pierce)
        public static readonly ComboHit[] WizardHits =
        {
            new ComboHit(100f, 80f, 170f, 1.2f, 0f, 0f, 0f, 0f, 1f, IcePunch1),
            new ComboHit(100f, 80f, 170f, 1.35f, 0f, 0f, 0f, 0f, 1f, IcePunch2),
            new ComboHit(100f, 80f, 170f, 1.5f, 0f, 0f, 0f, 0f, 1f, IcePunch3),
            new ComboHit(180f, 110f, 350f, 2.2f, 0f, 0f, 78f, 0f, 1f, IceWave),
        };

        // Mechanic: two fast bullets, one big bullet (hit 3, both pistols at once), then a plasma cannon blast (AoE r24) with a muzzle flash on every shot.
        // 2026-11-08: the bullets leave the middle of the body (RangedAimRules.BoltOrigin), 12 units behind the old muzzle point, so their range carries
        // those 12 (70 -> 82) and the shot still reaches as far ahead of the hero. The cannon shot (hit 4) too since the same day (65 -> 77; its ~3x shell starts small at the
        // body and grows, MechanicCannonBlastFx.BoltFlightScale, so it does not cover him). Hit 3 used to be a bullet plus a no-damage tracer from the
        // other pistol; it is now one bullet, 1.8x on screen with a 14 unit hit box, and keeps the hit's 1.05 (the pair's total), so the DPS is unchanged.
        // Approved board (same day, later): every shot leaves the gun muzzle (RangedAimRules.MechanicBoltOrigin) and flies Range minus the muzzle's lead
        // over the body point, so these ranges still count from the body and end where they did.
        // Role split 2026-11-26 (ChatGPT "Ragnarok Và Đạo Chúa", user approved): Mechanic = artillery / area control, basic range 5.5-6.5 m
        // (1 tile = 1 m = 16 units, Map3D.M): bullets 6 m (82 -> 96), cannon 5.5 m (77 -> 88); the Archer outranges him (7-7.5 m).
        // Damage split checked by Tests/dotnet/ZenoniaSkills.Tests/ArcherMechanicRoleBalanceTests.cs. Shared with the server: rebuild it.
        public const float MechanicBulletRange = 6f * 16f, MechanicCannonRange = 5.5f * 16f;
        static readonly BoltDef Bullet = new BoltDef(340f, MechanicBulletRange, "bullet", 1f, 8f, 8f, 0f, null, "muzzleFlash", BoltStyle.Plasma);
        static readonly BoltDef BigBullet = new BoltDef(340f, MechanicBulletRange, "bullet", 1.8f, 14f, 14f, 0f, null, "muzzleFlash", BoltStyle.Plasma);
        static readonly BoltDef Plasma = new BoltDef(240f, MechanicCannonRange, "plasmaShot", 1.2f, 12f, 12f, 24f, "explosion", "muzzleFlash", BoltStyle.Plasma);
        public static readonly ComboHit[] MechanicHits =
        {
            new ComboHit(50f, 50f, 110f, 0.85f, 0f, 0f, 0f, 0f, 1f, Bullet),
            new ComboHit(50f, 50f, 110f, 0.95f, 0f, 0f, 0f, 0f, 1f, Bullet),
            new ComboHit(50f, 50f, 110f, 1.05f, 0f, 0f, 0f, 0f, 1f, BigBullet),
            new ComboHit(140f, 80f, 260f, 1.6f, 0f, 0f, 87f, 0f, 1f, Plasma),
        };

        // Assassin 2026-12-03 (user: "assasin làm attack luôn nhưng chỉ đánh 1 cái và ko cần di chuyển tới như bản cũ"; then "lock target like the
        // Warrior", bonus "như các nhân vật khác giống warrior"): ONE quick slash per press, chained by holding / pressing again, LOCKED on one
        // monster like the Warrior (HeroClassDef.LockTargetMelee: AttackChase walks her into reach, the blow hits only that monster), and NO
        // step forward / lunge (StepPx 0; the old 4-hit chain stepped 5-10 units a hit and dashed into a double-stab finisher).
        // 320 ms = 8 painted frames x 40 ms; the blow lands at the end of the 80 ms windup = frame index 2 (F3) of the one 8-frame V6.4 "attack"
        // body. Reach 10 (+ LockTargetRules.ReachSlack 4) from the chest to the monster's body edge, dagger length (Warrior sword 12). No push.
        // Damage as the Warrior's one-step chain: a flat multiplier every slash (the game calls MultiplierFor with level 1, so there is no
        // per-level finisher bonus for anyone); 1.66x = the old chain's damage per second (5.40x over 1040 ms). Shared with the server: rebuild it.
        public static readonly ComboHit[] AssassinHits =
        {
            new ComboHit(80f, 60f, 180f, 1.66f, 10f, 28f, 0f, 0f, 1.2f, null, 1),
        };

        // Fighter: jab, cross, hook, then an uppercut finisher. Shorter reach than the daggers (fists), each punch 200-210 ms, the uppercut 2.2x with a
        // heavy knockback; the hero steps into every punch (StepPx) so the combo closes the distance. Damage per second close to the Assassin's.
        public static readonly ComboHit[] FighterHits =
        {
            new ComboHit(40f, 70f, 90f, 0.95f, 20f, 22f, 0f, 7f, 0.75f),
            new ComboHit(40f, 70f, 90f, 1.05f, 22f, 24f, 0f, 8f, 0.8f),
            new ComboHit(45f, 75f, 90f, 1.2f, 24f, 28f, 0f, 8f, 0.9f),
            new ComboHit(70f, 100f, 170f, 2.2f, 26f, 28f, 95f, 12f, 1.1f),
        };

        // Cleric: light arrows (HolyArrow) with a gold pillar impact; three quick shots then a bursting one (AoE r26).
        // Board 2026-11-08 (docs/reference/cleric-basic-attack-board.png): Light Thrust, Aegis Ray (light arrow), Halo Lance (hit 3: the lance row of
        // VfxSprites "cleric-v2", picked by its sprite name; same speed, range and hit box), Judgment Bloom (holy orb bursting, r26). Timing unchanged.
        // Every shot leaves the staff crystal (Aegis Ray: the shield), RangedAimRules.ClericBoltOrigin, and flies Range minus how far that is ahead of
        // the old start (12 in front of the body), so these ranges still end where they did.
        public const string HaloLanceSprite = "haloLance";
        static readonly BoltDef ClericOrb = new BoltDef(220f, 60f, "magicBolt", 0.8f, 10f, 10f, 0f, null, null, BoltStyle.HolyArrow);
        static readonly BoltDef ClericLance = new BoltDef(220f, 60f, HaloLanceSprite, 0.8f, 10f, 10f, 0f, null, null, BoltStyle.HolyArrow);
        static readonly BoltDef ClericBurstOrb = new BoltDef(180f, 55f, "magicBolt", 1.3f, 14f, 14f, 26f, "arcaneBurst", null, BoltStyle.HolyArrow);
        public static readonly ComboHit[] ClericHits =
        {
            new ComboHit(70f, 60f, 130f, 0.85f, 0f, 0f, 0f, 0f, 1f, ClericOrb),
            new ComboHit(70f, 60f, 130f, 1.0f, 0f, 0f, 0f, 0f, 1f, ClericOrb),
            new ComboHit(70f, 60f, 130f, 1.1f, 0f, 0f, 0f, 0f, 1f, ClericLance),
            new ComboHit(130f, 80f, 250f, 1.6f, 0f, 0f, 70f, 0f, 1f, ClericBurstOrb),
        };

        // Archer (Asteria Ranger V3, 2026-11-26): one bow shot per step on the 8-frame "attack" body (draw, hold, release, follow-through).
        // The arrow leaves at the end of the windup = attack frame f5 (windup = 5/8 of the step), where the string hand opens (f3-f4 full draw;
        // read on docs/reference/character-v3/archer-v3/check/archer-attack-8dir.png). Hits 1-2 are single arrows, hit 3 a heavier charged arrow with a push.
        // Role split 2026-11-26 (ChatGPT "Ragnarok Và Đạo Chúa", user approved): Archer = mobile precision DPS. Faster steps, 480 -> 360 ms
        // (45 ms per painted frame, windup 300 -> 225 so the release stays on f5), multipliers raised so one target / a boss takes ~10-15 % more
        // than from the Mechanic; range 7 m (charged arrow 7.5 m) from the body (1 tile = 1 m = 16 units, Map3D.M; arrows leave
        // RangedAimRules.MuzzleAhead in front, so Range = reach - MuzzleAhead). Checked by ArcherMechanicRoleBalanceTests. Shared with the server: rebuild it.
        public const string ArrowSprite = "arrow";
        public const float ArcherArrowReach = 7f * 16f, ArcherPowerArrowReach = 7.5f * 16f;
        static readonly BoltDef Arrow = new BoltDef(380f, ArcherArrowReach - Rpg.RangedAimRules.MuzzleAhead, ArrowSprite, 1f, 8f, 8f, 0f, null, null, BoltStyle.Arrow);
        static readonly BoltDef PowerArrow = new BoltDef(440f, ArcherPowerArrowReach - Rpg.RangedAimRules.MuzzleAhead, ArrowSprite, 1.35f, 12f, 12f, 0f, null, null, BoltStyle.Arrow);
        public static readonly ComboHit[] ArcherHits =
        {
            new ComboHit(225f, 45f, 90f, 1.05f, 0f, 0f, 0f, 0f, 1f, Arrow),
            new ComboHit(225f, 45f, 90f, 1.2f, 0f, 0f, 0f, 0f, 1f, Arrow),
            new ComboHit(225f, 45f, 90f, 1.8f, 0f, 0f, 40f, 0f, 1f, PowerArrow),
        };
    }
}
