using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Meteor Knuckle V2.1 / V2.2 wind-up and launch (ChatGPT, docs/reference/vfx-hybrid-recipe/meteor-knuckle-v2-chatgpt.md: user "từ lúc nó chưởng
    /// cục lửa ra là đã ko hầm hố rồi" -> the LAUNCH carries most of the weight, it must hit hard even into empty ground).
    ///  - Charge (cast -> SkillTable release, 300 ms; ChatGPT ms scaled by release / 300): fire wraps the gauntlet, the magma FIST forms on it
    ///    0.4 -> 1.05 H by 230, is squeezed to 0.65 H by 285 with 20 embers + 8 short streaks sucked in, two counter-turning compression rings
    ///    (1.5 -> 0.6 H / 0.95 -> 0.4 H), gauntlet glow; cracks flash in the last 15 ms. No camera motion (the quiet makes the release land).
    ///  - Launch (the release frame, from the bolt's constructor): white-hot flash 1.15 x 0.85 H / 45 ms, the 8-frame MK07 muzzle blast peaking
    ///    at 2.2 x 1.45 H at +33 ms (gone by +150), secondary flame fan, 2 upright pressure rings (0.45 -> 1.65 H / 110 ms and 0.8 -> 2 H /
    ///    170 ms from +25, sliding along the punch), backblast behind the fist, 4 exhaust smoke puffs, 10 speed lines, 16 embers, ground flash;
    ///    stays where it was fired (world space). Camera (own cast): recoil 8 px against the punch over 140 ms (swing back -1.5 px at 70 ms),
    ///    kick down 2 px / 95 ms, rumble 2.8 px / 170 ms; auto-battle 70 %; NO hit-stop.
    /// </summary>
    public static class WizardMeteorKnuckleLaunch
    {
        static float H { get { return BattlemageLook.H; } }

        public static void Charge(SkillContext ctx)
        {
            float release = Mathf.Max(120f, WizardGauntletChargeFx.ReleaseMs(ctx.Def)), k = release / 300f;
            Vector2 feet = ctx.Feet, at = HeroFx.WizardFist(feet, ctx.Dir) - feet;
            var fx = ClericLightFx.Create("BmMeteorCharge", feet, ctx.Body.Hero, release + 120f, ClericLightFx.DimFor(ctx.Body.Hero, null));
            float deg = HybridFxAssets.ScreenAngle(feet, ctx.Dir), turn;
            bool mirror;
            int view = WizardMeteorKnuckleArt.View(deg, out mirror, out turn);
            float e = WizardMeteorKnuckleArt.ViewEdgeH[view] / 1.85f * H, sx = mirror ? -1f : 1f;   // quad edge per H of fist length
            Vector2 fwd = BattlemageLook.Dir(deg);
            Material glow = BattlemageLook.Flash(BattlemageLook.Blaze);
            bool sideOn = view == WizardMeteorKnuckleArt.Side && WizardMeteorKnuckleArt.HasCompress;
            Material forming = sideOn ? WizardMeteorKnuckleArt.Compress(WizardMeteorKnuckleArt.WrappedGauntlet) : WizardMeteorKnuckleArt.Fist(view);
            if (sideOn) e = H / 0.6f;
            Material flash = WizardMeteorKnuckleArt.Compress(WizardMeteorKnuckleArt.CompressFlash, 0.9f) ?? WizardMeteorKnuckleArt.Contact(WizardMeteorKnuckleArt.ContactFlash, 0.9f);
            // V4 Anticipation (WizardMeteorKnucklePrinciples): the hero leans back + crouches, the forming fist is pulled BACK (0.2 -> -0.12 H
            // along the punch) while it grows, then held cocked; the release snaps it forward. Off: the V3.2 static forming fist.
            bool anticip = WizardMeteorKnucklePrinciples.Anticipation;
            Vector2 pull = anticip ? -fwd * 0.22f * H : Vector2.zero, pull2 = anticip ? -fwd * 0.1f * H : Vector2.zero;
            HeroController me = ctx.Body.Hero;
            if (me != null && me.View != null && FeelConfig.FxOn)
                me.View.PlayPunchKick(BattlemageLook.Dir(deg), release, 0.14f * H, anticip, WizardMeteorKnucklePrinciples.FollowThrough);
            // gauntlet glow 1.3 H, additive 0.22-0.35
            fx.Upright(glow, ClericLightFx.Band.Front, false, 0f, release + 20f, 0.6f * H, 1.3f * H, 0.6f * H, 1.3f * H, 0.32f, at, 3).Env(120f * k, 20f)
              // the fist forming on the gauntlet: 0.4 -> 1.05 H (0-230), squeezed to 0.65 H (230-285), held to the release. Side-on punches use the
              // MK10 painting (the real gauntlet being wrapped in magma, rock body ~60 % of its cell), the other angles the matching fist view
              .Upright(forming, ClericLightFx.Band.Front, false, 60f * k, 230f * k, 0.4f * e * sx, 1.05f * e * sx, 0.4f * e, 1.05f * e, 0.95f, at + fwd * 0.2f * H, 6).Turn(turn).Env(60f * k, 0f).Move(pull)
              .Upright(forming, ClericLightFx.Band.Front, false, 230f * k, release + 6f, 1.05f * e * sx, 0.6f * e * sx, 1.05f * e, 0.6f * e, 1f, at + fwd * 0.2f * H + pull, 6).Turn(turn).Move(pull2)
              // cracks flash white-hot just before the punch (MK10 compact compression flash)
              .Upright(flash, ClericLightFx.Band.Front, false, release - 18f, release + 10f, 0.5f * H, 0.95f * H, 0.5f * H, 0.95f * H, 0.95f, at + fwd * 0.2f * H + pull + pull2, 8).Pop(15f);
            if (anticip) AnticipationExtras(fx, at, fwd, release, k);
            if (WizardMeteorKnuckleArt.V3) GroundHeat(fx, ctx, at, release, k);
            bool mk10 = WizardMeteorKnuckleArt.HasCompress;
            var ring = mk10 ? new HybridFxEmitter(fx, "ChargeRings", WizardMeteorKnuckleArt.CompressSheet, 2, WizardMeteorKnuckleArt.CompressRingThick, 1, HybridFxEmitter.Anim.Pick, orderOffset: 2, max: 2)
                            : new HybridFxEmitter(fx, "ChargeRings", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.FireRing, 1, HybridFxEmitter.Anim.Pick, orderOffset: 2, max: 4);
            var ring2 = mk10 ? new HybridFxEmitter(fx, "ChargeRingsThin", WizardMeteorKnuckleArt.CompressSheet, 2, WizardMeteorKnuckleArt.CompressRingThin, 1, HybridFxEmitter.Anim.Pick, orderOffset: 2, max: 2) : ring;
            var wisps = new HybridFxEmitter(fx, "ChargeWisps", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Wisp0, BattlemageHybridArt.Wisps, HybridFxEmitter.Anim.Pick, orderOffset: 1, max: 8);
            var embers = new HybridFxEmitter(fx, "ChargeEmbers", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Ember0, BattlemageHybridArt.Embers,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Stretch, orderOffset: 3, max: 32);
            // two counter-turning compression rings (size curve of the emitter: 0.7 -> 1 -> 0.45 of the start size = 1.5 -> 0.6 H)
            fx.At(40f * k, f =>
            {
                Vector3 p = HybridFxAssets.Point(f.Anchor, at);
                float life = (release - 40f * k) / 1000f;
                ring.Emit(p, Vector3.zero, 1.45f * H, new Color(1f, 1f, 1f, view == WizardMeteorKnuckleArt.Up ? 0.55f : 0.65f), life, 0f, 540f);   // r6 review P2: 0.85 hid the magma
                ring2.Emit(p, Vector3.zero, 0.92f * H, new Color(1f, 1f, 1f, 0.75f), life, 90f, -720f);
            });
            // 6 flame wisps wrapping the gauntlet 0-100 ms
            fx.At(0f, f => wisps.Burst(6, f.Anchor, at, 90f, 180f, 4f, 10f, 0.25f * H, 0.45f * H, Color.white, 0.12f * k, 0.2f * k, 220f));
            // 20 embers + 8 short streaks sucked in from 0.75-1.15 H, speeding up (2.5 -> 6 H/s)
            for (int w = 0; w < 4; w++)
            {
                float t = (60f + w * 50f) * k, speed = Mathf.Lerp(2.5f, 6f, w / 3f) * H;
                int n = w < 3 ? 6 : 4;
                fx.At(t, f => Suck(embers, f, at, f.Count(n), speed, 0.05f, 0.12f));
                if (w >= 2) fx.At(t + 20f * k, f => Suck(embers, f, at, f.Count(4), speed * 1.3f, 0.12f, 0.22f));   // short streaks: long ones read as stray blades around the hero
            }
        }

        /// <summary>V3 phase A (ChatGPT): from 200 ms a small hot crack (0.65 H, alpha 0.65) opens on the ground under the gauntlet and 5 magma
        /// rock chips are pulled in: the wind-up already says "a heavy punch INTO the ground", not a bolt like Cryo Punch.</summary>
        static void GroundHeat(ClericLightFx fx, SkillContext ctx, Vector2 at, float release, float k)
        {
            Vector2 d = ctx.Dir.sqrMagnitude > 0f ? ctx.Dir.normalized : Vector2.right;
            Vector2 under = new Vector2(at.x, 0f) + d * 0.65f * H;                // r1 P2: 0.3 H further along the punch, not under the feet
            fx.Ground(WizardMeteorKnuckleArt.CrackStar(0.5f), 200f * k, release + 300f, 0.35f * H, 0.65f * H, 0.5f, 0.42f, 0f, 3, under).Turn(0f).Env(40f * k, 260f)
              .Ground(BattlemageLook.Fill(BattlemageLook.Blaze), 200f * k, release + 60f, 0.5f * H, 0.9f * H, 0.4f, ClericLightFx.Squash, 0f, 2, under).Kind(LayerKind.Glow).Env(40f * k, 50f);
            var rocks = new HybridFxEmitter(fx, "ChargeRocks", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Wisp0, BattlemageHybridArt.Wisps,
                HybridFxEmitter.Anim.Pick, orderOffset: 3, max: 6);
            fx.At(160f * k, f => Suck(rocks, f, at, f.Count(5), 3.5f * H, 0.08f, 0.14f, new Color(0.62f, 0.3f, 0.22f, 1f)));
        }

        /// <summary>V4 Anticipation extras: ground dust (smoke sheet, warm grey, alpha 0.3) dragged in along the ground toward the feet from
        /// 1.2-1.6 H, a second ring of embers sucked in at 4-7 H/s in the last third, and a subtle warm glow under the cocked fist that grows
        /// 0.5 -> 1.1 H until the release (the build-up must read before the punch).</summary>
        static void AnticipationExtras(ClericLightFx fx, Vector2 at, Vector2 fwd, float release, float k)
        {
            var dust = new HybridFxEmitter(fx, "ChargeDust", WizardMeteorKnuckleArt.SmokeSheet, BattlemageHybridArt.Grid, WizardMeteorKnuckleArt.SmokeFirst(0), WizardMeteorKnuckleArt.SmokeCount,
                HybridFxEmitter.Anim.Pick, orderOffset: -2, max: 8);
            var embers = new HybridFxEmitter(fx, "ChargeEmbers2", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Ember0, BattlemageHybridArt.Embers,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Stretch, orderOffset: 3, max: 16);
            Vector2 ground = new Vector2(0f, 0.08f * H);
            fx.At(30f * k, f =>
            {
                for (int i = 0; i < f.Count(6); i++)
                {
                    float a = i * 60f + Random.Range(-20f, 20f), r = Random.Range(1.2f, 1.6f) * H;
                    Vector2 off = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), 0.45f * Mathf.Sin(a * Mathf.Deg2Rad)) * r;
                    float life = Mathf.Max(0.12f, (release - 30f * k) / 1000f * 0.9f);
                    dust.Emit(HybridFxAssets.Point(f.Anchor, ground + off), HybridFxAssets.Vel(-off / life * 0.85f), Random.Range(0.3f, 0.45f) * H,
                              new Color(0.9f, 0.82f, 0.74f, 0.3f), life, Random.Range(0f, 360f), Random.Range(-120f, 120f));
                }
            });
            fx.At(0.62f * release, f => Suck(embers, f, at, f.Count(8), 5f * H, 0.05f, 0.1f));
            fx.At(0.8f * release, f => Suck(embers, f, at, f.Count(6), 7f * H, 0.06f, 0.12f));
            fx.Upright(BattlemageLook.Flash(BattlemageLook.Blaze), ClericLightFx.Band.Behind, false, 80f * k, release + 30f, 0.5f * H, 1.1f * H, 0.5f * H, 1.1f * H, 0.22f,
                       at - fwd * 0.05f * H, 1).Env(120f * k, 30f);
        }

        static void Suck(HybridFxEmitter em, ClericLightFx f, Vector2 at, int n, float speed, float s0, float s1) { Suck(em, f, at, n, speed, s0, s1, Color.white); }

        static void Suck(HybridFxEmitter em, ClericLightFx f, Vector2 at, int n, float speed, float s0, float s1, Color tint)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Random.Range(0f, 360f), r = Random.Range(0.75f, 1.15f) * H;
                Vector2 off = BattlemageLook.Dir(a) * r;
                em.Emit(HybridFxAssets.Point(f.Anchor, at + off), HybridFxAssets.Vel(-off.normalized * speed), Random.Range(s0, s1) * H, tint, Mathf.Clamp(r / speed, 0.1f, 0.22f), 90f - a);
            }
        }

        /// <summary>The release frame: muzzle blast + pressure rings + backblast + smoke + speed lines + embers where the fist leaves the gauntlet
        /// (`fist` = ground anchor + picture offset of the gauntlet), `deg` = punch angle on screen. Camera kick for the local caster.</summary>
        public static void Launch(SkillContext ctx, float deg, float dim, int underOrder = int.MinValue, bool tight = false, bool v3 = false)
        {
            Vector2 feet = ctx.Feet, at = HeroFx.WizardFist(feet, ctx.Dir) - feet, fwd = BattlemageLook.Dir(deg);
            bool left = Mathf.Cos(deg * Mathf.Deg2Rad) < 0f;
            float flipY = left ? -1f : 1f;                                       // flying left: mirror instead of turning the painting upside down
            var fx = ClericLightFx.Create("BmMeteorLaunch", feet, null, 650f, dim);
            if (underOrder != int.MinValue) fx.OverAt(underOrder);              // close target: blast + rings under the fist that overlaps the caster
            // white-hot release flash 1.15 x 0.85 H, 45 ms
            fx.Upright(WizardMeteorKnuckleArt.Contact(WizardMeteorKnuckleArt.ContactFlash, 0.9f), ClericLightFx.Band.Over, false, 0f, 45f, 0.8f * H, 1.15f * H, 0.6f * H, 0.85f * H * flipY, 1f, at + fwd * 0.15f * H, 9).Turn(deg)
              // secondary flame fan 1.65 x 1.3 H, 180 ms, alpha 0.75
              .Upright(WizardMeteorKnuckleArt.Contact(WizardMeteorKnuckleArt.SmallMuzzle), ClericLightFx.Band.Over, false, 5f, 185f, 1.2f * H, 1.95f * H, 1.0f * H * flipY, 1.55f * H * flipY, 0.75f,
                       at + fwd * 0.75f * H, 5).Turn(deg).Env(0f, 110f)
              // backblast 1.0 x 0.65 H behind the fist, 150 ms (behind the caster's body)
              .Upright(WizardMeteorKnuckleArt.Contact(WizardMeteorKnuckleArt.Backblast), ClericLightFx.Band.Behind, false, 0f, 150f, 0.8f * H, 1.2f * H, 0.55f * H * flipY, 0.8f * H * flipY, tight ? 0.35f : 0.85f,
                       at - fwd * 0.5f * H, 2).Turn(deg).Env(0f, 90f)
              // ground flash under the punch, 1.2 H radius, 100 ms
              .Ground(BattlemageLook.Fill(BattlemageLook.Blaze), 0f, 110f, 1.2f * H, 2.4f * H, 0.6f, ClericLightFx.Squash, 0f, 1, fwd * 0.6f * H).Kind(LayerKind.Glow).Env(0f, 80f);
            MuzzleBlast(fx, at, fwd, deg, flipY, tight, v3);
            // r2: the rings stay round the wrist (sliding 0.1 / 0.2 H, not over the knuckles) and sort under the fist
            // r4 review P1.3: brief pressure waves, not fire portals (inner 85 ms / 1.65 H / 0.85, outer from +17 ms, 125 ms / 1.9 H / 0.45);
            // P0.2 point-blank shot up: inner 1.25 H only
            PressureRing(fx, at, fwd, deg, 0f, 85f, 0.45f, tight ? 1.25f : 1.65f, 0.1f, 0.85f);
            if (!tight) PressureRing(fx, at, fwd, deg, 17f, 142f, 0.8f, 1.9f, 0.2f, 0.45f);
            Particles(fx, at, deg);
            if (ctx.Body.IsLocal && FeelConfig.FxOn)
            {
                float a = AutoBattle.On ? 0.7f : 1f;
                // V3 phase B: the punch drives DOWN into the ground: recoil 6.5 px against it + kick down 4.5 px (V2.4: 8 + 2)
                CameraFollow.KickRecoil(-fwd, (v3 ? 6.5f : 8f) * a, 140f);
                CameraFollow.KickDown((v3 ? 4.5f : 2f) * a, 95f);
                CameraFollow.Rumble(2.8f * a, 170f);
            }
        }

        // MK07 frames: F1-F3 burst (peak at +33 ms), F4-F8 tearing and breaking up, gone by +120 ms (r4 review P1.2: alpha 0.85 / 0.45 / 0.1 at 33 / 65 / 100)
        static readonly float[] MuzzleT = { 0f, 10f, 20f, 36f, 52f, 68f, 84f, 102f, 120f };

        static void MuzzleBlast(ClericLightFx fx, Vector2 at, Vector2 fwd, float deg, float flipY, bool tight, bool v3)
        {
            // r4 review P1.2: 1.85 H long (the fist must stay the leading shape, not a fire dragon), pulled 0.18 H back to the wrist; point-blank up 1.55 H
            float edge = (tight ? 1.55f : v3 ? 1.65f : 1.85f) / 0.91f * H;                    // the peak frame covers ~91 % of its cell
            Vector2 centre = at + fwd * ((0.5f - WizardMeteorKnuckleArt.MuzzleOriginX) * edge - (v3 ? 0.28f : 0.18f) * H);   // V3.2 P2: 0.1 H further back, knuckles lead
            for (int i = 0; i < WizardMeteorKnuckleArt.Frames; i++)
            {
                float t0 = MuzzleT[i], t1 = MuzzleT[i + 1] + 3f, mid = 0.5f * (t0 + t1);
                float a = mid < 20f ? 1f : mid < 33f ? Mathf.Lerp(1f, 0.85f, (mid - 20f) / 13f) : mid < 65f ? Mathf.Lerp(0.85f, 0.45f, (mid - 33f) / 32f) : Mathf.Lerp(0.45f, 0.1f, (mid - 65f) / 35f);
                if (tight) a *= 0.75f;
                float s = i < 2 ? Mathf.Lerp(0.85f, 1f, i / 2f) : 1f;              // +17 ms ~85 % of the size, full at the peak
                fx.Upright(WizardMeteorKnuckleArt.Muzzle(i), ClericLightFx.Band.Over, false, t0, t1, edge * s, edge * s, edge * s * flipY, edge * s * flipY, a, centre, 7).Turn(deg);
            }
        }

        /// <summary>Upright pressure ring at the fist, perpendicular to the punch, d0 -> d1 H while sliding `slide` H along it.</summary>
        static void PressureRing(ClericLightFx fx, Vector2 at, Vector2 fwd, float deg, float t0, float t1, float d0, float d1, float slide, float alpha)
        {
            bool painted = WizardMeteorKnuckleArt.HasRing;
            float turn = painted ? deg : deg + 90f, k = painted ? 1f / 0.86f : 1f / 0.84f;  // MK08 ring 86 % of its cell tall; flat MK03 ring 84 % wide, turned on its side
            int frames = painted ? 4 : 1;
            float step = (t1 - t0) / frames;
            for (int i = 0; i < frames; i++)
            {
                float a0 = t0 + i * step, a1 = a0 + step + 2f, u0 = (float)i / frames, u1 = (float)(i + 1) / frames;
                float w0 = Mathf.Lerp(d0, d1, Ease(u0)) * k * H, w1 = Mathf.Lerp(d0, d1, Ease(u1)) * k * H;
                fx.Upright(WizardMeteorKnuckleArt.Ring(i), ClericLightFx.Band.Over, false, a0, a1, w0, w1, w0, w1, alpha * (1f - 0.6f * u0), at + fwd * (0.05f + slide * u0) * H, 6)
                  .Turn(turn).Move(fwd * slide * H * (u1 - u0)).Env(0f, i == frames - 1 ? step * 0.8f : 0f);
            }
        }

        static float Ease(float u) { return 1f - (1f - u) * (1f - u); }

        static void Particles(ClericLightFx fx, Vector2 at, float deg)
        {
            var smoke = new HybridFxEmitter(fx, "Exhaust", WizardMeteorKnuckleArt.SmokeSheet, BattlemageHybridArt.Grid, WizardMeteorKnuckleArt.SmokeFirst(0), WizardMeteorKnuckleArt.SmokeCount,
                HybridFxEmitter.Anim.Pick, grow: true, orderOffset: -4, max: 8);
            var embers = new HybridFxEmitter(fx, "LaunchEmbers", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Ember0, BattlemageHybridArt.Embers,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Stretch, 0f, 2f, orderOffset: 4, max: 32);
            Color smokeTint = new Color(1f, 1f, 1f, 0.4f);
            fx.At(0f, f =>
            {
                smoke.Burst(4, f.Anchor, at, deg + 180f, 35f, 1.4f * H, 2.2f * H, 0.35f * H, 0.65f * H, smokeTint, 0.25f, 0.38f, 120f);
                embers.Burst(8, f.Anchor, at, deg + 180f, 30f, 3f * H, 4.5f * H, 0.05f * H, 0.12f * H, Color.white, 0.18f, 0.32f, 0f, true);
                embers.Burst(4, f.Anchor, at, deg + 90f, 30f, 2f * H, 3f * H, 0.05f * H, 0.1f * H, Color.white, 0.18f, 0.3f, 0f, true);
                embers.Burst(4, f.Anchor, at, deg - 90f, 30f, 2f * H, 3f * H, 0.05f * H, 0.1f * H, Color.white, 0.18f, 0.3f, 0f, true);
                // 10 speed lines along the punch, off the axis (thin stretched embers, alpha 0.85, 90-150 ms)
                embers.Burst(10, f.Anchor, at + BattlemageLook.Dir(deg) * 0.4f * H, deg, 6f, 7f * H, 10f * H, 0.03f * H, 0.05f * H, new Color(1f, 0.95f, 0.75f, 0.85f), 0.09f, 0.15f, 0f, true);
            });
        }
    }
}
