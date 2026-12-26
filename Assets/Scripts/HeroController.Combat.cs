using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>Hero combat rules: melee swing resolution, ranged bolt launch and incoming damage. Visuals / sound live in HeroFx.</summary>
    public partial class HeroController
    {
        void DoHit(int step)
        {
            ComboHit h = combo.CurrentHit;
            if (h == null) return;
            StampAttack();
            if (h.Bolt != null) { FireBolt(h, step); return; }
            if (cls.LockTargetMelee) { LockStrike(h, step); return; } // Warrior: one locked monster, no cleave box (HeroController.LockTarget.cs)
            MeleeStrike(h, step, false);
            if (h.Stabs > 1) { stabLeft = StabGapMs; stabHit = h; stabStep = step; } // double stab: the next stab lands 90 ms later
        }

        /// <summary>One melee hit box + its FX. A multi-stab step splits its multiplier between the stabs; echo = a later stab (mirrored FX).</summary>
        void MeleeStrike(ComboHit h, int step, bool echo)
        {
            if (predicted) { if (!replaying) PlaySwingFx(step, echo, facing); return; } // online: the swing shows now, the server decides what it hits
            Vector2 v = DirVec[facing];
            float offset = h.Reach * 0.5f + 4f;
            float cx = x + v.x * offset, cy = y + 6f + v.y * offset;
            float w = v.x != 0f ? h.Reach : h.Width, ht = v.y != 0f ? h.Reach : h.Width;
            var box = new Rect(cx - w * 0.5f, cy - ht * 0.5f, w, ht);
            bool finisher = step == combo.HitCount;
            HeroFx.Swing(cls, new Vector2(cx, cy), new Vector2(x, y), DirAngle[facing], h, step, finisher, echo, view != null ? view.WeaponGlow : null);
            NetEventBus.AttackStep(this, step, echo);

            float mult = combo.MultiplierFor(step, 1) / h.Stabs;
            int landed = 0;
            bool anyCrit = false;
            IReadOnlyList<Monster> monsters = Monster.All;
            for (int i = 0; i < monsters.Count; i++)
            {
                Monster m = monsters[i];
                if (m.IsDying || !box.Overlaps(m.Box)) continue;
                bool crit = Random.value < CritChance + CritBonus;
                int dmg = CombatMath.Damage(AtkStat, mult * (crit ? 1.6f : 1f), m.Def);
                m.TakeHit(dmg, v * h.KnockbackFor(echo), crit, finisher, false, this); // a crit no longer doubles the push (2026-11-15, docs/reference/combo-knockback-chatgpt.md)
                landed++;
                anyCrit |= crit;
            }
            if (landed > 0)
            {
                HeroFx.MeleeLanded(cls, anyCrit, finisher);
                GameClock.HitStop(FeelConfig.HitStopMs(finisher));
            }
        }

        int castFxStep; // combo step whose painted cast FX already played (0 = none)

        /// <summary>Staff-tip / barrel position of the ranged cast and its aim angle.</summary>
        Vector2 CastTip { get { Vector2 v = DirVec[facing]; return new Vector2(x + v.x * 10f, y + 12f + v.y * 6f); } }

        /// <summary>Plays the painted cast animation (swirl at the staff, muzzle blast at the gun) once per ranged step, as the windup starts.</summary>
        void UpdateRangedCastFx()
        {
            if (!combo.IsAttacking) { castFxStep = 0; return; }
            ComboHit h = combo.CurrentHit;
            if (h == null || h.Bolt == null || combo.Phase != ComboPhase.Windup || castFxStep == combo.Step) return;
            if (cls.Id == HeroClass.Mechanic) return; // FireBolt plays the flash as it fires: the cannon is still on his back, the pistol arm still rising
            PlayCastFx(h);
        }

        void PlayCastFx(ComboHit h)
        {
            castFxStep = combo.Step;
            if (replaying) return;
            float figure = view != null ? view.FigureScale : 1f;
            if (HeroFx.MechanicPistolFlash(cls, h, combo.Step, facing, new Vector2(x, y), DirAngle[facing], figure, this)) return; // flash at each shooting gun's muzzle
            HeroFx.CastWindup(cls, h, HeroFx.CastTipFor(cls, combo.Step, facing, new Vector2(x, y), CastTip, figure), DirAngle[facing], combo.IsFinisher, this);
        }

        /// <summary>Zone server: NetId of the monster this player clicked (AimHintMsg), 0 = none. The server's bolts aim at it.</summary>
        public ushort AimPreferId;

        /// <summary>The monster a bolt should aim at in preference to the nearest: the server's hint for a network hero, else the own hero's click target.</summary>
        Monster AimPreferred()
        {
            if (AimPreferId != 0)
            {
                IReadOnlyList<Monster> all = Monster.All;
                for (int i = 0; i < all.Count; i++) if (all[i] != null && all[i].NetId == AimPreferId) return all[i];
                return null;
            }
            return (object)this == (object)LocalPlayer.Hero ? ClickMove.Target : null;
        }

        /// <summary>
        /// Web fireComboBolt: the shot leaves 12 units in front of the hero (the Mechanic's shots from the middle of his body), with a flash at the staff tip / gun barrel. A live monster within the
        /// bolt's range in front of the hero turns the shot toward it (RangedAutoAim); the hero keeps its 4-way facing and the muzzle stays put.
        /// </summary>
        void FireBolt(ComboHit h, int step)
        {
            if (replaying) return; // a re-simulated step never fires a second picture
            Vector2 facingVec = DirVec[facing];
            Vector2 v = facingVec;
            float angle = DirAngle[facing];
            bool finisher = combo.IsFinisher;
            float mult = combo.MultiplierFor(step, 1);
            ClassPalette pal = cls.ActivePalette;
            float ox, oy, cut = 0f;
            // Every Mechanic shot leaves the shooting gun's muzzle (board 2026-11-08; hit 3 between both pistols, hit 4 the cannon, whose shell starts small
            // there: MechanicCannonBlastFx.BoltFlightScale), flying its range minus how far that muzzle is ahead of the body point.
            // Every Cleric shot leaves the staff crystal (hit 2 the shield), flying its range minus how far that is ahead of the old start (fix 2026-11-08).
            if (cls.Id == HeroClass.Cleric) RangedAimRules.ClericBoltOrigin(step, facing, x, y, facingVec.x, facingVec.y, out ox, out oy, out cut); // old start when no tip
            else if (cls.Id != HeroClass.Mechanic || !RangedAimRules.MechanicBoltOrigin(step, facing, x, y, facingVec.x, facingVec.y, out ox, out oy, out cut))
                RangedAimRules.BoltOrigin(cls.Id == HeroClass.Mechanic, x, y, facingVec.x, facingVec.y, out ox, out oy);
            Vector2 muzzle = new Vector2(ox, oy);
            // A monster the player clicked (ClickMove) wins over a nearer one: after switching target the shots go to the new one, not on at the old one (2026-11-26).
            Monster picked = AimPreferred();
            RangedAutoAim.Steer(new Vector2(x, y), muzzle, facingVec, h.Bolt.Range - cut, ref v, ref angle, picked);
            ushort boltId = NetEventBus.BoltFired(this, step, muzzle, angle, finisher);
            ComboProjectile shot = ComboProjectile.Fire(muzzle, v, angle, h.Bolt, AtkStat, mult, h.Knockback, finisher, cls.FxFolder, pal, CritBonus, this, boltId, cut);
            if (predicted) RememberPredictedBolt(shot);
            if (cls.Id == HeroClass.Cleric && shot != null) shot.KeepBehindShooter(y, RangedAimRules.ClericBehindTop, RangedAimRules.ClericStartsBehind(step, facing));
            if (!NetMode.RendersFx) return;
            bool painted = VfxSprites.For(h.Bolt.Style) != null || (h.Bolt.Style == BoltStyle.Plasma && MechanicLightLook.Active); // the Mechanic's shader flash plays through the same cast path (2026-11-21)
            if (painted && castFxStep != combo.Step) PlayCastFx(h); // windup shorter than one frame: still show the cast
            Vector2 tip = cls.Id == HeroClass.Wizard ? HeroFx.CastTipFor(cls, step, facing, new Vector2(x, y), CastTip, view != null ? view.FigureScale : 1f) : CastTip; // Battlemage: at the punching fist
            if (cls.Id==HeroClass.Cleric && AstralKinDemo.DeerLotus(this,out Vector2 lotus)) tip=lotus;
            HeroFx.BoltLaunched(cls, h, finisher, pal, new Vector2(x, y), tip, v, angle, painted, this);
        }

        /// <summary>Called by monsters when a strike connects. Green Slime takes its % off first; a hit fully soaked by a shield does not wake the pet (no real HP lost).</summary>
        /// <summary>Zone time (ms) of the last hit or tick that took HP; far in the past until then.</summary>
        public float LastHurtAtMs = -1e9f;

        /// <summary>Zone time (ms) of this hero's last attack (basic hit or skill cast); the Card Duel refuses to open within 5 s of it, like a hit taken.</summary>
        public float LastAttackAtMs = -1e9f;

        void StampAttack() { LastAttackAtMs = HomeZone != null ? HomeZone.TimeMs : Time.time * 1000f; }

        /// <summary>Ms since the last attack on this hero's zone clock.</summary>
        public float MsSinceAttack { get { return (HomeZone != null ? HomeZone.TimeMs : Time.time * 1000f) - LastAttackAtMs; } }

        /// <summary>Ms since that hit on this hero's zone clock.</summary>
        public float MsSinceHurt { get { return (HomeZone != null ? HomeZone.TimeMs : Time.time * 1000f) - LastHurtAtMs; } }

        public void TakeDamage(int dmg) { TakeDamage(dmg, false); }

        /// <summary>`dot` = a damage-over-time tick (wanted boss poison): no invuln window, no hurt pose, no cast break. A poison tick every
        /// 500 ms used to grant the 500 ms invuln each time, so a poisoned hero dodged every boss hit, Venom Drain included (2026-11-19).</summary>
        public void TakeDamage(int dmg, bool dot)
        {
            if (dead || God || (!dot && invuln > 0f) || dashLeft > 0f) return;
            double cut = rpg.PetPassive(PetPassive.DamageTaken);
            if (cut > 0) dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * (float)(1 - cut)));
            dmg = HeroBuffs.Absorb(this, dmg); // Mana Shield / Guardian Spirit soak first
            if (dmg <= 0) { if (!dot) invuln = InvulnMs; return; } // fully absorbed: no HP loss, no hurt reaction
            hp -= dmg;
            LastHurtAtMs = HomeZone != null ? HomeZone.TimeMs : Time.time * 1000f; // warp crystals refuse a hero hit in the last 5 s (DungeonPoints.WarpCombatMs)
            if (!dot)
            {
                invuln = InvulnMs;
                hurt = HurtMs;
                // 2026-11-15 (docs/reference/combo-knockback-chatgpt.md): a plain hit no longer cancels the pending second stab (the Assassin finisher's
                // pushing stab is a committed move); only death or a real disable (freeze / stun / knockback, TakeWantedSkillHit) drops it.
                castLeft = 0f; // a landed hit breaks the cast root (the already launched skill keeps playing, like the web)
            }
            HeroFx.Hurt(new Vector2(x, y), dmg);
            NetEventBus.HeroHit(this, dmg);
            if (hp <= 0f)
            {
                hp = 0f;
                dead = true;
                deathTimer = 0f;
                dashLeft = 0f;
                stabLeft = 0f;
                combo.Reset();
                NetEventBus.HeroDied(this);
            }
            else PetOwnerHurt(); // Spirit shield / Forest Fairy heal at 70 % HP or less (HeroController.Pet.cs)
        }
    }
}
