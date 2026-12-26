using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Ranged combo shot (web fireComboBolt + projectile-hit-system): wizard magic bolts / arcane orb and mechanic bullets / plasma
    /// cannon. Hits the first monster it touches; a bolt with ExplodeRadius bursts and damages everything inside the radius; a Pierce bolt
    /// (Battlemage hit 4 ice wave, 10/12/2026) flies its whole range and hits every monster on its line once.
    /// Game feel: hit-stop, camera trauma, impact sparks + white flash (via Monster.TakeHit), additive glow copy, blast FX.
    /// </summary>
    public partial class ComboProjectile : MonoBehaviour
    {
        const float CritChance = 0.08f, StepUnits = 4f, VisualLift = 6f;
        static readonly List<ComboProjectile> Pool = new List<ComboProjectile>();
        static Transform root;

        BoltDef def;
        Vector2 pos, dir;
        string fxFolder;
        ClassPalette pal;
        Color? tint { get { return pal.Tint; } } // palette hue for the painted-art styles
        float atk, mult, knockback, life, critBonus, reach; // reach = how far this bolt flies (bolt.Range minus Fire's rangeCut)
        bool finisher;
        HeroController src;     // who fired it (kill credit, damage table)
        ushort netId;           // bolt id of the BoltFired / BoltEnd events (0 = no server)
        SpriteRenderer sr, glow;
        ArcaneBoltRig arcane;   // wizard layered missile (null until first needed)
        StreakBoltRig streak;   // cleric light arrow (legacy) / mechanic plasma bolt
        ClericAttackLightFx.Rig holy; // cleric light FX bolt (ClericLightLook.Active)
        MechanicAttackLightFx.Rig tech; // mechanic light FX bullet / shell (MechanicLightLook.Active)
        WizardAttackLightFx.Rig ice;    // wizard light FX bolt (ElementLightLook.Active, RO3 Soft Fantasy V1 2026-11-21)
        ArrowBoltRig arrowRig;          // archer arrow (BoltStyle.Arrow, 2026-11-26)
        VfxSet vfx;             // painted projectile sheet (null = procedural rig / sprite fallback)
        float animT;
        Zone homeZone;          // the pool is shared; a bolt flies in the zone that fired it
        readonly List<Monster> pierced = new List<Monster>(); // Pierce: monsters this shot already hit (each once)

        public static void Init(Transform parent) { root = parent; Pool.Clear(); }

        /// <summary>Ends the bolts `hero` fired: it just left the zone, and its id means nothing there any more.</summary>
        public static void RetireFor(HeroController hero)
        {
            for (int i = 0; i < Pool.Count; i++) if (Pool[i].gameObject.activeSelf && Pool[i].src == hero) Pool[i].gameObject.SetActive(false);
        }

        /// <summary>Ends every bolt in flight in `zone` (it is about to pause).</summary>
        public static void RetireIn(Zone zone)
        {
            for (int i = 0; i < Pool.Count; i++) if (Pool[i].gameObject.activeSelf && Pool[i].homeZone == zone) Pool[i].gameObject.SetActive(false);
        }

        /// <summary>Client, arriving on another map: every picture of a bolt belongs to the old one.</summary>
        public static void RetireAll()
        {
            for (int i = 0; i < Pool.Count; i++) if (Pool[i].gameObject.activeSelf) Pool[i].gameObject.SetActive(false);
        }

        /// <summary>Launches a bolt. On a headless server it is a plain moving hitbox (no renderers); `src` is credited for every hit.</summary>
        /// <param name="rangeCut">flown that much less than bolt.Range (the Mechanic's pistol muzzle is that far ahead of the body point the range is counted from)</param>
        public static ComboProjectile Fire(Vector2 pos, Vector2 dir, float angleDeg, BoltDef bolt, float atk, float mult, float knockback, bool finisher, string fxFolder, ClassPalette palette, float critBonus = 0f, HeroController src = null, ushort boltId = 0, float rangeCut = 0f)
        {
            bool fx = NetMode.RendersFx;
            Sprite art = fx && bolt.Style == BoltStyle.Sprite ? BurstFx.Art(fxFolder, bolt.Sprite, palette.Tint) : null;
            if (root == null || (fx && art == null && bolt.Style == BoltStyle.Sprite)) return null;
            ComboProjectile p = null;
            for (int i = 0; i < Pool.Count; i++) if (!Pool[i].gameObject.activeSelf) { p = Pool[i]; break; }
            if (p == null)
            {
                var go = new GameObject("Bolt");
                go.transform.SetParent(root, false);
                p = go.AddComponent<ComboProjectile>();
                if (fx)
                {
                    p.sr = go.AddComponent<SpriteRenderer>();
                    p.glow = ProceduralSprites.Child(go.transform, "Glow", null);
                    p.glow.sharedMaterial = FeelMaterials.Additive;
                }
                Pool.Add(p);
            }
            p.def = bolt; p.pos = pos; p.dir = dir; p.atk = atk; p.mult = mult; p.knockback = knockback; p.finisher = finisher; p.fxFolder = fxFolder; p.pal = palette; p.critBonus = critBonus; p.src = src; p.netId = boltId; p.predictedOwner = null;
            p.pierced.Clear();
            p.reach = Mathf.Max(1f, bolt.Range - rangeCut);
            p.life = p.reach / bolt.Speed;
            p.launchOffset = bolt.Style==BoltStyle.HolyArrow && AstralKinDemo.DeerLotus(src,out Vector2 lotus)
                ? lotus - pos - Vector2.up*VisualLift
                : bolt.Style==BoltStyle.Arrow && AstralKinDemo.FoxBowNock(src,out Vector2 bow) // fox Archer: drawn from the bow's arrow rest
                ? bow - pos - Vector2.up*VisualLift : Vector2.zero;
            p.homeZone = Zone.Main;
            if (!fx) { p.vfx = null; p.gameObject.SetActive(true); return p; } // headless: hitbox only
            p.sr.sprite = art; p.glow.sprite = art;
            p.sr.enabled = p.glow.enabled = bolt.Style == BoltStyle.Sprite;
            if (p.arcane != null) p.arcane.End();
            if (p.streak != null) p.streak.End();
            if (p.holy != null) p.holy.End();
            if (p.tech != null) p.tech.End();
            if (p.ice != null) p.ice.End();
            if (p.arrowRig != null) p.arrowRig.End();
            p.vfx = bolt.Style == BoltStyle.Sprite ? null : VfxSprites.For(bolt.Style);
            if (p.vfx != null) { p.BeginPainted(angleDeg, finisher); return p; }
            if (bolt.Style != BoltStyle.Sprite)
            {
                p.transform.localScale = Vector3.one; // the rigs size themselves
                p.transform.position = Vector3.zero;
                p.transform.rotation = Quaternion.identity;
                p.gameObject.SetActive(true);
                var at = p.DrawnBolt;
                if (bolt.Style == BoltStyle.Arcane && WizardAttackLightFx.Active)
                {
                    if (p.ice == null) p.ice = new WizardAttackLightFx.Rig(p.transform);
                    p.ice.Begin(at, WizardAttackLightFx.ShotFor(bolt), src == null || src == LocalPlayer.Hero);
                }
                else if (bolt.Style == BoltStyle.Arcane)
                {
                    if (p.arcane == null) p.arcane = new ArcaneBoltRig(p.transform);
                    p.arcane.Begin(at, angleDeg, bolt.Scale, palette);
                }
                else if (p.HolyLight)
                {
                    if (p.holy == null) p.holy = new ClericAttackLightFx.Rig(p.transform);
                    p.holy.Begin(at, bolt.ExplodeRadius > 0f, src == null || src == LocalPlayer.Hero);
                }
                else if (p.TechLight)
                {
                    if (p.tech == null) p.tech = new MechanicAttackLightFx.Rig(p.transform);
                    MechanicAttackLightFx.Shot shot = bolt.ExplodeRadius > 0f ? MechanicAttackLightFx.Shot.Shell : bolt.Scale > 1f ? MechanicAttackLightFx.Shot.Big : MechanicAttackLightFx.Shot.Bullet;
                    int behind = shot == MechanicAttackLightFx.Shot.Shell && dir.y > 0.7f ? GameConfig.OrderBase(pos.y - Rpg.RangedAimRules.BoltLift) - 2 : 0; // the shell fired up leaves the body away from the camera
                    p.tech.Begin(at, angleDeg, shot, src == null || src == LocalPlayer.Hero, behind);
                }
                else if (bolt.Style == BoltStyle.Arrow)
                {
                    if (p.arrowRig == null) p.arrowRig = new ArrowBoltRig(p.transform);
                    p.arrowRig.Begin(at, angleDeg, bolt.Scale, palette);
                }
                else
                {
                    if (p.streak == null) p.streak = new StreakBoltRig(p.transform);
                    p.streak.Begin(at, angleDeg, bolt.ExplodeRadius > 0f ? 1.25f : bolt.Style == BoltStyle.Plasma ? bolt.Scale : 1f, bolt.Style, palette); // Plasma: the Mechanic's big hit-3 bullet
                }
                return p;
            }
            p.sr.sortingOrder = FeelConfig.FxOrder - 10;
            p.glow.sortingOrder = FeelConfig.FxOrder - 9;
            p.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg); // art is painted flying to screen-right
            p.transform.localScale = new Vector3(bolt.Scale, bolt.Scale, 1f);
            p.transform.position = new Vector3(pos.x, pos.y + VisualLift, 0f);
            p.gameObject.SetActive(true);
            return p;
        }

        void OnDisable()
        {
            if (arcane != null) arcane.End();
            if (streak != null) streak.End();
            if (holy != null) holy.End();
            if (tech != null) tech.End();
            if (ice != null) ice.End();
            if (arrowRig != null) arrowRig.End();
        }

        /// <summary>Cleric bolt drawn by the light FX (ClericAttackLightFx) instead of the legacy streak rig.</summary>
        bool HolyLight { get { return def.Style == BoltStyle.HolyArrow && ClericLightLook.Active; } }

        /// <summary>Mechanic bullet / shell drawn by the light FX (MechanicAttackLightFx, 2026-11-21) instead of the painted frames.</summary>
        bool TechLight { get { return def.Style == BoltStyle.Plasma && MechanicLightLook.Active; } }

        /// <summary>Wizard bolt drawn by the light FX (WizardAttackLightFx, 2026-11-21) instead of the painted wizard-v4 frames / ArcaneBoltRig.</summary>
        bool IceLight { get { return def.Style == BoltStyle.Arcane && WizardAttackLightFx.Active; } }

        /// <summary>Battlemage: the bolt is still within PunchReach of the fist (the direct punch landed, Strike's +20 %), for the impact picture.</summary>
        bool FistLanded { get { return def.PunchReach > 0f && reach - life * def.Speed <= def.PunchReach; } }

        // Blend just the rendered bolt from the deer lotus onto the simulated path.
        Vector2 launchOffset;
        Vector2 DrawnBolt => pos + Vector2.up*VisualLift +
            launchOffset*Mathf.Clamp01(1f-(reach-life*def.Speed)/48f);

        void Update()
        {
            Zone.Enter(homeZone);
            float dt = GameClock.Dt;
            if (dt > 0f)
            {
                float dist = def.Speed * dt;
                int steps = Mathf.Max(1, Mathf.CeilToInt(dist / StepUnits)); // sub-step so a fast bullet cannot tunnel through a monster
                for (int i = 0; i < steps; i++)
                {
                    pos += dir * (dist / steps);
                      if (src != null && src.PracticeBot)
                      {
                          var player = GameSession.Hero;
                          if (player != null && !player.IsDead && (player.Position + Vector2.up * 7f - pos).sqrMagnitude < 81f)
                          {
                              bool blast = def.ExplodeRadius > 0f;
                              if (blast) ExplodeVisuals(); else HitFx(false);
                              player.TakePracticeHit(src.PracticeComboDamage(player)); // sparring bot bolt: ATK x its combo step multiplier vs the player's DEF
                              gameObject.SetActive(false);
                              return;
                          }
                          continue;
                      }
                    if (def.Pierce) { if (NetMode.IsAuthority) PierceHits(); else PierceVisuals(); continue; } // flies its whole range, hits every monster once
                    if ((NetMode.IsAuthority ? HitSomething() : predictedOwner != null && PredictedImpact())) { gameObject.SetActive(false); return; } // a client bolt is only a picture: the server decides what it hits
                }
                life -= dt;
                if (life <= 0f)
                {
                    if (NetMode.IsAuthority) NetEventBus.BoltEnd(netId, pos, false, true);
                    gameObject.SetActive(false);
                    return;
                }
            }
            if (!NetMode.RendersFx) return;
            if (vfx != null)
            {
                transform.position = DrawnBolt;
                Animate();
                return;
            }
            if (def.Style != BoltStyle.Sprite)
            {
                var at = DrawnBolt;
                if (def.Style == BoltStyle.Arrow) { if (arrowRig != null) arrowRig.Tick(at, dt); }
                else if (def.Style == BoltStyle.Arcane) { if (ice != null && IceLight) ice.Tick(at, dt); else arcane.Tick(at, dt); } else if (HolyLight && holy != null) holy.Tick(at); else if (TechLight && tech != null) tech.Tick(at); else streak.Tick(at, dt);
                return;
            }
            transform.position = new Vector3(pos.x, pos.y + VisualLift, 0f);
            glow.enabled = FeelConfig.FxOn;
            glow.color = tint.HasValue ? new Color(tint.Value.r, tint.Value.g, tint.Value.b, 0.5f) : new Color(1f, 0.95f, 0.85f, 0.75f);
        }

        bool HitSomething()
        {
            var box = new Rect(pos.x - def.W * 0.5f, pos.y - def.H * 0.5f, def.W, def.H);
            IReadOnlyList<Monster> monsters = Monster.All;
            for (int i = 0; i < monsters.Count; i++)
            {
                Monster m = monsters[i];
                if (m.IsDying || !box.Overlaps(m.Box)) continue;
                if (def.ExplodeRadius > 0f) Explode(); else Strike(m, dir * knockback, false);
                return true;
            }
            return false;
        }

        /// <summary>Pierce (Battlemage ice wave): every live monster the oriented wave box touches and this shot has not hit yet.</summary>
        bool PierceTouches(Monster m)
        {
            if (m.IsDying || pierced.Contains(m)) return false;
            Rect b = m.Box;
            return Rpg.PierceWaveRules.Overlaps(pos.x, pos.y, dir.x, dir.y, def.W, def.H, b.xMin, b.yMin, b.xMax, b.yMax);
        }

        /// <summary>Authority: hit each newly touched monster once (2.2x, crit roll, push along the wave); the shot flies on.</summary>
        void PierceHits()
        {
            IReadOnlyList<Monster> monsters = Monster.All;
            for (int i = 0; i < monsters.Count; i++)
            {
                Monster m = monsters[i];
                if (!PierceTouches(m)) continue;
                bool first = pierced.Count == 0;
                pierced.Add(m);
                bool crit = Random.value < CritChance + critBonus;
                int dmg = CombatMath.Damage(atk, mult * (crit ? 1.6f : 1f), m.Def);
                m.TakeHit(dmg, dir * knockback, crit, finisher, true, src);
                PierceHitFx(m);
                if (first && Mine) { GameClock.HitStop(FeelConfig.BoltHitStopMs(true)); CameraFollow.AddTrauma(FeelConfig.TraumaBlast); } // once per wave, the shooter only
            }
        }

        /// <summary>Client (predicted or another player's wave): the hit picture on each monster proxy it passes; the server deals the damage.</summary>
        void PierceVisuals()
        {
            IReadOnlyList<Monster> monsters = Monster.All;
            for (int i = 0; i < monsters.Count; i++)
            {
                Monster m = monsters[i];
                if (!PierceTouches(m)) continue;
                pierced.Add(m);
                PierceHitFx(m);
            }
        }

        void PierceHitFx(Monster m)
        {
            if (!NetMode.RendersFx) return;
            if (def.Style == BoltStyle.Arcane) ClassSfx.BoltImpact(HeroClass.Wizard, false);
            if (IceLight) WizardAttackLightFx.Impact(m.Feet, false, 0f, src, WizardAttackLightFx.Shot.Wave, false, dir);
            else RuneFx.Impact(m.Feet + new Vector2(0f, VisualLift), pal);
        }

        /// <summary>Impact visuals per style: wizard starburst + crystal shards, cleric gold pillar, mechanic starburst + sparks + dust.</summary>
        void HitFx(bool blast)
        {
            if (!NetMode.RendersFx) return;
            var at = pos + new Vector2(0f, VisualLift);
            switch (def.Style) // impact sound per class: zap / chime on a hit, explosion / burst for the finisher blast
            {
                case BoltStyle.Plasma: ClassSfx.BoltImpact(HeroClass.Mechanic, blast); break;
                case BoltStyle.Arcane: ClassSfx.BoltImpact(HeroClass.Wizard, blast); break;
                case BoltStyle.HolyArrow: ClassSfx.BoltImpact(HeroClass.Cleric, blast); break;
                case BoltStyle.Arrow: ClassSfx.BoltImpact(HeroClass.Archer, blast); break;
            }
            if (vfx != null) { PaintedHitFx(at, blast); return; }
            switch (def.Style)
            {
                case BoltStyle.Arcane: if (IceLight) WizardAttackLightFx.Impact(pos, blast, def.ExplodeRadius, src, WizardAttackLightFx.ShotFor(def), FistLanded, dir); else if (blast) RuneFx.FinisherBurst(at, def.ExplodeRadius, pal); else RuneFx.Impact(at, pal); break;
                case BoltStyle.HolyArrow: if (ClericLightLook.Active) ClericAttackLightFx.Impact(pos, blast, def.ExplodeRadius, src); else HolySmite.Impact(pos, blast); break;
                case BoltStyle.Plasma: if (TechLight) MechanicAttackLightFx.Impact(at, blast, def.ExplodeRadius, def.Scale > 1f && !blast, src); else MechanicFx.Impact(at, blast, pal); break;
                case BoltStyle.Arrow: ArrowBoltRig.Impact(at, def.Scale > 1f, pal); break;
            }
        }

        /// <summary>The local player's own bolt: screen shake / hit-stop are theirs only.</summary>
        bool Mine { get { return src != null && src == LocalPlayer.Hero; } }

        /// <summary>One crit-rolled hit; the damage roll happens on impact like the web.</summary>
        void Strike(Monster m, Vector2 knock, bool blast)
        {
            bool crit = Random.value < CritChance + critBonus;
            float m0 = mult;
            if (!blast && def.PunchReach > 0f && reach - life * def.Speed <= def.PunchReach) { m0 *= def.PunchBonus; knock = dir * def.PunchStagger; } // Battlemage: the fist itself landed
            int dmg = CombatMath.Damage(atk, m0 * (crit ? 1.6f : 1f), m.Def);
            m.TakeHit(dmg, knock, crit, blast, vfx != null || def.Style == BoltStyle.HolyArrow || def.Style == BoltStyle.Plasma || def.Style == BoltStyle.Arcane || def.Style == BoltStyle.Arrow, src); // a crit no longer doubles the push (2026-11-15)
            // Battlemage combo v2 (10/12 capture): the bolt flies on the hero's feet line and touches the monster box at its near edge, so its burst
            // floated beside / above a monster standing lower or higher; the picture end point (not the hit) moves to the monster: its feet line,
            // halfway into its body. Server and client both send / draw this point.
            if (!blast && def.PunchReach > 0f) pos = new Vector2(Mathf.Lerp(pos.x, m.Feet.x, 0.5f), m.Feet.y);
            if (!blast) { HitFx(false); NetEventBus.BoltEnd(netId, pos, false); }
            if (Mine) GameClock.HitStop(FeelConfig.BoltHitStopMs(blast));
            if (!blast && Mine) CameraFollow.AddTrauma(crit ? FeelConfig.TraumaCrit : FeelConfig.TraumaBolt); // a blast shakes once in Explode; only the shooter's screen
        }

        /// <summary>Burst at the projectile position: every live monster within the radius is hit once.</summary>
        void Explode()
        {
            IReadOnlyList<Monster> monsters = Monster.All;
            for (int i = 0; i < monsters.Count; i++)
            {
                Monster m = monsters[i];
                if (m.IsDying) continue;
                Vector2 d = m.Center - pos;
                float dist = d.magnitude;
                if (dist > def.ExplodeRadius) continue;
                Vector2 away = dist > 0.01f ? d / dist : dir;
                Strike(m, away * knockback, true);
            }
            ExplodeVisuals();
            NetEventBus.BoltEnd(netId, pos, true);
            if (Mine) CameraFollow.AddTrauma(FeelConfig.TraumaBlast); // only the shooter's screen shakes
        }

        void ExplodeVisuals()
        {
            HitFx(true);
            if (vfx == null && def.ExplodeFx != null && (def.Style == BoltStyle.Sprite || def.Style == BoltStyle.Arcane && !IceLight))
                BurstFx.Spawn(fxFolder, def.ExplodeFx, pos + new Vector2(0f, VisualLift), Random.value * 360f, 2f * def.ExplodeRadius / 40f, 0.32f, true, tint); // burst art spans 40 units
        }

        /// <summary>Client: the server says bolt `id` ended at `at` (hit, burst, or expired in the air): play the impact picture and retire the bolt.</summary>
        public static void EndRemote(ushort id, Vector2 at, bool exploded, bool expired)
        {
            if (id == 0) return;
            for (int i = 0; i < Pool.Count; i++)
            {
                ComboProjectile p = Pool[i];
                if (!p.gameObject.activeSelf || p.netId != id) continue;
                p.pos = at;
                if (!expired) { if (exploded) p.ExplodeVisuals(); else p.HitFx(false); }
                p.gameObject.SetActive(false);
                return;
            }
        }
    }
}
