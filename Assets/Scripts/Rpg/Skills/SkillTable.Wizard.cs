namespace ZenoniaProto.Rpg
{
    /// <summary>Which Battlemage (class id "wizard") skill set is live. Flip SkillTable.BattlemageSet to switch; both stay compiled.</summary>
    public enum BattlemageSkillSet { AstralKin, IceFist }

    public static partial class SkillTable
    {
        /// <summary>
        /// THE SWITCH of the Battlemage skill set (user 22/12/2026: keep the old set restorable). AstralKin = BM01-BM08 (default, below);
        /// IceFist = the 09/12/2026 gauntlet set (SkillTable.Wizard.IceFist.cs, FX in Wizard*Fx). The two sets use different skill ids, so their FX
        /// dispatch (BattlemageSkills / WizardLightSkills, by id) never mixes. Shared with the zone server: rebuild it after flipping.
        /// </summary>
        public const BattlemageSkillSet BattlemageSet = BattlemageSkillSet.AstralKin;

        static SkillDef[] WizardSkills() { return BattlemageSet == BattlemageSkillSet.AstralKin ? WizardSkillsAstralKin() : WizardSkillsIceFist(); }

        // ---- Astral Kin Battlemage V1.5 (22/12/2026), source of truth: docs/reference/art-direction/Astral_Kin_All_Skills/Battlemage/
        // (BMxx_*.png concept boards: MP, cooldown, damage, range; Battlemage_SFX.md: cues). 1 m on a board = 1 tile. Timeline ms below are the
        // gameplay events of the 4-phase storyboards; the FX (Assets/Scripts/Skills/Battlemage/Battlemage*Fx.cs) and the SFX cues read them from here.

        /// <summary>BM01 Arcane Cleave: crescent swing (CastRelease) / the 120 deg sweep lands (Hit).</summary>
        public const int BmCleaveSwingMs = 170, BmCleaveHitMs = 300;
        /// <summary>BM02 Astral Lance: the spear leaves the staff (CastRelease = projectile launch); flight speed in tiles/s.</summary>
        public const int BmLanceLaunchMs = 320; public const float BmLanceSpeed = 24f;
        /// <summary>BM03 Frost Nova: the ring bursts (Hit, freeze starts); freeze length.</summary>
        public const int BmNovaHitMs = 450, BmNovaFreezeMs = 1500;
        /// <summary>BM04 Moon Prison: pillars rise and lock (FieldStart = the strike that imprisons); prison length (FieldActive -> FieldEnd).</summary>
        public const int BmPrisonLockMs = 450, BmPrisonHoldMs = 2000;
        /// <summary>BM05 Phase Step: the blink frame (BlinkOut just before, BlinkIn on it).</summary>
        public const int BmPhaseBlinkMs = 220;
        /// <summary>BM06 Rune Ward: shield up (ShieldStart), shield length, then the reflect pulse (80 %) at its end.</summary>
        public const int BmWardShieldMs = 400, BmWardDurationMs = 4000, BmWardPulseMs = BmWardShieldMs + BmWardDurationMs;
        /// <summary>BM07 Celestial Barrage: first damage tick (= first star lands), gap between ticks, tick / star count (each tick hits EVERY monster inside the circle).</summary>
        public const int BmBarrageFirstMs = 1000, BmBarrageGapMs = 180, BmBarrageStars = 6;
        /// <summary>BM07 circle radius (tiles) and the part of it the star centres are scattered in (the rest = one star's blast picture).</summary>
        public const float BmBarrageZoneTiles = 3.5f, BmBarrageScatterTiles = 2.2f;
        /// <summary>BM08 Eclipse Cataclysm: the dark orb forms (EclipseForm), the pillar lands (Hit = tick 0, launches), then BmEclipseExtraTicks more ticks every BmEclipseTickGapMs.</summary>
        public const int BmEclipseFormMs = 600, BmEclipseHitMs = 1600, BmEclipseExtraTicks = 4, BmEclipseTickGapMs = 120;

        static SkillDef[] WizardSkillsAstralKin()
        {
            const string C = "wizard";
            return new[]
            {
                // BM01: MP 16, CD 4 s, 180 %, 2.8 m, 120 deg sweep in front
                Def(C, 0, "Arcane Cleave", 1, 16, 4f, SkillTargeting.Facing,
                    Fx(Strike(AreaShape.Cone, 180f, radius: 2.8f, angle: 120f, atMs: BmCleaveHitMs)), lockMs: 350),
                // BM02: MP 20, CD 6 s, 220 %, 6 m straight line, pierces every target
                Def(C, 1, "Astral Lance", 8, 20, 6f, SkillTargeting.Facing,
                    Fx(At(Proj(220f, 6f, BmLanceSpeed, width: 1f, pierce: true), BmLanceLaunchMs)), Req(0, 3), lockMs: 400),
                // BM03: MP 24, CD 10 s, 150 %, radius 2.8 m round the caster, freeze 1.5 s
                Def(C, 2, "Frost Nova", 15, 24, 10f, SkillTargeting.AroundSelf,
                    Fx(Strike(AreaShape.Circle, 150f, radius: 2.8f, atMs: BmNovaHitMs, status: new StatusSpec(StatusKind.Freeze, 0f, BmNovaFreezeMs))), Req(0, 5), lockMs: 450),
                // BM04: MP 28, CD 12 s, radius 2.5 m on a chosen spot, imprisons 2 s (control only: the board gives no damage). Stun = cannot move or act.
                Def(C, 3, "Moon Prison", 20, 28, 12f, SkillTargeting.Ground,
                    Fx(PrisonLock(2.5f, 5f, BmPrisonLockMs, BmPrisonHoldMs)), Req(2, 3), lockMs: 450, castRange: 6f),
                // BM05: MP 14, CD 7 s, blink 4 m along the aim (instant, no damage)
                Def(C, 4, "Phase Step", 26, 14, 7f, SkillTargeting.Facing,
                    Fx(Move(MotionKind.Blink, 4f, 0, BmPhaseBlinkMs)), Req(3, 3), lockMs: 300),
                // BM06: MP 22, CD 14 s, shield = 20 % max HP for 4 s, then a reflect pulse of 80 % round the caster
                Def(C, 5, "Rune Ward", 32, 22, 14f, SkillTargeting.Self,
                    Fx(At(MaxHpShield(20f, BmWardDurationMs), BmWardShieldMs), Strike(AreaShape.Circle, 80f, radius: 2.2f, atMs: BmWardPulseMs)), Req(2, 5, 4, 3), lockMs: 400),
                // BM07: MP 35, CD 16 s, a 3.5 m magic circle on a chosen spot: 6 ticks of 90 % (540 % total), each hits every monster inside; the 6 falling stars (seeded scatter) are the picture
                Def(C, 6, "Celestial Barrage", 40, 35, 16f, SkillTargeting.Ground,
                    Fx(Strike(AreaShape.Circle, 90f, radius: BmBarrageZoneTiles, range: 4f, hits: BmBarrageStars, intervalMs: BmBarrageGapMs, atMs: BmBarrageFirstMs)), Req(1, 5, 3, 5), lockMs: 600, castRange: 6f),
                // BM08: MP 60, CD 45 s, 5 ticks of 100 % (500 % total), radius 4.5 m on a chosen spot; tick 0 launches (knock-up), 4 more every 120 ms
                Def(C, 7, "Eclipse Cataclysm", 50, 60, 45f, SkillTargeting.Ground,
                    Fx(EclipseFinal(100f, 4.5f, BmEclipseHitMs), EclipseTicks(100f, 4.5f, BmEclipseHitMs + BmEclipseTickGapMs)), Req(5, 5, 6, 5), lockMs: 900, castRange: 6f),
            };
        }

        /// <summary>Moon Prison: a status-only circle (no damage) that stuns everyone inside (up to 99) for `holdMs`.</summary>
        static SkillEffect PrisonLock(float radius, float range, int atMs, int holdMs)
        {
            SkillEffect e = Strike(AreaShape.Circle, 0f, radius: radius, range: range, atMs: atMs, status: new StatusSpec(StatusKind.Stun, 0f, holdMs));
            e.Count = 99;
            return e;
        }

        /// <summary>Eclipse Cataclysm's follow-up ticks: BmEclipseExtraTicks plain hits over the same circle (no status), right after the launching slam.</summary>
        static SkillEffect EclipseTicks(float pct, float radius, int atMs)
        {
            return Strike(AreaShape.Circle, pct, radius: radius, range: 5f, hits: BmEclipseExtraTicks, intervalMs: BmEclipseTickGapMs, atMs: atMs);
        }

        /// <summary>Eclipse Cataclysm's first tick: a finisher slam that launches.</summary>
        static SkillEffect EclipseFinal(float pct, float radius, int atMs)
        {
            SkillEffect e = Strike(AreaShape.Circle, pct, radius: radius, range: 5f, atMs: atMs, status: new StatusSpec(StatusKind.Launch, 0f, 0));
            e.Finisher = true;
            return e;
        }
    }
}
