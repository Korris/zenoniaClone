using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Meteor Knuckle V2.2 impact "Knuckle Crush" (ChatGPT, docs/reference/vfx-hybrid-recipe/meteor-knuckle-v2-chatgpt.md, V2 section 7 + V2.1 / V2.2
    /// impact tables). Times from I = the real contact (SkillBolt end = the damage frame), the blast stands on the ground = the damage centre:
    ///  I+0 Knuckle Crush flash 0.75 -> 1.65 H in 30 ms (alpha 1 -> 0.85 at 20 -> 0 at 65); the MK02 crown explosion peaking 2.35 x 1.35 H at
    ///  I+45-65 (4 fast frames, 4 slower ones, gone by I+300); ground fire shockwave reaching the damage radius at I+95, faded by I+220; 10 big
    ///  flame shards (0.16-0.32 H, 3-5 H/s, 65 % along the punch) + 18 embers; 4 hot smoke puffs at I+100-180; scorch 1.65-1.85 H from I+60
    ///  fading I+600-1160; orange ground light 0.45 / 0.95 / 0.65 / 0.2 / 0 at 0 / 30 / 90 / 180 / 280 ms; burn wisps on every monster caught.
    /// Camera (own cast): kick down 5.5 px / 120 ms + 1.5 px against the punch / 80 ms + rumble 1.9 px / 120 ms, all x 0.65 when the fist landed
    /// < 90 ms after the release (x 0.85 < 160 ms: the 8 px release recoil is still running), x 0.7 on auto-battle. No hit-stop.
    /// </summary>
    public static class WizardMeteorKnuckleImpact
    {
        static readonly List<Vector2> Caught = new List<Vector2>(8);
        static float H { get { return BattlemageLook.H; } }
        // MK02 frames: F1-F4 burst (peak F4 at I+48-75), F5-F8 tearing and breaking up until I+300
        static readonly float[] FrameT = { 0f, 16f, 33f, 50f, 83f, 117f, 167f, 217f, 250f };   // r4 review P1.5: faster burst, gone by I+250

        public static void Play(SkillContext ctx, SkillEffect e, Vector2 boltPos, Vector2 screenDir, float dim, float flightMs, bool tight = false, bool v3 = false)
        {
            Vector2 g = boltPos + new Vector2(0f, -6f);                           // SkillBolt flies at feet + 6: the blast stands on the ground
            float r = Mathf.Max(8f, e.ImpactRadius * ctx.Units), deg = Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg;
            Vector2 chest = new Vector2(0f, 0.6f * H), push = screenDir * 0.15f * H;
            var fx = ClericLightFx.Create("BmMeteorBlast", g, null, 1250f, dim);
            HeroController caster = ctx.Body.Hero;                                // the caster must read through the blast (close / aiming down)
            if (caster != null && (caster.Position.y < g.y - 2f || (caster.Position - g).magnitude < 1.2f * H)) fx.OverAt(GameConfig.OrderBase(caster.Position.y) - 14);
            Material crush = WizardMeteorKnuckleArt.Fist(WizardMeteorKnuckleArt.CrushFlash);
            float fl = tight ? 1.45f : 1.65f;                                     // r4 review P0.2: point-blank shot up -> 1.45 H flash
            fx.Upright(crush, ClericLightFx.Band.Over, false, 0f, 30f, 0.75f * H, fl * H, 0.75f * H, fl * H, 1f, push + chest, 10)
              .Upright(crush, ClericLightFx.Band.Over, false, 30f, 65f, fl * H, (fl + 0.1f) * H, fl * H, (fl + 0.1f) * H, 0.85f, push + chest, 10).Env(0f, 35f)
              // ground fire shockwave: 0.36 H -> the damage diameter at I+95 (alpha 0.9 -> 0.75), on to +5 % fading out by I+220
              .Ground(BattlemageHybridArt.FireCell(BattlemageHybridArt.FireRing, 0.6f), 0f, 95f, 0.36f * H, 2f * r, 0.9f, ClericLightFx.Squash, 40f, 6).Env(0f, 0f)
              .Ground(BattlemageHybridArt.FireCell(BattlemageHybridArt.FireRing, 0.6f), 95f, 220f, 2f * r, 2.1f * r, 0.75f, ClericLightFx.Squash, 40f, 6).Env(0f, 125f)
              // scorch 1.65-1.85 H from I+60, fading I+600 -> I+1160 (plain alpha: dark on dark maps stays readable by its hot cracks)
              .Ground(BattlemageHybridArt.FireCell(BattlemageHybridArt.Scorch, 0.3f), 60f, 1160f, 1.65f * H, 1.85f * H, 0.75f, ClericLightFx.Squash, 0f, 2).Env(80f, 560f)
              // orange ground light, radius 1.55 H
              .Ground(BattlemageLook.Fill(BattlemageLook.Blaze), 0f, 280f, 2.6f * H, 3.1f * H, 0.75f, ClericLightFx.Squash, 0f, 1).Kind(LayerKind.Glow).Env(30f, 190f);
            Explosion(fx, push, screenDir, tight);
            WizardLightSkills.Pulses(fx, ctx.Def.Id, 40f, BattlemageLook.Flash(BattlemageLook.Blaze), 10f, 22f, push + chest, 0.5f);
            Debris(fx, g, chest, deg, tight);
            Burns(g, r, e.Status.Ms > 0 ? e.Status.Ms : 3000, dim);
            // V4 Squash & stretch: every monster caught in the blast flattens 22 % on the contact and rebounds (own cast only, view only)
            if (WizardMeteorKnucklePrinciples.SquashStretch && ctx.Body.IsLocal && FeelConfig.FxOn)
                foreach (Monster m in Monster.All)
                    if (m != null && !m.IsDying && (m.Feet - g).sqrMagnitude <= (r + 8f) * (r + 8f)) m.ImpactSquash(0.22f);
            if (v3) GroundCrush(fx, g, screenDir, deg);
            if (ctx.Body.IsLocal && FeelConfig.FxOn)
            {
                float k = (flightMs < 90f ? 0.65f : flightMs < 160f ? 0.85f : 1f) * (AutoBattle.On ? 0.7f : 1f);
                // V3 phase D: the grind into the ground lands as a vertical jolt 7 px / 130 ms (V2.4 5.5 / 120); same close-release damping, 11 px cap
                if (v3) CameraFollow.KickDown(7f * k, 130f);
                else CameraFollow.KickDown(5.5f * k, 120f);
                CameraFollow.KickDirectional(-screenDir, 1.5f * k, 80f);
                CameraFollow.Rumble(1.9f * Mathf.Sqrt(k), 120f);
            }
        }

        /// <summary>The MK02 crown explosion, one quad per painted frame, foot on the ground, visible 2.35 x 1.35 H at the peak frame
        /// (it covers ~97 % of its cell), stretched 1.12 x along a sideways punch until I+75 (momentum).</summary>
        static void Explosion(ClericLightFx fx, Vector2 push, Vector2 screenDir, bool tight)
        {
            float d = 2.35f / 0.97f * H;
                        for (int i = 0; i < WizardMeteorKnuckleArt.Frames; i++)
            {
                float t0 = FrameT[i], t1 = FrameT[i + 1] + 3f, mid = 0.5f * (t0 + t1);
                float a = mid < 85f ? 1f : mid < 130f ? Mathf.Lerp(0.95f, 0.85f, (mid - 85f) / 45f) : mid < 180f ? Mathf.Lerp(0.85f, 0.7f, (mid - 130f) / 50f) : Mathf.Lerp(0.7f, 0.35f, (mid - 180f) / 70f);
                bool wide = t0 >= 30f && t0 < 85f;                                // r4 review P1.5: the flat sideways burst at I+33-83
                float w = d * (wide ? 1.12f : 1f), ht = d * (wide ? 0.85f : 1f);
                if (tight) { w = d * 0.83f; ht = d * (wide ? 0.92f : 1f); a *= 0.5f; t0 *= 0.88f; t1 *= 0.88f; }   // r6 review P1.3: 1.95 x 1.25 H, 220 ms
                Vector2 off = push * (i < 4 ? 1f : 1.6f) + new Vector2(0f, (WizardMeteorKnuckleArt.FootK - 0.5f) * ht);
                fx.Upright(WizardMeteorKnuckleArt.Explosion(i), ClericLightFx.Band.Over, false, t0, t1, w, w, ht, ht, a, off, 7).Env(0f, i == WizardMeteorKnuckleArt.Frames - 1 ? 50f : 0f);
            }
        }

        /// <summary>V3 "Volcanic Groundbreaker" crush on the ground (storyboard I+0 / I+60 / I+600): a radial lava fracture 1.9 H wide under the
        /// blast (hot I+0-520, cooled glow lingering to I+1150), the ground lit orange, and slow lingering smoke over the crack I+280-900.</summary>
        static void GroundCrush(ClericLightFx fx, Vector2 g, Vector2 screenDir, float deg)
        {
            Material star = WizardMeteorKnuckleArt.CrackStar();
            fx.Ground(star, 0f, 520f, 1.2f * H, 1.9f * H, 0.95f, 0.42f, 0f, 3).Turn(0f).Pop(50f).Env(0f, 220f)
              .Ground(WizardMeteorKnuckleArt.HasCrackStar ? WizardMeteorKnuckleArt.CrackStar(0.25f) : star, 380f, 1150f, 1.9f * H, 1.9f * H, 0.6f, 0.42f, 0f, 2).Turn(0f).Env(140f, 480f);
            if (!WizardMeteorKnucklePrinciples.FollowThrough) return;            // V4: the lingering smoke is follow-through
            var linger = new HybridFxEmitter(fx, "LingerSmoke", WizardMeteorKnuckleArt.SmokeSheet, BattlemageHybridArt.Grid, WizardMeteorKnuckleArt.SmokeFirst(2), WizardMeteorKnuckleArt.SmokeCount,
                HybridFxEmitter.Anim.Pick, grow: true, orderOffset: -4, max: 5);
            Vector2 back = -new Vector2(screenDir.x, 0f) * 0.6f * H;
            fx.At(280f, f => linger.Burst(3, g, new Vector2(0f, 0.25f * H) + back, 90f, 40f, 0.25f * H, 0.45f * H, 0.45f * H, 0.7f * H, new Color(0.85f, 0.8f, 0.78f, 0.25f), 0.24f, 0.28f, 30f));   // V3.2 P2: brown blots on snow -> alpha 0.25, <= 280 ms
        }

        static void Debris(ClericLightFx fx, Vector2 g, Vector2 chest, float deg, bool tight)
        {
            var shards = new HybridFxEmitter(fx, "Shrapnel", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Wisp0, BattlemageHybridArt.Wisps,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 120f, 5f, orderOffset: 8, max: 18);
            var embers = new HybridFxEmitter(fx, "ImpactEmbers", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Ember0, BattlemageHybridArt.Embers,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Stretch, 60f, 6f, orderOffset: 9, max: 24).Trails(ClericLightLook.Trail(BattlemageLook.Blaze), 0.35f, 0.35f);
            var smoke = new HybridFxEmitter(fx, "HotSmoke", WizardMeteorKnuckleArt.SmokeSheet, BattlemageHybridArt.Grid, WizardMeteorKnuckleArt.SmokeFirst(2), WizardMeteorKnuckleArt.SmokeCount,
                HybridFxEmitter.Anim.Pick, grow: true, orderOffset: -3, max: 6);
            var wisps = new HybridFxEmitter(fx, "Rising", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Wisp0, BattlemageHybridArt.Wisps, HybridFxEmitter.Anim.Pick, orderOffset: 2);
            fx.At(0f, f =>
              {
                  shards.Burst(4, g, chest, deg, 40f, 3.5f * H, 5.5f * H, 0.22f * H, 0.34f * H, Color.white, 0.22f, 0.32f, 240f);     // r4 review: 4 big chunks first
                  shards.Burst(tight ? 2 : 4, g, chest, deg, 60f, 3f * H, 5f * H, 0.16f * H, 0.26f * H, Color.white, 0.22f, 0.36f, 280f);
                  if (!tight) shards.Burst(4, g, chest, deg + 180f, 110f, 2.5f * H, 4f * H, 0.16f * H, 0.28f * H, Color.white, 0.22f, 0.33f, 200f);
                  else shards.Burst(2, g, chest, deg + 180f, 60f, 2.5f * H, 4f * H, 0.16f * H, 0.24f * H, Color.white, 0.2f, 0.3f, 200f);   // ~70 % away from the caster
                  embers.Burst(18, g, chest, deg, 120f, 4f * H, 7f * H, 0.04f * H, 0.1f * H, Color.white, 0.12f, 0.26f, 0f, true);
              });
            // V4 Follow-through off: the blast stops at once (no late smoke / rising wisps / tumbling rocks)
            if (!WizardMeteorKnucklePrinciples.FollowThrough) return;
            // V4 Follow-through: 6 heavy magma rocks keep tumbling after the burst (gravity, light drag, 0.55-0.8 s, spinning) + 8 long-lived
            // embers drifting up and settling; the bright burst is over by I+250 while these land around I+600-800
            var tumble = new HybridFxEmitter(fx, "Tumble", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Wisp0, BattlemageHybridArt.Wisps,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 9f * H, 0.6f, orderOffset: 7, max: 8);
            var drift = new HybridFxEmitter(fx, "DriftEmbers", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Ember0, BattlemageHybridArt.Embers,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, -0.6f * H, 1.2f, orderOffset: 9, max: 10);
            fx.At(20f, f =>
              {
                  tumble.Burst(f.Count(tight ? 3 : 6), g, new Vector2(0f, 0.35f * H), 90f, 70f, 2.4f * H, 3.6f * H, 0.12f * H, 0.2f * H, new Color(0.62f, 0.32f, 0.24f, 1f), 0.55f, 0.8f, 420f);
                  drift.Burst(f.Count(8), g, new Vector2(0f, 0.5f * H), 90f, 80f, 0.6f * H, 1.4f * H, 0.04f * H, 0.08f * H, Color.white, 0.6f, 0.95f, 0f);
              })
              .At(100f, f => smoke.Burst(2, g, new Vector2(0f, 0.35f * H), 90f, 50f, 0.4f * H, 0.7f * H, 0.32f * H, 0.48f * H, new Color(1f, 1f, 1f, 0.33f), 0.35f, 0.5f, 40f))
              .At(160f, f => smoke.Burst(2, g, new Vector2(0f, 0.45f * H), 90f, 60f, 0.4f * H, 0.7f * H, 0.32f * H, 0.48f * H, new Color(1f, 1f, 1f, 0.3f), 0.35f, 0.5f, 40f))
              .At(250f, f => wisps.Burst(5, g, new Vector2(0f, 0.1f * H), 90f, 35f, 12f, 26f, 0.12f * H, 0.22f * H, Color.white, 0.3f, 0.5f, 40f));
        }

        /// <summary>Burn: 2-3 small painted flame wisps (0.18-0.30 H) over every monster in the blast for the burn's time, a flare at each 1 s tick
        /// (strangers' casts: none). No camera on burn ticks.</summary>
        static void Burns(Vector2 centre, float r, int ms, float dim)
        {
            if (ClericLightFx.TierOf(dim) == FxTier.Far) return;
            Caught.Clear();
            foreach (Monster m in Monster.All)
                if (m != null && !m.IsDying && (m.Feet - centre).sqrMagnitude <= (r + 6f) * (r + 6f) && Caught.Count < 6) Caught.Add(m.Feet);
            for (int i = 0; i < Caught.Count; i++)
            {
                Vector2 feet = Caught[i];
                var b = ClericLightFx.Create("BmBurn", feet, null, ms, dim);
                var w = new HybridFxEmitter(b, "BurnWisps", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Wisp0, BattlemageHybridArt.Wisps, HybridFxEmitter.Anim.Pick);
                for (int t = 300; t < ms; t += 300)
                {
                    bool tick = t % 1000 < 300;
                    b.At(t, f => w.Burst(tick ? 3 : 2, feet, new Vector2(0f, 0.5f * H), 90f, 30f, 8f, 16f, (tick ? 0.22f : 0.18f) * H, (tick ? 0.3f : 0.24f) * H, new Color(1f, 1f, 1f, 0.8f), 0.3f, 0.45f, 30f));
                }
            }
        }

        /// <summary>Distance from the bolt start to where SkillBolt will first touch a live monster box (same circle test, 2 u steps), the full
        /// range when nothing is in the way (copy of the Cryo Punch fist's predictor, kept here so neither skill depends on the other).</summary>
        public static float PredictContact(SkillContext ctx, SkillEffect e, Vector2 from, Vector2 dir)
        {
            float range = e.Range * ctx.Units, rad = Mathf.Max(0.5f, e.Width) * ctx.Units * 0.5f;
            var all = Monster.All;
            for (float d = 0f; d < range; d += 2f)
            {
                Vector2 p = from + dir * d;
                for (int i = 0; i < all.Count; i++)
                {
                    Monster m = all[i];
                    if (m == null || m.IsDying) continue;
                    Rect b = m.Box;
                    if (SkillGeometry.InCircle(p.x, p.y, rad, b.xMin, b.yMin, b.xMax, b.yMax)) return Mathf.Max(4f, d);
                }
            }
            return range;
        }
    }
}
