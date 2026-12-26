using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Cosmetic half of the hero: slash / trail / dagger FX, cast flashes, floating text, sound, camera kicks, level-up and potion effects.
    /// Gameplay code (HeroController) calls these with plain data and never touches an FX class itself; every entry returns at once when this
    /// process renders nothing (dedicated server), so the sim runs without a single sprite, AudioSource or camera.
    /// </summary>
    public static class HeroFx
    {
        /// <summary>Melee swing visuals at the hit box centre: dagger flurry, or slash arc + class whoosh + sword trail. `echo` = a later stab (mirrored).</summary>
        public static void Swing(HeroClassDef cls, Vector2 center, Vector2 feet, float angle, ComboHit h, int step, bool finisher, bool echo, string weaponGlow = null)
        {
            if (!NetMode.RendersFx) return;
            bool flip = (step == 2) != echo;
            if (!echo) ClassSfx.Swing(cls.Id, step, finisher); // one whoosh per combo step (+ finisher shout), not again for the echo stab
            if (cls.Id == HeroClass.Assassin) { DaggerFx.Swing(center, feet, angle, h, step, finisher, echo); return; }
            // Both swing effects in the class colours, as originally (user decision 2026-11-03 after trying weapon-coloured variants):
            // pass weaponGlow to SlashEffect.Spawn / ClassPalette.ForWeapon(weaponGlow, cls.Palette) to colour them by the worn weapon again.
            bool rising = step == cls.RisingStep && !finisher, chop = finisher && cls.RisingStep > 0; // Warrior: hit 3 rises, hit 4 (jump cleave) falls
            float lift = 6f, trailAngle = angle;
            bool trailFlip = flip;
            if (rising || chop)
            {
                RisingArc(angle, out trailAngle, out trailFlip);
                if (chop) trailFlip = !trailFlip; // same arc on the weapon side, run from high to low
                lift = RisingLift;
                if (rising) { angle = trailAngle; flip = trailFlip; }
            }
            SlashEffect.Spawn(center.x, center.y, angle, h.FxScale, finisher, flip, FeelConfig.FxOrder); // the chop art picks its own upright pose from the facing angle
            SwordTrail.Spawn(feet.x, feet.y + lift, trailAngle, h.Reach, finisher, trailFlip, cls.Palette);
        }

        /// <summary>Lock-target slash (Warrior since 2026-11-20): one whoosh + the Mesh Trail slash (WarriorSlashLightFx, RO3 style since 2026-11-21)
        /// aimed at the locked monster (`dist` = chest to it, 0 = none). `owner` = the swinging hero (crowd LOD), may be null.</summary>
        public static void LockSlash(HeroClassDef cls, Vector2 feet, float angle, float dist, float figureScale, HeroController owner = null, int step = 1)
        {
            if (!NetMode.RendersFx || DebugCapture.PoseOnly) return;
            if (cls.Id == HeroClass.Mechanic)
            {
                ClassSfx.Swing(cls.Id, step, false);
                return; // The hammer makes contact in the pose itself. No sword crescent.
            }
            if (cls.Id == HeroClass.Assassin && cls.Hits.Length > 0)
            {
                // Assassin lock slash (2026-12-03): one dagger slash at the locked monster, the hit box centre of her old swing along the aim
                ComboHit h = cls.Hits[0];
                ClassSfx.Swing(cls.Id, 1, false);
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                float off = (dist > 0f ? Mathf.Min(dist, h.Reach + 4f) : h.Reach) * 0.5f + 4f;
                DaggerFx.Swing(feet + new Vector2(0f, 6f) + dir * off, feet, angle, h, 1, true, false);
                return;
            }
            if (cls.Id == HeroClass.Warrior && owner != null && AstralKinDemo.DrawsAnimal(owner)) step = 1;
            ComboHit hit = step >= 1 && step <= cls.Hits.Length ? cls.Hits[step - 1] : null;
            bool last = step == cls.Hits.Length && cls.Hits.Length > 1;
            ClassSfx.Swing(cls.Id, cls.Hits.Length > 1 ? step : 4, false); // combo: slash1-4 per hit, the heavy one on the finisher (no shout)
            if (WarriorLightLook.Ready)
            {
                if (cls.Id == HeroClass.Warrior && owner != null && owner == GameSession.Hero && !AstralKinDemo.DrawsAnimal(owner))
                    HumanGreatswordFx.Spawn(owner, feet, angle, dist, figureScale, hit, step, last);
                else
                    WarriorSlashLightFx.Spawn(owner, feet, angle, dist, figureScale, hit, step, last);
                return;
            }
            SlashEffect.Spawn(feet.x + Mathf.Cos(angle * Mathf.Deg2Rad) * 20f, feet.y + 6f + Mathf.Sin(angle * Mathf.Deg2Rad) * 20f, angle, 1.5f, false, false, FeelConfig.FxOrder); // art missing: the old slash
        }

        /// <summary>
        /// Rising slash (Warrior hit 3): the arc stands on the weapon side and runs from low to high, instead of across the facing.
        /// The trail ribbon runs from +span to -span (clockwise) unless reversed. Facing down the sword is on screen-left (art of melee3up),
        /// facing up on screen-right; sideways it rises in front.
        /// </summary>
        const float RisingLift = 12f; // ribbon centre at mid-body, so the rising arc climbs from the feet to above the head

        static void RisingArc(float facingAngle, out float angle, out bool reverse)
        {
            bool leftSide = facingAngle < -45f || facingAngle > 135f; // down or left
            angle = leftSide ? 180f : 0f;
            reverse = !leftSide; // left side: 252 -> 108 deg is clockwise; right side: -72 -> 72 is counter-clockwise
        }

        /// <summary>A swing connected: impact sound and camera trauma (hit-stop is the sim's call, offline only).</summary>
        public static void MeleeLanded(HeroClassDef cls, bool anyCrit, bool finisher)
        {
            if (!NetMode.RendersFx) return;
            ClassSfx.MeleeHit(cls.Id, anyCrit);
            CameraFollow.AddTrauma(finisher ? FeelConfig.TraumaFinisher : anyCrit ? FeelConfig.TraumaCrit : FeelConfig.TraumaNormal);
        }

        /// <summary>Painted cast animation (swirl at the staff, muzzle blast at the gun) once per ranged step, as the windup starts.</summary>
        public static void CastWindup(HeroClassDef cls, ComboHit h, Vector2 tip, float facingAngle, bool finisher, HeroController shooter = null)
        {
            if (!NetMode.RendersFx) return;
            if (finisher && cls.Id == HeroClass.Mechanic && MechanicCannonBlastFx.Play(shooter, tip, facingAngle)) return;
            VfxSet set = VfxSprites.For(h.Bolt.Style);
            if (set == null) return;
            float angle = h.Bolt.Style == BoltStyle.Plasma ? facingAngle : 0f; // the muzzle blast points along the aim, swirls are round
            bool big = finisher || (h.Bolt.Style == BoltStyle.Plasma && h.Bolt.Scale > 1f); // the Mechanic's big hit-3 bullet gets the big flash
            // Cleric: the flash at the staff crystal / shield goes behind her whenever her bolt does (RangedAimRules.ClericStartsBehind): facing up the
            // staff and shield are behind her body, facing down the raised staff's crystal is beside her face (hits 3, 4; the big hit-4 flash covered an eye)
            int clericFacing = facingAngle > 45f && facingAngle < 135f ? 1 : facingAngle < -45f && facingAngle > -135f ? 0 : 3;
            if (cls.Id == HeroClass.Cleric && shooter != null && Rpg.RangedAimRules.ClericStartsBehind(System.Array.IndexOf(cls.Hits, h) + 1, clericFacing))
                VfxAnim.Cast(set, tip, angle, big, GameConfig.OrderBase(shooter.Position.y) - 1);
            else VfxAnim.Cast(set, tip, angle, big);
        }

        // Mechanic flashes. Pistol shots (hits 1-3) flash at the shooting gun's muzzle, where the bolt starts (RangedAimRules.MechanicMuzzle; approved
        // board 2026-11-08: muzzle flash at the gun, hit 3 one at each gun with one big blue bolt between them; the painted v2 flash is a small star,
        // not the old cone that read as extra shots). The cannon blast (hit 4) stays in the middle of the body ("pháo nhát 4 cũng bắn từ người ra"),
        // since the board it leaves the cannon muzzle like the pistol bolts (RangedAimRules.MechanicMuzzle step 4), MechanicCannonBlastFx grows the shell
        // and the discharge out of it. Offsets are for figure scale 1: the callers pass HeroRenderer.FigureScale (dev-start.json heroScale) so the flash stays on the gun.
        const float BodyFlashLift = Rpg.RangedAimRules.BoltLift + Rpg.RangedAimRules.BoltDrawLift;
        // Hit 3, each gun's muzzle (gun = right hand, gunL = left hand), facing down, up, left, right: same measure as RangedAimRules.MechanicMuzzle.
        static readonly Vector2[] Hit3MuzzleGun = { new Vector2(-3.0f, 11.3f), new Vector2(5.1f, 16.9f), new Vector2(-12.4f, 13.7f), new Vector2(12.4f, 13.7f) };
        static readonly Vector2[] Hit3MuzzleGunL = { new Vector2(1.6f, 11.3f), new Vector2(-6.0f, 16.9f), new Vector2(-13.1f, 14.5f), new Vector2(13.1f, 14.5f) };

        // Battlemage cast point (09/12/2026, gauntlet combo): the punching fist per hit 1-4 and facing down, up, left, right, units from the feet at
        // figure scale 1. The body art still holds the staff (Nova Street Fighter sprites come later), so these are the hand anchors of the current
        // idle moved to arm's length: hit 1 lead fist, hit 2 the other fist, hit 3 a rising punch, hit 4 the fists slammed on the ground ahead.
        static readonly Vector2[][] WizardCastTip = {
            new[] { new Vector2(3.0f, 7.0f), new Vector2(-3.0f, 14.0f), new Vector2(-12.0f, 11.0f), new Vector2(12.0f, 11.0f) },
            new[] { new Vector2(-3.0f, 7.0f), new Vector2(3.0f, 14.0f), new Vector2(-11.0f, 12.0f), new Vector2(11.0f, 12.0f) },
            new[] { new Vector2(2.0f, 9.0f), new Vector2(-2.0f, 16.0f), new Vector2(-13.0f, 13.0f), new Vector2(13.0f, 13.0f) },
            new[] { new Vector2(0.0f, 1.0f), new Vector2(0.0f, 5.0f), new Vector2(-8.0f, 2.0f), new Vector2(8.0f, 2.0f) },
        };

        /// <summary>The Battlemage's punching fist for a skill aimed along `dir` (units from the feet, figure scale 1): the combo's hit 1 point of the nearest facing.</summary>
        public static Vector2 WizardFist(Vector2 feet, Vector2 dir, bool slam = false)
        {
            int f = Mathf.Abs(dir.x) > Mathf.Abs(dir.y) ? (dir.x < 0f ? 2 : 3) : (dir.y > 0f ? 1 : 0);
            return feet + WizardCastTip[slam ? 3 : 0][f];
        }

        /// <summary>The flash of combo step `step` (1-4): Mechanic pistols at the muzzle, the cannon in the middle of the body, Wizard at the staff / book, Cleric at the staff crystal / shield (where her bolt starts). `fallback` for every other class.</summary>
        public static Vector2 CastTipFor(HeroClassDef cls, int step, int facing, Vector2 feet, Vector2 fallback, float figure = 1f)
        {
            if (cls.Id == HeroClass.Wizard && step >= 1 && step <= 4 && facing >= 0 && facing <= 3) return feet + WizardCastTip[step - 1][facing] * figure;
            float tx, ty;
            if (cls.Id == HeroClass.Cleric) return Rpg.RangedAimRules.ClericTip(step, facing, out tx, out ty) ? feet + new Vector2(tx, ty) * figure : fallback;
            if (cls.Id != HeroClass.Mechanic || step < 1 || step > 4) return fallback;
            float dx, dy;
            if (Rpg.RangedAimRules.MechanicMuzzle(step, facing, out dx, out dy)) return feet + new Vector2(dx, dy) * figure;
            return feet + new Vector2(0f, BodyFlashLift);
        }

        /// <summary>Mechanic pistol shot (step 1-3): the painted muzzle flash at the shooting gun (hit 3: at both guns). False = not this case, nothing played.</summary>
        public static bool MechanicPistolFlash(HeroClassDef cls, ComboHit h, int step, int facing, Vector2 feet, float angle, float figure = 1f, HeroController shooter = null)
        {
            if (!NetMode.RendersFx) return cls.Id == HeroClass.Mechanic && step >= 1 && step <= 3;
            if (cls.Id != HeroClass.Mechanic || step < 1 || step > 3 || h.Bolt == null || facing < 0 || facing > 3) return false;
            if (MechanicLightLook.Active) // RO3 shader flash (2026-11-21): same muzzle points, no painted frames
            {
                if (step == 3) { MechanicAttackLightFx.Muzzle(feet + Hit3MuzzleGun[facing] * figure, angle, true, shooter); MechanicAttackLightFx.Muzzle(feet + Hit3MuzzleGunL[facing] * figure, angle, true, shooter); }
                else MechanicAttackLightFx.Muzzle(CastTipFor(cls, step, facing, feet, feet, figure), angle, false, shooter);
                return true;
            }
            VfxSet set = VfxSprites.For(h.Bolt.Style);
            if (set == null) return false;
            if (step == 3)
            {
                VfxAnim.Cast(set, feet + Hit3MuzzleGun[facing] * figure, angle, false);
                VfxAnim.Cast(set, feet + Hit3MuzzleGunL[facing] * figure, angle, false);
                return true;
            }
            VfxAnim.Cast(set, CastTipFor(cls, step, facing, feet, feet, figure), angle, false);
            return true;
        }

        /// <summary>Shot sounds, the procedural flash when the painted cast art is missing, and the recoil kick.</summary>
        /// <summary>`shooter`: the recoil kick shakes only that hero's own screen (another player's shots replayed here must not, 2026-11-17).</summary>
        public static void BoltLaunched(HeroClassDef cls, ComboHit h, bool finisher, ClassPalette pal, Vector2 feet, Vector2 tip, Vector2 dir, float angle, bool paintedCastArt, HeroController shooter)
        {
            if (!NetMode.RendersFx) return;
            ClassSfx.BoltLaunched(cls.Id, finisher);
            if (!paintedCastArt) FallbackCast(cls, h, feet, tip, dir, angle, pal, shooter);
            bool mine = shooter != null && shooter == LocalPlayer.Hero;
            if (mine && (!finisher || cls.Id != HeroClass.Mechanic)) CameraFollow.AddTrauma(finisher ? 0.2f : 0.06f); // recoil kick; the Mechanic's cannon shakes in MechanicCannonBlastFx, for its shooter only
        }

        /// <summary>Procedural cast flash, used only when the painted VFX sprites are missing.</summary>
        static void FallbackCast(HeroClassDef cls, ComboHit h, Vector2 feet, Vector2 tip, Vector2 dir, float angle, ClassPalette pal, HeroController shooter)
        {
            bool big = h.Bolt.ExplodeRadius > 0f || h.Bolt.Pierce; // Battlemage hit 4 wave: the big launch burst
            switch (h.Bolt.Style)
            {
                case BoltStyle.Arcane: if (WizardAttackLightFx.Active) WizardAttackLightFx.Muzzle(tip, big, shooter, dir, System.Array.IndexOf(ComboConfigs.WizardHits, h)); else RuneFx.CastFlash(tip, big, pal); break;
                case BoltStyle.HolyArrow:
                    if (ClericLightLook.Active) { ClericAttackLightFx.Muzzle(tip, big, shooter); break; }
                    RuneFx.CastFlash(tip, big, pal);
                    UltimateFx.Embers(tip, big ? 12 : 7, 5f, 26f, new Color(0.7f, 1f, 0.45f, 1f));
                    break;
                case BoltStyle.Plasma: MechanicFx.Muzzle(tip, angle, big, pal); break;
                default:
                    if (h.Bolt.FlashFx != null)
                        BurstFx.Spawn(cls.FxFolder, h.Bolt.FlashFx, new Vector2(feet.x + dir.x * 10f, feet.y + 10f + dir.y * 6f), angle, big ? 1.6f : 1f, 0.14f, false, pal.Tint);
                    break;
            }
        }

        /// <summary>Red damage number over the hero and a camera shake.</summary>
        public static void Hurt(Vector2 feet, int dmg, bool shake = true)
        {
            if (!NetMode.RendersFx) return;
            if (shake) DamageNumber.Spawn(feet.x, feet.y + 26f, dmg.ToString(), new Color(1f, 0.35f, 0.35f), false);
            else DamageNumber.Spawn(feet.x, feet.y + 26f, dmg.ToString(), new Color(1f, 0.6f, 0.6f), false, false, true); // another hero was hit: small, faded
            if (shake) CameraFollow.AddTrauma(FeelConfig.TraumaHurt);
        }

        /// <summary>Violet afterimage streak along the blink line plus smoke where the hero vanished.</summary>
        public static void ShadowTrail(Vector2 from, Vector2 to)
        {
            if (!NetMode.RendersFx) return;
            int n = Mathf.Max(6, Mathf.RoundToInt(Vector2.Distance(from, to) / 4f));
            for (int i = 0; i <= n; i++)
                UltimateFx.Embers(Vector2.Lerp(from, to, i / (float)n) + new Vector2(0f, 8f), 2, 3f, 6f, new Color(0.6f, 0.35f, 1f, 0.9f));
            ShockRing.Spawn(from, 14f, 0.28f, new Color(0.5f, 0.25f, 0.9f, 0.9f), UltimateFx.GroundFxOrder + 6, 0.72f, 0.2f);
            UltimateFx.Dust(from, 4, 5f);
        }

        /// <summary>The backstab itself: dagger flurry on the target, landing ring, sparks, shake and the skill callout.</summary>
        public static void ShadowStrike(Vector2 hitAt, float angle, Vector2 landed, Vector2 heroFeet)
        {
            if (!NetMode.RendersFx) return;
            DaggerFx.Stab(hitAt, angle, 30f, false);
            DaggerFx.Stab(hitAt, angle, 30f, true);
            ShockRing.Spawn(landed, 16f, 0.3f, new Color(0.62f, 0.3f, 1f, 0.95f), UltimateFx.GroundFxOrder + 6, 0.72f, 0.15f);
            UltimateFx.Embers(hitAt, 26, 8f, 40f, new Color(0.7f, 0.45f, 1f, 1f));
            CameraFollow.SkillShake(0.45f);
            DamageNumber.Spawn(heroFeet.x, heroFeet.y + 30f, "Shadow Step!", new Color(0.85f, 0.66f, 1f), false);
        }

        /// <summary>Small green sparkle of the cleric finisher's heal pulse.</summary>
        public static void HealSparkle(Vector2 feet)
        {
            if (!NetMode.RendersFx) return;
            UltimateFx.Embers(new Vector2(feet.x, feet.y + 6f), 8, 7f, 30f, new Color(0.7f, 1f, 0.5f, 1f));
        }

        /// <summary>Only the green heal number (Cleric light FX, RO3 rule 11: #8CDD74; the light FX draws the rest, no rings / embers / screen tint).</summary>
        public static void HealNumber(Vector2 feet, int healed)
        {
            if (!NetMode.RendersFx) return;
            DamageNumber.Spawn(feet.x, feet.y + 30f, "+" + healed, ClericLightLook.HealNumber, true);
        }

        /// <summary>Cleric Heal skill: green number, holy rings, rising sparkles and a soft screen tint.</summary>
        public static void Heal(Vector2 feet, int healed)
        {
            if (!NetMode.RendersFx) return;
            DamageNumber.Spawn(feet.x, feet.y + 30f, "+" + healed, new Color(0.55f, 1f, 0.55f), true);
            ShockRing.Spawn(feet, 24f, 0.55f, new Color(0.45f, 0.85f, 0.35f, 0.95f), UltimateFx.GroundFxOrder + 6, 0.72f, 0.3f);
            ShockRing.Spawn(feet, 15f, 0.4f, new Color(1f, 0.92f, 0.5f, 0.8f), UltimateFx.GroundFxOrder + 7, 0.72f, 0.2f, true);
            UltimateFx.Embers(feet + new Vector2(0f, 4f), 40, 14f, 48f, new Color(0.7f, 1f, 0.45f, 1f));
            UltimateFx.Embers(feet + new Vector2(0f, 8f), 14, 8f, 70f, new Color(1f, 0.95f, 0.55f, 1f));
            ScreenFlash.Trigger(new Color(0.5f, 1f, 0.5f, 0.07f), 0.25f);
        }

        /// <summary>Potion drunk: "HP +n" over the hero and red / blue embers.</summary>
        /// <summary>`text` null = no number (another player drank: only the embers, 2026-11-17: a crowd's "HP +80%" read as your own heal).</summary>
        public static void Potion(Vector2 feet, bool hp, string text)
        {
            if (!NetMode.RendersFx) return;
            if (text != null) DamageNumber.Spawn(feet.x, feet.y + 28f, text, hp ? new Color(0.5f, 1f, 0.55f) : new Color(0.5f, 0.75f, 1f), false);
            UltimateFx.Embers(feet + new Vector2(0f, 6f), 10, 6f, 30f, hp ? new Color(1f, 0.45f, 0.45f, 1f) : new Color(0.45f, 0.65f, 1f, 1f));
        }

        /// <summary>Level-up: light column, rune sigil, rising sparkles (LevelUpLightFx) and, for your own hero, the glowing "LEVEL UP" word
        /// over the head (LevelUpWordFx). No HUD banner / painted wordmark since 22/11.</summary>
        public static void LevelUp(HeroController hero, int level, bool own = true)
        {
            if (!NetMode.RendersFx) return;
            LevelUpLightFx.Play(hero, own);
        }
    }
}
