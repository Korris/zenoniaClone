namespace ZenoniaProto.Rpg
{
    public static partial class SkillTable
    {
        /// <summary>
        /// OLD Battlemage set "Ice Fist" V1.0 (09/12/2026), kept restorable (user 22/12/2026: "không xóa code và hình ảnh skill cũ, có lẽ tôi sẽ đổi ý
        /// định sau"). Live only when SkillTable.BattlemageSet == BattlemageSkillSet.IceFist (SkillTable.Wizard.cs); its FX (Wizard*Fx through
        /// WizardLightSkills, dispatched by skill id) stay compiled.
        /// Spec: docs/reference/wizard-redesign/battlemage-skill-set-chatgpt.txt (ChatGPT, 09/12/2026): gauntlet magic, 75 % ice / 15 % fire / 10 % star.
        /// Unlock levels 1/8/15/20/26/32/40/50. Damage = the old Wizard skill in the same slot x the spec factor (Arcane Bolt 160 -> 176, Fireball
        /// 230 -> 253 + burn 0.10 x 230 a tick, Ice Storm 4 x 140 -> 6 x 98, Arcane Lance 320 -> 368, Frost Nova 280 -> 129 + 193, Elemental Burst
        /// 400 -> 240 + 240, Astral Cataclysm 8 x 120 -> 1200, Stellar Zero split over 3 fists 300 / 300 / 600 since 09/12). AtMs = the spec's release /
        /// damage events (Wizard*Fx read them from here). Freeze / slow on a boss: StatusRules.ForBoss (no hard freeze).
        /// </summary>
        static SkillDef[] WizardSkillsIceFist()
        {
            const string C = "wizard";
            return new[]
            {
                // V2 "Glacial Cannon Fist" (10/12/2026, user: "cú đấm nổ lan ra chứ sao dính có 1 mục tiêu nó chạm vậy"): the fist DETONATES on
                // contact (or at the end of its range), 1.5 tiles round = the painted detonation (WizardCryoPunchDetonation), slow on all caught
                Def(C, 0, "Cryo Punch", 1, 8, 3f, SkillTargeting.Facing,
                    Fx(At(Proj(176f, 6f, 12f, width: 0.8f, impact: CryoPunchBlastTiles, status: new StatusSpec(StatusKind.Slow, 20f, 2000)), 250)), lockMs: 350),
                Def(C, 1, "Meteor Knuckle", 8, 14, 5f, SkillTargeting.Facing,
                    Fx(At(Proj(253f, 5.5f, 10f, width: 0.8f, impact: 1f, status: new StatusSpec(StatusKind.Burn, 23f, 3000)), 300)), Req(0, 3), lockMs: 450),
                Def(C, 2, "Frost Barrage", 15, 22, 9f, SkillTargeting.Ground,
                    // radius 2 -> 2.75 tiles (user 11/12: "cho skill rộng ra tí hiện đang nhỏ quá"): the zone server must be rebuilt
                    Fx(Strike(AreaShape.Circle, 98f, radius: 2.75f, range: 4f, hits: 6, intervalMs: 400, atMs: 650, status: new StatusSpec(StatusKind.Slow, 25f, 1500))),
                    Req(0, 5), lockMs: 650, castRange: 5.5f),
                Def(C, 3, "Glacier Breaker", 20, 25, 8f, SkillTargeting.Facing,
                    Fx(At(Proj(368f, 7f, 18f, width: 1.2f, pierce: true, status: new StatusSpec(StatusKind.Freeze, 0f, 1000)), 450)), Req(2, 3), lockMs: 550),
                Def(C, 4, "Astral Guard", 26, 30, 20f, SkillTargeting.Self, Fx(At(MaxHpShield(25f, 8000), 300)), Req(3, 3), lockMs: 400),
                Def(C, 5, "Absolute Frost", 32, 35, 14f, SkillTargeting.AroundSelf,
                    Fx(Strike(AreaShape.Circle, 129f, radius: 3f, atMs: 500, status: new StatusSpec(StatusKind.Slow, 35f, 1000)),
                       Strike(AreaShape.Circle, 193f, radius: 3f, atMs: 800, status: new StatusSpec(StatusKind.Freeze, 0f, 1500))), Req(2, 5, 4, 3), lockMs: 700),
                Def(C, 6, "Thermal Overdrive", 40, 45, 18f, SkillTargeting.Ground, // one impact, an ice and a fire half (2 numbers)
                    Fx(Strike(AreaShape.Circle, 240f, radius: 2.5f, range: 4f, atMs: 1050, status: new StatusSpec(StatusKind.Slow, 40f, 2000)),
                       Strike(AreaShape.Circle, 240f, radius: 2.5f, range: 4f, atMs: 1050)), Req(1, 5, 3, 5), lockMs: 850, castRange: 6f),
                Def(C, 7, "Stellar Zero", 50, 80, 45f, SkillTargeting.Ground,
                    // 3 falling fists (user 09/12: "rơi 3 lần và lần cuối nhìn lực nhất"): 300 + 300 + 600 % = the old 1200 % slam; freeze only on the 3rd.
                    Fx(Strike(AreaShape.Circle, 300f, radius: 3.5f, range: 4f, atMs: StellarFist1Ms),
                       Strike(AreaShape.Circle, 300f, radius: 3.5f, range: 4f, atMs: StellarFist2Ms),
                       StellarFinal(600f, StellarFist3Ms)),
                    Req(5, 5, 6, 5), lockMs: 1200, castRange: 6.5f),
            };
        }

        /// <summary>Cryo Punch detonation radius (tiles): the projectile explodes on contact and hits every monster this close.</summary>
        public const float CryoPunchBlastTiles = 1.5f;

        /// <summary>Stellar Zero landing times of its 3 fists (WizardStellarZeroFx times the falls on these).</summary>
        public const int StellarFist1Ms = 1150, StellarFist2Ms = 1550, StellarFist3Ms = 2150;

        /// <summary>Stellar Zero's 3rd fist: the finisher slam with the 2 s freeze.</summary>
        static SkillEffect StellarFinal(float pct, int atMs)
        {
            SkillEffect e = Strike(AreaShape.Circle, pct, radius: 3.5f, range: 4f, atMs: atMs, status: new StatusSpec(StatusKind.Freeze, 0f, 2000));
            e.Finisher = true;
            return e;
        }
    }
}
