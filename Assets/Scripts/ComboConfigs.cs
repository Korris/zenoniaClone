namespace ZenoniaProto
{
    /// <summary>Combo chains per class, copied from the web hero-stats-config.js (COMBO_CONFIG, WIZARD_COMBO_CONFIG, MECHANIC_COMBO_CONFIG).</summary>
    public static class ComboConfigs
    {
        // Knockback (7th number) 2026-11-15, chosen with ChatGPT (docs/reference/combo-knockback-chatgpt.md; user: every hit shoved the monster so it
        // never hit back): hits 1-3 never push (0), only the finisher does. Finisher push = knockback x 1.35 x 0.17 s, about Warrior 25, Fighter 22,
        // Assassin 14, Wizard 18, Mechanic 20, Cleric 16 units; a crit no longer doubles it. Shared with the server: rebuild it.
        // Warrior 2026-11-20 (user: no more combo, one hard lock-target slash on a single monster): ONE heavy step, chained by holding / pressing
        // again. It locks a monster (Rpg/LockTargetRules, HeroController.LockTarget.cs), turns the hero to it and damages only that monster; no
        // cleave box, no push (the target stays in reach and keeps fighting back). 400 ms per slash, 1.75x: about the old 4-hit chain's damage
        // per second on one target (5.2x over ~1.18 s). The hit lands at the end of the 120 ms windup = attack frame f1 (sword coming down).
        // Width is unused by the lock strike. Shared with the server: rebuild it.
        public static readonly ComboHit[] WarriorHits =
        {
            new ComboHit(120f, 90f, 190f, 1.75f, 12f, 32f, 0f, 4f, 1.5f), // Reach 12 (+ LockTargetRules.ReachSlack 4) = sword tip at the monster's body edge (2026-11-20; was 34)
        };

        // Ranged bolt ranges were halved on 2026-11-05 (user: the ranged classes hit from too far); shared with the server, rebuild it.
        // Wizard: caster stands still (stepPx 0); the 4th step is a slower, bigger bolt that bursts (AoE r26).
        static readonly BoltDef MagicBolt = new BoltDef(230f, 60f, "magicBolt", 0.8f, 10f, 10f, 0f, null, null, BoltStyle.Arcane);
        static readonly BoltDef ArcaneOrb = new BoltDef(180f, 55f, "magicBolt", 1.3f, 14f, 14f, 26f, "arcaneBurst", null, BoltStyle.Arcane);
        // Board 2026-11-08: hit 2 (Frost Page) is the book's frost shard. Same numbers as MagicBolt (gameplay unchanged), only its picture differs
        // (ComboProjectile.ArcaneRow plays the v3 set's shard row for this sprite name).
        public const string FrostShardSprite = "frostShard";
        static readonly BoltDef FrostShard = new BoltDef(230f, 60f, FrostShardSprite, 0.8f, 10f, 10f, 0f, null, null, BoltStyle.Arcane);
        // Combo v2 (board 2026-11-10: Crystal Thrust, Frost Sweep, Glacier Slam, Blizzard Nova): hit 3's picture is a wave of ice spikes along the
        // ground (the v4 set's spikes row, drawn upright: ComboProjectile.ArcaneRow), same numbers as the magic bolt.
        public const string GlacierSpikesSprite = "glacierSpikes";
        static readonly BoltDef GlacierSpikes = new BoltDef(230f, 60f, GlacierSpikesSprite, 0.8f, 10f, 10f, 0f, null, null, BoltStyle.Arcane);
        // 2026-11-10 (user: the hits were too fast to read with the 6 / 8-frame v2 bodies): hits 1-3 350 ms (was 260), hit 4 640 ms (was 470);
        // multipliers x1.35 so the combo's damage per second is unchanged. Shared with the server: rebuild it.
        public static readonly ComboHit[] WizardHits =
        {
            new ComboHit(100f, 80f, 170f, 1.2f, 0f, 0f, 0f, 0f, 1f, MagicBolt),
            new ComboHit(100f, 80f, 170f, 1.35f, 0f, 0f, 0f, 0f, 1f, FrostShard),
            new ComboHit(100f, 80f, 170f, 1.5f, 0f, 0f, 0f, 0f, 1f, GlacierSpikes),
            new ComboHit(180f, 110f, 350f, 2.2f, 0f, 0f, 78f, 0f, 1f, ArcaneOrb),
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
