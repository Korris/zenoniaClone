using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM02 Astral Lance (board .../Battlemage/BM02_Astral_Lance.png): an amethyst spear flies 6 tiles straight along the aim and pierces every
    /// target, 220 %. Gameplay = SkillTable (piercing Projectile launched at BmLanceLaunchMs, BmLanceSpeed tiles/s) flown by SkillBolt.
    /// This file draws the flight as the bolt's ISkillBoltArt (SkillBolt calls: constructor at launch, Tick every frame, Hit per pierced monster,
    /// End when the 6 tiles are flown) + the cast charge. The flying picture is the shared BattlemageBoltArt (head quad turned along the flight,
    /// glow + core, LightTrail ribbon, a second gold ribbon spiralling round it) in the BM01 amethyst palette; this file adds the phases:
    ///  1 Ngưng tụ  0..320: rune ring at the feet, the staff crystal stretches into a spear (ice-shard mask growing along the aim), a gold crescent
    ///                      behind it, motes drawn in;
    ///  2 Khai hỏa  320:    muzzle flash + two rings standing across the flight line + a gold crescent, sparks thrown forward; the spear leaves
    ///                      with a long violet trail (the whole 6 tiles fly in 250 ms, so the trail reads as one beam from the staff);
    ///  3 Xuyên thấu each pierced monster: violet flash, popping gold star, lilac ring, sparkles (BM01's StarImpact);
    ///  4 Kết thúc  end:    the light line along the flown path thins out from the caster side to the tip while violet / gold stars rise from it.
    /// 23/12/2026 Hybrid VFX: default picture = painted sprites (BattlemageAstralLanceCharge / Flight / Impact, BattlemageAstralLanceArt, shader
    /// AstralLanceSprite); the picture described above is kept behind the command-line flag `--lance-old`.
    /// Timeline: 0 CastStart (condense) -> BmLanceLaunchMs CastRelease (constructor) -> EachTargetHit (Hit) -> ProjectileEnd (End).
    /// </summary>
    public sealed class BattlemageAstralLanceFx : BattlemageBoltArt
    {
        const float Hh = BattlemageLook.H;
        static ClericLightLook.Pal P { get { return BattlemageArcaneCleaveFx.Amethyst; } }
        static ClericLightLook.Pal G { get { return BattlemageArcaneCleaveFx.Gold; } }
        static Material M(string mask, ClericLightLook.Pal p, ClericLightLook.Role role) { return BattlemageArcaneCleaveFx.M(mask, p, role); }

        readonly Vector2 start;   // head point at launch (picture height), origin of the phase 4 line
        readonly BattlemageAstralLanceFlight flight; // painted picture (null with `--lance-old`)
        float nextMote;

        /// <summary>Old picture: the size as is; new picture: 0 (the base bolt art draws nothing).</summary>
        static float Old(float v) { return BattlemageAstralLanceArt.UseOld ? v : 0f; }

        public static void Cast(SkillContext ctx)
        {
            ctx.BmFx = BattlemageFxTimeline.Begin(ctx, "AstralLance", SkillTable.BmLanceLaunchMs + 600f, true);
            // SFX CastStart: AK_SFX_BM02_condense (0.7 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.LanceCondense);
            if (!WarriorLightLook.Ready) return;
            // Phase 1 "Ngưng tụ": crystal stretches into a spear at the staff tip, violet ring at the feet, gold crescent behind the tip
            HeroController hero = ctx.Body.Hero;
            float launch = SkillTable.BmLanceLaunchMs, aim = WarriorLightSkills.AngleOf(ctx.Dir), screen = BattlemageArcaneCleaveFx.ScreenDeg(aim);
            Vector2 tip = BattlemageArcaneCleaveFx.StaffTip(ctx.Dir), along = WarriorLightSkills.Dir(screen);
            if (!BattlemageAstralLanceArt.UseOld)
            {
                // Hybrid VFX 23/12/2026: painted ring / crescent / growing spear at the staff (BattlemageAstralLanceCharge); `--lance-old` = the code below
                BattlemageAstralLanceCharge.Spawn(ctx, tip, screen, launch);
                return;
            }
            ClericLightLook.Pal p = P, g = G;
            var fx = ClericLightFx.Create("BmAstralLanceCharge", ctx.Feet, hero, launch + 260f, ClericLightFx.DimFor(hero, null));
            fx.Ground(M(ClericLightLook.RuneRing, p, ClericLightLook.Role.Arc), 0f, launch + 200f, 0.9f * Hh, 1.15f * Hh, 0.85f, 0.6f, -60f, 3).Reveal(200f).Env(0f, 150f).Arc(6f, 0f, 2)
              .Ground(M(ClericLightLook.Band, p, ClericLightLook.Role.Fill), 0f, launch + 160f, 0.8f * Hh, 1.3f * Hh, 0.8f, 0.6f, 0f, 2).Env(80f, 120f).Kind(LayerKind.Glow)
              .Upright(M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Front, false, 0f, launch + 40f, 0.2f * Hh, 0.75f * Hh, 0.2f * Hh, 0.75f * Hh, 0.75f, tip, 4).Env(launch * 0.8f, 40f)
              .Upright(M(ElementLightLook.IceShard, p, ClericLightLook.Role.Glyph), ClericLightFx.Band.Front, false, 60f, launch + 20f, 0.12f * Hh, 0.32f * Hh, 0.2f * Hh, 1.1f * Hh, 0.95f,
                  tip + along * 0.3f * Hh, 6).Turn(screen - 90f).Env(120f, 20f)
              .Upright(M("archer-wind-arc", g, ClericLightLook.Role.Line), ClericLightFx.Band.Front, false, 90f, launch + 30f, 0.4f * Hh, 0.85f * Hh, 0.4f * Hh, 0.85f * Hh, 0.85f, tip - along * 0.1f * Hh, 5)
                  .Turn(screen + 180f).Env(100f, 30f);
            for (int i = 0; i < 3; i++)
            {
                Color c = i % 2 == 0 ? p.Light : g.Light;
                fx.At(i * launch / 3.2f, f => BattlemageLook.Converge(f, f.Anchor + tip, 6, 1.1f * Hh, 170f, 1.3f, 2.2f, c, true));
            }
        }

        /// <summary>The bolt launches (SkillBolt.StartArt at BmLanceLaunchMs): `pos` = spawn point, `dir` = flight direction. `parent` = the bolt's
        /// transform (unused: the shared bolt art keeps its own host, so the trail can outlive the bolt).</summary>
        public BattlemageAstralLanceFx(SkillContext ctx, SkillEffect e, Vector2 pos, Vector2 dir, Transform parent)
            // new picture: the shared head / glow / core / ribbons are sized 0 (nothing drawn), BattlemageAstralLanceFlight draws the painted spear
            : base(ctx, e, pos, dir, BattlemageArcaneCleaveFx.Amethyst, ElementLightLook.IceShard, Old(0.42f * Hh), Old(1.5f * Hh), Old(1.0f * Hh), Old(0.4f * Hh), Old(0.5f * Hh), 0.26f,
                   Old(0.1f * Hh), BattlemageLook.Star)
        {
            start = pos + new Vector2(0f, Lift);
            // SFX CastRelease: AK_SFX_BM02_launch (0.5 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.LanceLaunch);
            if (!BattlemageAstralLanceArt.UseOld)
            {
                // Hybrid VFX: painted spear + stretched tail ride the real projectile; no muzzle rings (plan: the spear is the pretty point)
                flight = BattlemageAstralLanceFlight.Spawn(Host, start, dir);
                BattlemageSkills.Punch(ctx, 0.06f, 0f);
                return;
            }
            // Phase 2 "Khai hỏa": muzzle flash, two rings standing across the flight line, a gold crescent, sparks thrown forward
            ClericLightLook.Pal p = P, g = G;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Vector2 fwd = dir.normalized;
            Material ring = M(ClericLightLook.Band, p, ClericLightLook.Role.Line);
            Host.Upright(M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Over, false, 0f, 140f, 0.4f * Hh, 1.3f * Hh, 0.4f * Hh, 1.3f * Hh, 0.9f, Vector2.zero, 8).Env(0f, 80f)
                .Upright(ring, ClericLightFx.Band.Over, false, 0f, 240f, 0.12f * Hh, 0.3f * Hh, 0.5f * Hh, 1.2f * Hh, 0.85f, fwd * 0.25f * Hh, 6).Turn(angle)
                .Upright(ring, ClericLightFx.Band.Over, false, 30f, 280f, 0.1f * Hh, 0.24f * Hh, 0.35f * Hh, 0.9f * Hh, 0.75f, fwd * 0.75f * Hh, 6).Turn(angle).Kind(LayerKind.Detail)
                .Upright(M("archer-wind-arc", g, ClericLightLook.Role.Glyph), ClericLightFx.Band.Over, false, 0f, 220f, 0.5f * Hh, 1.0f * Hh, 0.5f * Hh, 1.0f * Hh, 0.85f, -fwd * 0.1f * Hh, 7)
                    .Turn(angle + 180f).Pop(90f);
            Vector2 at = start;
            Host.At(0f, f =>
            {
                MechanicLightBursts.Sparks(f, at, 10, 170f, angle, 50f, p.Light, 0.26f, 1.6f);
                MechanicLightBursts.Sparks(f, at, 5, 120f, angle, 80f, g.Light, 0.24f, 1.4f);
            });
            BattlemageSkills.Punch(ctx, 0.06f, 0f);
        }

        /// <summary>Every frame of the flight (`at` = head at picture height): small violet / gold stars shed behind the spear.</summary>
        protected override void OnTick(Vector2 at, Vector2 dir)
        {
            if (flight != null) { flight.Tick(at, dir); return; }
            if (Host.AgeMs < nextMote) return;
            nextMote = Host.AgeMs + (Own ? 22f : 60f);
            Vector2 side = new Vector2(-dir.y, dir.x) * Random.Range(-1f, 1f);
            bool gold = Random.value < 0.35f;
            Host.Emit(true, at - dir * Random.Range(6f, 14f) + side * 3f, side * 10f + new Vector2(0f, 8f), Random.Range(1.3f, 2.3f), gold ? G.Light : P.Light, Random.Range(0.3f, 0.5f));
        }

        /// <summary>A monster pierced at `at` (head height; fires once per monster). Phase 3 "Xuyên thấu".</summary>
        protected override void OnPierce(Vector2 at)
        {
            // SFX EachTargetHit: AK_SFX_BM02_pierce v01-v03 (0.5 s)
            BattlemageSfx.Play(Ctx, BattlemageSfx.LancePierce, BattlemageSfx.HitVolume);
            if (flight != null)
            {
                // painted T05 star at the monster (hold ~160 ms, 25 ms flash, 120 ms fade) + thrown stars / shards
                BattlemageAstralLanceImpact.Spawn(Host, at, Dim);
                flight.Pierce(at);
            }
            else BattlemageArcaneCleaveFx.StarImpact(at - new Vector2(0f, 10f), new Vector2(0f, 10f), 0f, Dim, 0.9f);
            BattlemageSkills.Punch(Ctx, 0.08f, 0f); // shake only: a hit-stop per pierced monster would stutter the 250 ms flight
        }

        /// <summary>Flight over (`ground` = the bolt's ground point, `at` = head height). Phase 4 "Kết thúc".</summary>
        protected override void OnEnd(Vector2 ground, Vector2 at, bool hit, bool blast)
        {
            // SFX ProjectileEnd: AK_SFX_BM02_trail (0.65 s)
            BattlemageSfx.Play(Ctx, BattlemageSfx.LanceTrail);
            if (flight != null) { flight.End(at); return; } // spear holds then dissolves, tail stretches along the path and dissolves from its far end
            // the light line along the flown path thins out from the caster side toward the tip (head already there: t0 one sweep in the past)
            Vector2 a = start - Host.Anchor, b = at - Host.Anchor;
            float t0 = Host.AgeMs - 280f;
            ArcRibbonFx.Add(Host, ArcRibbonFx.Line(a, b), t0, 280f, 280f, 0.22f * Hh, P, 0.7f, RibbonSort.Over, 2, null, 6f, WarriorLightLook.TrailBright(P))?.Linear();
            ArcRibbonFx.Add(Host, ArcRibbonFx.Line(a, b), t0, 280f, 240f, 0.07f * Hh, G, 0.85f, RibbonSort.Over, 3, null, 6f,
                WarriorLightLook.TrailLayer(G.Name + "|lance-edge", ClericLightLook.A(G.Light, 0.75f), G.Glow * 1.1f, 0.8f))?.Linear();
            Host.Upright(M(ClericLightLook.Star, G, ClericLightLook.Role.Glyph), ClericLightFx.Band.Over, false, Host.AgeMs, Host.AgeMs + 260f, 0.5f * Hh, 0.15f * Hh, 0.5f * Hh, 0.15f * Hh, 0.8f, b, 7);
            // violet / gold stars rising off the line and fading
            int n = Host.Count(16);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = Vector2.Lerp(start, at, (i + Random.value) / n);
                Host.Emit(i % 2 == 0, p, new Vector2(Random.Range(-5f, 5f), Random.Range(8f, 22f)), Random.Range(1.3f, 2.4f), i % 3 == 0 ? G.Light : P.Light, Random.Range(0.45f, 0.8f));
            }
        }
    }
}
