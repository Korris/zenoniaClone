using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM05 Phase Step (board .../Battlemage/BM05_Phase_Step.png): instant blink 4 tiles along the aim (stopped by walls), no damage, 300 ms
    /// invulnerable (SkillEffects.Motion). Gameplay = SkillTable (Blink Motion at BmPhaseBlinkMs).
    /// Timeline: 0 CastStart (two portals open) -> VanishLeadMs before the blink BlinkOut -> BmPhaseBlinkMs BlinkIn (OnBlink) -> RecoverMs Recover.
    /// Available: ctx.Body.Hero, ctx.CastFrom (start), ctx.Dir, ctx.Units, ctx.BmFx (host: stays at the START point, does not follow).
    /// The destination is only known at OnBlink (walls clamp it); Cast previews it as ctx.CastFrom + ctx.Dir * 4 * ctx.Units and the real
    /// arrival portal takes over at the blink (same spot unless a wall clamped the jump).
    /// Picture (code-driven light quads + particles, ClericLightFx toolkit; amethyst body, gold stars):
    ///  1 Mở cổng: two astral sigil portals (holy-sigil-star) draw themselves in at the start and the previewed landing spot, gold arc ring,
    ///    opening ripple, motes rising, a short light column over the landing portal.
    ///  2 Biến mất: implosion (motes pulled into the chest), violet flash + gold 4-point star, the body breaks into star motes, a faint light
    ///    after-image column stays at the start portal.
    ///  3 Tái xuất: sparkle arc from the start to the landing spot, light pillar behind the cat, flash, gold shock ring + star burst at the feet.
    ///  4 Hồi tư thế: both portal sigils spin fast and shrink shut, last twinkles; the after-image dissolves.
    /// </summary>
    public static class BattlemagePhaseStepFx
    {
        public const float VanishLeadMs = 90f, RecoverMs = 600f;
        const float BlinkTiles = 4f, CloseMs = 480f, PortalEndMs = RecoverMs + CloseMs;

        /// <summary>Astral Kin amethyst arcane energy (boards BM05 / BM06): violet body, lilac highlight, near-white core, deep violet rim.</summary>
        internal static readonly ClericLightLook.Pal Amethyst = new ClericLightLook.Pal("BmAmethyst", 0xA66BFF, 0xE2CCFF, 0xFFF6FF, 0x55299C, new Color(0.13f, 0.05f, 0.24f));

        static float H { get { return BattlemageLook.H; } }
        static ClericLightLook.Pal Gold { get { return BattlemageLook.Star; } }

        /// <summary>Hybrid picture (painted pieces + PhaseStepSprite shader, BattlemagePhaseStepHybridFx) is the default; `--phase-old` (or missing
        /// assets) keeps the code-drawn light picture below. The hybrid starts at the real teleport (OnBlink), so Cast draws nothing then.</summary>
        static bool Hybrid { get { return !BattlemagePhaseStepHybridArt.UseOld && BattlemagePhaseStepHybridArt.Ready; } }

        public static void Cast(SkillContext ctx)
        {
            BattlemageFxTimeline t = ctx.BmFx = BattlemageFxTimeline.Begin(ctx, "PhaseStep", RecoverMs + 700f, false);
            // SFX CastStart: AK_SFX_BM05_open (0.55 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.PhaseOpen);
            // hybrid: snapshot of the caster's drawn sprites, refreshed every frame until the blink (the violet afterimage copies it)
            bool hybrid = Hybrid;
            if (hybrid) t.gameObject.AddComponent<BattlemagePhaseStepGhostRecorder>().Init(ctx.Body.Hero);
            ClericLightFx fx = null;
            if (!hybrid && SkillLightMaterials.Ready)
            {
                // VFX phase 1 "Mở cổng": two star portals at ctx.CastFrom and the previewed landing spot.
                HeroController h = ctx.Body.Hero;
                Vector2 from = ctx.CastFrom, preview = ctx.Dir * BlinkTiles * ctx.Units;
                fx = ClericLightFx.Create("BmPhaseStepFrom", from, null, PortalEndMs, ClericLightFx.DimFor(h, h)).OverAt(GameConfig.OrderBase(from.y) + 9);
                Portal(fx, Vector2.zero, 0f, PortalEndMs, RecoverMs, false, 140f);
                // the landing portal preview: hands over to the real one at the blink (OnBlink); fades by itself when the blink is refused
                Portal(fx, preview, 0f, SkillTable.BmPhaseBlinkMs + 70f, -1f, false, 70f);
                fx.Upright(ClericLightLook.Column(Amethyst), ClericLightFx.Band.Over, true, 40f, SkillTable.BmPhaseBlinkMs + 70f, 0.5f * H, 0.65f * H, 0.5f * H, 1.5f * H, 0.55f, preview).Floor().Env(90f, 60f);
            }
            t.At(SkillTable.BmPhaseBlinkMs - VanishLeadMs, () =>
            {
                // SFX BlinkOut: AK_SFX_BM05_vanish (0.5 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.PhaseVanish);
                // VFX phase 2 "Biến mất": the body dissolves into star motes (after-image column at the start portal).
                if (fx != null) Vanish(fx, fx.AgeMs);
            });
            t.At(RecoverMs, () =>
            {
                // SFX Recover: AK_SFX_BM05_fade (0.6 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.PhaseFade);
                // VFX phase 4 "Hồi tư thế": both portal sigils close (Portal closing layers, scheduled at the cast) and the after-image fades.
            });
        }

        /// <summary>The caster just blinked from `from` to `dest` (SkillEffects.Motion at BmPhaseBlinkMs; not called when the blink was refused).</summary>
        public static void OnBlink(SkillContext ctx, Vector2 from, Vector2 dest)
        {
            // SFX BlinkIn: AK_SFX_BM05_reappear (0.55 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.PhaseReappear);
            if (Hybrid)
            {
                // hybrid picture at the real teleport moment T (portals, afterimage of the real sprites, ribbon, pillar, spiral, stars / shards)
                var rec = ctx.BmFx != null ? ctx.BmFx.GetComponent<BattlemagePhaseStepGhostRecorder>() : null;
                if (rec != null) rec.Stop();
                BattlemagePhaseStepHybridFx.Spawn(ctx.Body.Hero, from, dest, rec != null ? rec.Parts : null);
                return;
            }
            // VFX phase 3 "Tái xuất": star arc from `from` to `dest`, light pillar + reappear burst at `dest`.
            if (!SkillLightMaterials.Ready) return;
            HeroController h = ctx.Body.Hero;
            float dim = ClericLightFx.DimFor(h, h), closeAt = RecoverMs - SkillTable.BmPhaseBlinkMs; // this FX's clock starts at the blink
            var arrive = ClericLightFx.Create("BmPhaseStepTo", dest, null, closeAt + CloseMs, dim).OverAt(GameConfig.OrderBase(dest.y) + 9);
            Portal(arrive, Vector2.zero, 0f, closeAt + CloseMs, closeAt, true, 140f);
            arrive.Ground(BattlemageLook.Ring(Gold), 0f, 380f, 0.4f * H, 2.3f * H, 0.85f, ClericLightFx.Squash, 0f, 7)
                  .Ground(BattlemageLook.Ring(Amethyst), 0f, 300f, 0.3f * H, 1.6f * H, 0.7f, ClericLightFx.Squash, 0f, 6);
            StarArc(arrive, from, dest);
            Vector2 chest = dest + new Vector2(0f, 0.5f * H);
            Color lilac = Amethyst.Light, gold = Gold.Light;
            arrive.At(0f, f =>
            {
                BattlemageLook.Converge(f, chest, 12, 0.95f * H, 140f, 1.2f, 2.2f, lilac, true);   // the body gathers back ("Hợp thể")
                f.Ring(true, dest + new Vector2(0f, 0.08f * H), 10, 1.9f * H, 1.6f, 2.6f, gold, 0.42f);
                f.Puff(false, dest, 10, 0.5f * H, 1.4f * H, 1.2f, 2.2f, lilac, 0.7f);
            });
            arrive.At(160f, f => f.Puff(true, chest, 5, 0.45f * H, 0.9f * H, 1.4f, 2.2f, gold, 0.5f));

            // pillar + flash sort with the cat (Behind / Front bands follow her for the short burst)
            var rise = ClericLightFx.Create("BmPhaseStepRise", dest, h, 520f, dim);
            rise.Upright(ClericLightLook.Column(Amethyst), ClericLightFx.Band.Behind, true, 0f, 480f, 1.0f * H, 0.7f * H, 2.3f * H, 2.7f * H, 0.8f, Vector2.zero, -2).Env(30f, 260f)
                .Upright(ClericLightLook.Column(Gold), ClericLightFx.Band.Behind, true, 0f, 360f, 0.35f * H, 0.2f * H, 2.0f * H, 2.4f * H, 0.45f, Vector2.zero, -1).Env(20f, 200f)
                .Upright(BattlemageLook.Flash(Amethyst), ClericLightFx.Band.Behind, false, 0f, 220f, 0.4f * H, 1.6f * H, 0.4f * H, 1.6f * H, 0.75f, new Vector2(0f, 0.5f * H), 0)
                .Upright(BattlemageLook.Glyph(ClericLightLook.Star, Gold), ClericLightFx.Band.Front, false, 0f, 340f, 0.2f * H, 0.75f * H, 0.2f * H, 0.75f * H, 0.95f, new Vector2(0f, 0.06f * H), 3).Pop(110f);
        }

        /// <summary>One astral portal on the ground at `off` from the FX anchor, `t0`..`t1` ms. `closeAt` >= 0: from then on the sigil spins fast and
        /// shrinks shut (phase 4) while the open layers fade over `fadeMs`. `open` = already full size (the arrival portal taking over from the preview).</summary>
        static void Portal(ClericLightFx f, Vector2 off, float t0, float t1, float closeAt, bool open, float fadeMs)
        {
            float d = 1.2f * H, openEnd = closeAt >= 0f ? closeAt + 90f : t1, start = open ? d : 0.3f * d;
            f.Ground(BattlemageLook.Fill(Amethyst), t0, openEnd, open ? 1.4f * H : 0.5f * H, 1.5f * H, 0.9f, ClericLightFx.Squash, 0f, 3, off).Env(open ? 0f : 90f, fadeMs).Kind(LayerKind.Glow)
             .Ground(BattlemageLook.M(ClericLightLook.SigilStar, Amethyst, ClericLightLook.Role.Line), t0, openEnd, start, d, 0.95f, ClericLightFx.Squash, 38f, 5, off).Env(open ? 0f : 40f, fadeMs);
            if (!open) f.Reveal(170f);
            f.Ground(BattlemageLook.M(ClericLightLook.RuneRing, Gold, ClericLightLook.Role.Line), t0, openEnd, open ? 1.12f * d : 0.35f * d, 1.12f * d, 0.6f, ClericLightFx.Squash, -24f, 4, off).Env(open ? 0f : 60f, fadeMs);
            if (!open) f.Ground(BattlemageLook.Ring(Gold), t0, t0 + 320f, 0.5f * H, 1.8f * H, 0.55f, ClericLightFx.Squash, 0f, 6, off);
            Vector2 at = f.Anchor + off;
            Color lilac = Amethyst.Light, gold = Gold.Light;
            f.At(t0 + 60f, x => x.Puff(false, at, 6, 0.42f * d, 1.2f * H, 1.1f, 2f, lilac, 0.75f));
            f.At(t0 + 200f, x => x.Puff(true, at, 3, 0.4f * d, 0.8f * H, 1.3f, 2f, gold, 0.5f));
            if (closeAt < 0f) return;
            // phase 4: the runes wind up and close
            f.Ground(BattlemageLook.M(ClericLightLook.SigilStar, Amethyst, ClericLightLook.Role.Line), closeAt, t1, d, 0.08f * d, 0.95f, ClericLightFx.Squash, 260f, 6, off).Env(0f, 160f)
             .Ground(BattlemageLook.Flash(Amethyst), t1 - 140f, t1 + 40f, 0.5f * H, 0.15f * H, 0.6f, ClericLightFx.Squash, 0f, 7, off);
            f.At(t1 - 120f, x => x.Puff(true, at, 4, 0.2f * d, 1.0f * H, 1.3f, 2.1f, gold, 0.45f));
        }

        /// <summary>Phase 2 at `t` (the start FX's clock): implosion, flash and gold star at the chest, the body breaks into star motes, after-image.</summary>
        static void Vanish(ClericLightFx f, float t)
        {
            Vector2 feet = f.Anchor, chest = new Vector2(0f, 0.5f * H);
            f.Upright(BattlemageLook.Flash(Amethyst), ClericLightFx.Band.Over, false, t, t + 190f, 0.35f * H, 1.15f * H, 0.35f * H, 1.15f * H, 0.7f, chest, 2)
             .Upright(BattlemageLook.Glyph(ClericLightLook.Star, Gold), ClericLightFx.Band.Over, false, t + 40f, t + 300f, 0.2f * H, 0.7f * H, 0.2f * H, 0.7f * H, 0.9f, chest, 3).Pop(90f)
             // the "ghost" after-image: a soft standing light the size of the cat, drifting up and burning away (phase 4)
             .Upright(ClericLightLook.Column(Amethyst), ClericLightFx.Band.Over, true, t + 60f, RecoverMs + 320f, 0.75f * H, 0.55f * H, 1.1f * H, 1.3f * H, 0.42f, Vector2.zero, -1).Env(70f, 300f).Dissolve();
            Color lilac = Amethyst.Light, gold = Gold.Light;
            BattlemageLook.Converge(f, feet + chest, 10, 0.8f * H, 110f, 1.2f, 2f, lilac, false);
            f.At(t + 80f, x => BodyMotes(x, feet, 22, lilac, gold));
            f.At(t + 140f, x => BodyMotes(x, feet, 10, lilac, gold));
        }

        /// <summary>`n` motes / sparkles over the body's height drifting up and out (the cat dissolving into stars).</summary>
        static void BodyMotes(ClericLightFx f, Vector2 feet, int n, Color lilac, Color gold)
        {
            n = f.Count(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = feet + new Vector2(Random.Range(-0.3f, 0.3f) * H, Random.Range(0.05f, 1.0f) * H);
                Vector2 v = new Vector2(Random.Range(-0.35f, 0.35f) * H, Random.Range(0.6f, 1.6f) * H);
                bool star = i % 3 == 0;
                f.Emit(star, p, v, Random.Range(1.2f, star ? 2.6f : 2f), star ? gold : lilac, Random.Range(0.45f, 0.8f));
            }
        }

        /// <summary>Phase 3: sparkles laid along a curved arc from the start to the landing spot within ~130 ms (chest height, bulging up).</summary>
        static void StarArc(ClericLightFx f, Vector2 from, Vector2 dest)
        {
            Vector2 a = from + new Vector2(0f, 0.5f * H), b = dest + new Vector2(0f, 0.5f * H);
            Vector2 mid = (a + b) * 0.5f + new Vector2(0f, 0.6f * H + 0.12f * Vector2.Distance(from, dest));
            Color lilac = Amethyst.Light, gold = Gold.Light;
            const int Steps = 16;
            for (int i = 0; i <= Steps; i++)
            {
                float u = i / (float)Steps;
                Vector2 p = (1f - u) * (1f - u) * a + 2f * (1f - u) * u * mid + u * u * b;
                f.At(u * 130f, x =>
                {
                    x.Emit(true, p, new Vector2(0f, 0.15f * H), Random.Range(1.6f, 2.5f), gold, Random.Range(0.3f, 0.45f));
                    x.Emit(false, p + Random.insideUnitCircle * 0.06f * H, Random.insideUnitCircle * 0.2f * H, Random.Range(1.4f, 2.3f), lilac, Random.Range(0.35f, 0.55f));
                });
            }
        }
    }
}
