namespace ZenoniaProto.Rpg
{
    public static partial class SkillTable
    {
        public const string GearbreakerId = "mechanic.gearbreaker";
        public const string TripleGearMineId = "mechanic.triple-gear-mine";
        public const int GearbreakerImpactMs = 400;
        static SkillDef[] MechanicSkills()
        {
            const string C = "mechanic";
            return new[]
            {
                Def(C, 0, "Gearbreaker", 1, 20, 6f, SkillTargeting.AroundSelf,
                    Fx(Strike(AreaShape.Circle, 230f, radius: 2.4f, atMs: GearbreakerImpactMs,
                        status: new StatusSpec(StatusKind.Knockback, 1.2f, 0))), lockMs: 450),
                Def(C, 1, "Arc Coil", 8, 18, 5f, SkillTargeting.NearestEnemy,
                    Fx(Strike(AreaShape.Single, 150f, atMs: 340, status: new StatusSpec(StatusKind.Stun, 0, 650))), Req(0, 3), targetRange: 5f, lockMs: 450),
                Def(C, 2, "Repair Field", 15, 30, 18f, SkillTargeting.AroundSelf,
                    Fx(HealFx(45f, radius: 3f, atMs: 600)), Req(0, 5), lockMs: 450),
                Def(C, 3, "Magnet Vortex", 20, 25, 12f, SkillTargeting.Ground,
                    Fx(Strike(AreaShape.Circle, 180f, radius: 3f, range: 5f, atMs: MagnetOrbit.ImpactMs,
                        status: new StatusSpec(StatusKind.Knockback, .65f, 0))), Req(1, 3), castRange: 5f),
                Def(C, 4, "Rocket Dash", 26, 12, 5f, SkillTargeting.Facing,
                    Fx(Move(MotionKind.Dash, 4f, 260, 160), Strike(AreaShape.Circle, 100f, radius: 1.3f, atMs: 420)), Req(2, 3), lockMs: 430),
                Def(C, 5, "Clockwork Sentry", 32, 30, 15f, SkillTargeting.Ground,
                    Fx(new SkillEffect { Kind = EffectKind.Turret, DurationMs = TurretConfig.DurationMs, Pct = TurretConfig.ShotPct, Radius = TurretConfig.RangeTiles, IntervalMs = TurretConfig.FireIntervalMs }), Req(3, 3), lockMs: 450, castRange: 4f),
                Def(C, 6, "Triple Gear Mine", 40, 24, 10f, SkillTargeting.Facing,
                    Fx(Strike(AreaShape.Circle, 110f, radius: 1.2f)), Req(4, 3), lockMs: 450),
                Def(C, 7, "Astral Gear Press", 50, 60, 40f, SkillTargeting.Ground,
                    Fx(Strike(AreaShape.Circle, 480f, radius: 4f, range: 7f, atMs: 1420,
                        status: new StatusSpec(StatusKind.Launch, 0, 0))), Req(5, 5, 6, 5), lockMs: 900, castRange: 7f),
            };
        }
    }
}
