using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM01 Arcane Cleave (board docs/reference/art-direction/Astral_Kin_All_Skills/Battlemage/BM01_Arcane_Cleave.png): 120 deg crescent sweep
    /// in front, 2.8 tiles, 180 %. Gameplay = SkillTable (Cone strike at BmCleaveHitMs). This file = picture + sound only.
    /// The cat's own BM01 pose set (AstralKinSkillPoses) plays with it.
    /// Timeline (ms from cast): 0 CastStart -> BmCleaveSwingMs CastRelease -> BmCleaveHitMs Hit (OnStrike) -> RecoverMs Recover.
    /// 22/12/2026 user: "cách cũ bỏ hết đi chỉ giữ cách mới này thôi": the blade is ONLY the hand-painted crescent (vfx-crescent-blade.png) on a
    /// SpriteRenderer animated by Shaders/ArcaneCleaveSpriteSwipe (BattlemageArcaneCleaveSpriteSwipe: radial swipe, hit glow, noise dissolve).
    /// The V1 painted arcs / after-image / arc stars, the V2.0 mesh ribbon and the procedural slash were deleted.
    ///  1 Tụ lực   0..170: [sprite] amethyst rune circle pops open flat under the feet, [sprite] crystal flower bursts at the staff tip with a
    ///                     [sprite] gold 4-point star; [light] violet pool under the circle, core glow at the tip, motes drawn in;
    ///  2 Vung trượng 170: the painted crescent swipes round its arc onto the aim (110 ms); [light] release flash at the staff, sparks;
    ///  3 Càn quét 300:   glow flash on the crescent, [sprite] impact burst + gold star on every monster struck; [light] faint ground fan, sparks;
    ///  4 Dư ảnh 360-660: the crescent dissolves into energy strands (tail first), violet / gold star dust drifts up.
    /// Available here: ctx.Body.Hero (caster), ctx.Feet / ctx.CastFrom, ctx.Dir (aim, unit), ctx.Units (world units per tile),
    /// ctx.BmFx (host: parent visuals to its transform, AgeMs = ms since cast, At(ms, action)), e.Radius / e.AngleDeg (tiles / deg).
    /// </summary>
    public static class BattlemageArcaneCleaveFx
    {
        /// <summary>Phase 4 "Dư ảnh": fading stars and slash after-image.</summary>
        public const float RecoverMs = 650f;

        /// <summary>Amethyst arcane energy of the Astral Kin Battlemage (boards BM01 / BM02): violet body, lilac highlight, near-white core,
        /// deep purple rim so it still reads on snow and sand. Shared by BattlemageAstralLanceFx.</summary>
        public static readonly ClericLightLook.Pal Amethyst = new ClericLightLook.Pal("BmAmethyst", 0xA45CF2, 0xE6CCFF, 0xFFF7FF, 0x5A2BA0, new Color(0.17f, 0.07f, 0.27f));
        /// <summary>Gold star accents (sparkles, blade edge, impact stars).</summary>
        public static ClericLightLook.Pal Gold { get { return BattlemageLook.Star; } }

        const float H = BattlemageLook.H, Sq = ClericLightFx.Squash;
        const float Lift = 9f; // chest height (units) of the blade plane
        static readonly Vector2 Chest = new Vector2(0f, Lift);

        // Painted sprites of the charge / impact (sheet v1, Tools/cut-battlemage-arcane-cleave-sprites.py); the blade is BattlemageArcaneCleaveSpriteSwipe
        const string Art = "Sprites/classes/wizard/skills/astral-kin/arcane-cleave/vfx-";
        const string RuneArt = "rune-circle", CrystalArt = "crystal-burst", ImpactArt = "impact-burst", StarWideArt = "star-wide", StarLongArt = "star-long";

        static int hybridMode = -1;
        /// <summary>Plan C2 hybrid only with `--cleave-c`. ChatGPT pham tan first approved it (9.1), then after the user played A and C2 side by
        /// side ("chả khác gì nhau") withdrew it: A 9.0 vs C2 8.9, A stays production (bm01-a-vs-c2-pham-tan.txt, 22/12/2026).</summary>
        static bool UseHybrid
        {
            get
            {
                if (hybridMode < 0)
                {
                    string[] a = Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs();
                    hybridMode = System.Array.IndexOf(a, "--cleave-c") >= 0 && BattlemageArcaneCleaveMeshFx.Ready ? 1 : 0;
                }
                return hybridMode == 1;
            }
        }

        static int meshSlash = -1;
        /// <summary>A (sprite swipe) is production; B ("cách 3" mesh, R3 8.2 vs A 8.5 in ChatGPT pham tan's review bm01-ab-score-r3-pham-tan.txt,
        /// not approved) only with `--cleave-b`. Its mesh / wisp / particle layers are meant to be reused by the hybrid plan C.</summary>
        static bool UseMeshSlash
        {
            get
            {
                if (meshSlash < 0)
                {
                    string[] a = Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs();
                    meshSlash = System.Array.IndexOf(a, "--cleave-b") >= 0 && BattlemageArcaneCleaveMeshFx.Ready ? 1 : 0;
                }
                return meshSlash == 1;
            }
        }

        /// <summary>Any light-skill mask in palette `p` as `role` (masks outside the Cleric list are loaded on demand).</summary>
        public static Material M(string mask, ClericLightLook.Pal p, ClericLightLook.Role role) { return SkillLightMaterials.M(mask, p, role); }

        /// <summary>Painted sprite `name` of this skill (null when missing: that piece is skipped, the light layers still draw).</summary>
        static Material Paint(string name, float glow) { return HybridFxAssets.Ready ? HybridFxAssets.Sheet(Art + name, glow) : null; }

        static float Aspect(Material m) { return (float)m.mainTexture.width / Mathf.Max(1, m.mainTexture.height); }

        /// <summary>Picture offset (from the feet) of the staff crystal for aim `dir`.</summary>
        public static Vector2 StaffTip(Vector2 dir) { return new Vector2(dir.x * 9f, 13f + dir.y * 4f); }

        public static void Cast(SkillContext ctx)
        {
            BattlemageFxTimeline t = ctx.BmFx = BattlemageFxTimeline.Begin(ctx, "ArcaneCleave", RecoverMs + 800f, true);
            // the cat's own BM01 pose set (AstralKinSkillPoses, anime redraw 22/12/2026). The V1 restore had dropped this call, so the
            // pose never played (the cat stood in idle while the crescent swung).
            AstralKinSkillPoses.Play(ctx.Body.Hero, BattlemageSkills.ArcaneCleaveId);
            // SFX CastStart: AK_SFX_BM01_cast (0.6 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.CleaveCast);
            if (WarriorLightLook.Ready) Build(ctx); // the picture runs on its own ClericLightFx host (same game clock, started now)
            t.At(SkillTable.BmCleaveSwingMs, () =>
            {
                // SFX CastRelease: AK_SFX_BM01_swing (0.5 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.CleaveSwing);
            });
            t.At(RecoverMs, () =>
            {
                // SFX Recover: AK_SFX_BM01_fade (0.8 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.CleaveFade);
            });
        }

        /// <summary>Phases 1, 2 and the blade's fade on one host following the caster (its clock starts with the cast, like ctx.BmFx).</summary>
        static void Build(SkillContext ctx)
        {
            HeroController hero = ctx.Body.Hero;
            SkillEffect e = WizardLightSkills.Effect(ctx.Def, EffectKind.Strike);
            float r = (e != null ? e.Radius : 2.8f) * ctx.Units, half = (e != null ? e.AngleDeg : 120f) * 0.5f;
            float swing = SkillTable.BmCleaveSwingMs, hitMs = SkillTable.BmCleaveHitMs, aim = WarriorLightSkills.AngleOf(ctx.Dir);
            ClericLightLook.Pal p = Amethyst, g = Gold;
            var fx = ClericLightFx.Create("BmArcaneCleave", ctx.Feet, hero, RecoverMs + 450f, ClericLightFx.DimFor(hero, null));
            Vector2 tip = StaffTip(ctx.Dir);

            // Phase 1 "Tụ lực": painted rune circle flat under the feet (pops open, turns slowly on the 2.5D maps where it stays round),
            // painted crystal flower + gold star at the staff tip; light = violet pool, core glow, motes drawn in
            Material rune = Paint(RuneArt, 0.35f), crystal = Paint(CrystalArt, 0.6f), starL = Paint(StarLongArt, 0.7f);
            if (rune != null)
                fx.Ground(rune, 0f, hitMs + 140f, 0.95f * H, 1.3f * H, 0.92f, Sq, ClericLightFx.Deep ? 24f : 0f, 3).Pop(150f).Env(0f, 170f);
            fx.Ground(M(ClericLightLook.Band, p, ClericLightLook.Role.Fill), 0f, hitMs + 120f, 0.9f * H, 1.4f * H, 0.6f, Sq, 0f, 2).Env(60f, 140f).Kind(LayerKind.Glow)
              .Upright(M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Front, false, 0f, swing + 70f, 0.25f * H, 0.75f * H, 0.25f * H, 0.75f * H, 0.6f, tip, 4).Env(swing * 0.8f, 60f).Kind(LayerKind.Glow);
            if (crystal != null)
            {
                float k = Aspect(crystal);
                fx.Upright(crystal, ClericLightFx.Band.Front, false, 30f, swing + 80f, 0.22f * H * k, 0.62f * H * k, 0.22f * H, 0.62f * H, 0.95f, tip, 5).Pop(swing * 0.75f).Env(50f, 80f);
            }
            if (starL != null)
            {
                float k = Aspect(starL);
                fx.Upright(starL, ClericLightFx.Band.Front, false, swing * 0.45f, swing + 90f, 0.15f * H * k, 0.5f * H * k, 0.15f * H, 0.5f * H, 1f, tip, 6).Pop(90f).Env(0f, 60f);
            }
            for (int i = 0; i < 3; i++)
                fx.At(i * swing / 3f, f =>
                {
                    BattlemageLook.Converge(f, f.Anchor + tip, 6, 1.1f * H, 160f, 1.3f, 2.2f, p.Light, true);
                    f.Puff(true, f.Anchor, 3, 0.9f * H, 26f, 1.2f, 2f, g.Light, 0.45f);
                });

            // Phase 2 "Vung trượng": the hand-painted crescent swipes round its arc onto the aim (shader swipe, glow at the hit, dissolve after)
            float mid = WarriorLightLook.ParamDeg(aim, Sq), a0 = mid + half, a1 = mid - half;
            float radius = r * 0.9f / WarriorLightSkills.Norm(mid, Sq);
            // A/B (ChatGPT plan step 8): A = sprite swipe (production), B = "cách 3" procedural mesh + shader + particles (`--cleave-b`)
            // C2 hybrid (`--cleave-c`): painted body (BodyClean + flow overlay) + B's wisps / stars / dust on the same arc
            if (UseMeshSlash) BattlemageArcaneCleaveMeshFx.Spawn(fx, swing, hitMs, aim, half, r, Lift, tip, 6);
            else if (UseHybrid)
            {
                var body = BattlemageArcaneCleaveSpriteSwipe.Spawn(fx, swing - 10f, hitMs, aim, 0.98f * r, Lift, 6, true);
                BattlemageArcaneCleaveMeshFx.SpawnHybridExtras(fx, swing, hitMs, aim, 0.98f * r, Lift, tip, 6, body != null ? body.Blade : null);
            }
            else BattlemageArcaneCleaveSpriteSwipe.Spawn(fx, swing - 10f, hitMs, aim, 0.98f * r, Lift, 6);
            // light: release flash at the staff, sparks thrown along the sweep
            fx.Upright(M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Over, false, swing, swing + 110f, 0.3f * H, 1.0f * H, 0.3f * H, 1.0f * H, 0.75f, tip, 7).Env(0f, 60f).Kind(LayerKind.Glow);
            fx.At(swing, f => MechanicLightBursts.Sparks(f, f.Anchor + tip, 8, 120f, aim, half * 1.6f, p.Light, 0.28f, 1.6f));
            fx.At(RecoverMs, f => ArcDust(f, a0, a1, radius, 10, g.Light, p.Light));
        }

        /// <summary>The sweep lands (SkillEffects.Strike at BmCleaveHitMs). `hit` = monsters inside the 120 deg cone (empty on a miss).</summary>
        public static void OnStrike(SkillContext ctx, SkillEffect e, Vector2 center, List<Monster> hit)
        {
            bool art = WarriorLightLook.Ready;
            HeroController hero = ctx.Body.Hero;
            float dim = ClericLightFx.DimFor(hero, null), r = e.Radius * ctx.Units, aim = WarriorLightSkills.AngleOf(ctx.Dir);
            ClericLightLook.Pal p = Amethyst, g = Gold;
            if (art)
            {
                // Phase 3 "Càn quét": light = a faint ground fan on the cone, sparks flung out; phase 4 star dust drifting up along the arc
                var fx = ClericLightFx.Create("BmArcaneCleaveSweep", center, null, 900f, dim);
                // C3 (bm01-c3-offset-pham-tan.txt): no ground fan: on the ground at the feet it read as a second, lower slash under the blade
                if (!UseHybrid) WarriorGrandFx.Sector(fx, 0f, 80f, 300f, 200f, Vector2.zero, aim, e.AngleDeg, r, p, 0.16f, 0.6f, false, 0.12f);
                float half = e.AngleDeg * 0.5f;
                fx.At(0f, f =>
                {
                    MechanicLightBursts.Sparks(f, f.Anchor + Chest, 12, 160f, aim, e.AngleDeg, p.Light, 0.32f, 1.7f);
                    MechanicLightBursts.Sparks(f, f.Anchor + Chest, 6, 130f, aim, e.AngleDeg * 0.8f, g.Light, 0.3f, 1.5f);
                });
                float mid = WarriorLightLook.ParamDeg(aim, Sq);
                fx.At(140f, f => ArcDust(f, mid + half, mid - half, r * 0.9f / WarriorLightSkills.Norm(mid, Sq), 8, p.Light, g.Light));
            }
            if (hit.Count == 0) return;
            // SFX Hit: AK_SFX_BM01_impact (0.6 s), only when something was struck
            BattlemageSfx.Play(ctx, BattlemageSfx.CleaveImpact, BattlemageSfx.HitVolume);
            BattlemageSkills.Punch(ctx, 0.14f, 30f);
            if (!art) return;
            int n = Mathf.Min(hit.Count, ClericLightFx.TierOf(dim) == FxTier.Far ? 3 : 10);
            for (int i = 0; i < n; i++) if (hit[i] != null) StarImpact(hit[i].Feet, hit[i].Center - hit[i].Feet, i * 18f, dim, 1f);
        }

        /// <summary>Star impact on a monster (shared with BM02): [sprite] violet-white impact burst + popping gold 4-point star, [light] violet
        /// flash, lilac sparkles. `feet` = ground point, `up` = picture offset of the body centre, `delay` ms, `scale` x H.</summary>
        public static void StarImpact(Vector2 feet, Vector2 up, float delay, float dim, float scale)
        {
            ClericLightLook.Pal p = Amethyst, g = Gold;
            float s = scale * H;
            var fx = ClericLightFx.Create("BmStarImpact", feet, null, delay + 380f, dim);
            fx.Upright(M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Over, false, delay, delay + 150f, 0.3f * s, 1.0f * s, 0.3f * s, 1.0f * s, 0.7f, up, 5).Env(0f, 90f).Kind(LayerKind.Glow);
            Material burst = Paint(ImpactArt, 0.7f), star = Paint(StarWideArt, 0.7f);
            if (burst != null)
            {
                float k = Aspect(burst);
                fx.Upright(burst, ClericLightFx.Band.Over, false, delay, delay + 280f, 0.45f * s * k, 1.15f * s * k, 0.45f * s, 1.15f * s, 1f, up, 6).Pop(100f).Env(0f, 150f)
                  .Turn(Random.Range(-25f, 25f));
            }
            if (star != null)
            {
                float k = Aspect(star);
                fx.Upright(star, ClericLightFx.Band.Over, false, delay + 30f, delay + 340f, 0.2f * s * k, 0.6f * s * k, 0.2f * s, 0.6f * s, 1f, up + new Vector2(0f, 0.1f * s), 7).Pop(110f).Env(0f, 140f)
                  .Turn(Random.Range(-12f, 12f));
            }
            fx.At(delay, f =>
            {
                f.Ring(true, f.Anchor + up, 6, 1.6f * s, 1.4f, 2.4f, g.Light, 0.3f);
                MechanicLightBursts.Sparks(f, f.Anchor + up, 5, 90f, 90f, 360f, p.Light, 0.24f, 1.4f);
            });
        }

        /// <summary>`n` sparkles scattered along the blade arc (a0 -> a1 at `radius` round the chest), drifting up and fading.</summary>
        static void ArcDust(ClericLightFx f, float a0, float a1, float radius, int n, Color c0, Color c1)
        {
            n = f.Count(n);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(a0, a1, Random.value) * Mathf.Deg2Rad;
                Vector2 at = f.Anchor + Chest + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * Sq) * radius * Random.Range(0.75f, 1.1f);
                f.Emit(i % 2 == 0, at, new Vector2(Random.Range(-6f, 6f), Random.Range(10f, 24f)), Random.Range(1.3f, 2.4f), i % 3 == 0 ? c1 : c0, Random.Range(0.45f, 0.8f));
            }
        }

        /// <summary>On-screen angle of ground direction `deg` (the flat view squashes y by ClericLightFx.Squash).</summary>
        public static float ScreenDeg(float deg)
        {
            if (ClericLightFx.Deep) return deg;
            float a = deg * Mathf.Deg2Rad;
            return Mathf.Atan2(Mathf.Sin(a) * ClericLightFx.Squash, Mathf.Cos(a)) * Mathf.Rad2Deg;
        }
    }
}
