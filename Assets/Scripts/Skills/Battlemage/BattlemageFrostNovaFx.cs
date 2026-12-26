using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM03 Frost Nova (board .../Battlemage/BM03_Frost_Nova.png): a frost ring bursts round the caster, radius 2.8 tiles, 150 %, freezes 1.5 s
    /// (bosses: slowed instead, StatusRules.ForBoss). Gameplay = SkillTable (Circle strike at BmNovaHitMs, Freeze BmNovaFreezeMs).
    /// Timeline: 0 CastStart (charge) -> BmNovaHitMs Hit (OnStrike: nova + EachTargetFrozen) -> + BmNovaFreezeMs FreezeEnd (thaw).
    /// Picture (light FX toolkit: ClericLightFx shader quads + particles, no sprite frames; amethyst arcane + icy cyan-white frost + gold stars):
    ///  1 "Tụ hàn khí" 0 .. hit: frost swirls coil round the staff tip, snow motes drawn in, violet snowflake sigil opening under the feet;
    ///  2 "Khai trận" ~150 ms .. hit: an ice rune ring spreads out from the feet, a violet arcane ring with it;
    ///  3 "Đóng băng" hit: white-cyan flash, shockwave + violet wave stopping on the real radius, a ring of ice spikes erupts on the rim
    ///    (gold crescents left / right, gold stars front / back), every frozen monster gets an ice crystal shell (BattlemageFrostNovaIceShellFx);
    ///  4 "Tan băng" hit .. hit + freeze: a swirling frost mist ring lingers and fades as the shells shatter into glittering chips.
    /// </summary>
    public static class BattlemageFrostNovaFx
    {
        const int MaxFreezeCues = 4;      // frozen-target cues per cast (a big pack would turn into noise)
        const float FreezeCueGapMs = 45f;
        const int Spikes = 14;            // ice spike clusters standing on the rim

        /// <summary>Icy cyan-white frost (teal rim: a pure blue rim turns violet over sand) and the Battlemage amethyst arcane.</summary>
        internal static readonly ClericLightLook.Pal Ice = new ClericLightLook.Pal("BmNovaIce", 0xA8EEFF, 0xE8FBFF, 0xFFFFFF, 0x3A86B8, new Color(0.04f, 0.12f, 0.2f));
        internal static readonly ClericLightLook.Pal Arcane = new ClericLightLook.Pal("BmNovaArcane", 0xB79AFF, 0xE6DBFF, 0xFFFFFF, 0x5B3FB2, new Color(0.1f, 0.06f, 0.2f));

        static int ownLook = -1;
        /// <summary>23/12/2026 user: "skill Frost Nova có thể đổi bằng cái skill nổ băng ra cũ" -> "đổi hiệu ứng, còn icon vẫn vậy": the picture is
        /// the old Ice Fist set's Absolute Frost 3D eruption (WizardAbsoluteFrost3DFx, peaking on Frost Nova's single hit at BmNovaHitMs);
        /// Frost Nova's gameplay, icon and sounds stay. `--nova-own` brings back the BM03 picture below (kept).</summary>
        static bool OwnLook
        {
            get
            {
                if (ownLook < 0) ownLook = System.Array.IndexOf(Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs(), "--nova-own") >= 0 ? 1 : 0;
                return ownLook == 1;
            }
        }

        public static void Cast(SkillContext ctx)
        {
            ctx.BmFx = BattlemageFxTimeline.Begin(ctx, "FrostNova", SkillTable.BmNovaHitMs + 900f, true);
            // SFX CastStart: AK_SFX_BM03_charge (0.7 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.NovaCharge);
            if (!OwnLook && WizardAbsoluteFrost3DFx.TryCast(ctx)) { ctx.BmFx.AltLook = true; return; } // the whole picture, hit included
            if (ElementLightLook.Active) Charge(ctx);
        }

        /// <summary>The ring bursts (SkillEffects.Strike at BmNovaHitMs). `hit` = monsters inside the circle, each now frozen (bosses slowed).</summary>
        public static void OnStrike(SkillContext ctx, SkillEffect e, Vector2 center, List<Monster> hit)
        {
            // SFX Hit: AK_SFX_BM03_nova (0.8 s): the spell's own explosion, plays even when nothing is caught (lead decision 22/12/2026)
            BattlemageSfx.Play(ctx, BattlemageSfx.NovaBurst, BattlemageSfx.HitVolume);
            bool alt = ctx.BmFx != null && ctx.BmFx.AltLook;                         // Absolute Frost 3D picture already plays its own eruption
            if (ElementLightLook.Active && !alt) Burst(ctx, e, center, new List<Monster>(hit)); // copy: `hit` is reused by the next strike
            if (hit.Count == 0) return;
            BattlemageFxTimeline t = ctx.BmFx;
            int n = Mathf.Min(MaxFreezeCues, hit.Count);
            for (int i = 0; i < n; i++)
            {
                // SFX EachTargetFrozen: AK_SFX_BM03_freeze v01-v03 (0.55 s), staggered a little per target
                if (t != null) t.At(t.AgeMs + 60f + i * FreezeCueGapMs, () => BattlemageSfx.Play(ctx, BattlemageSfx.NovaFreeze, 0.7f));
                else BattlemageSfx.Play(ctx, BattlemageSfx.NovaFreeze, 0.7f);
            }
            if (t == null) return;
            float thawAt = t.AgeMs + SkillTable.BmNovaFreezeMs;
            t.ExtendTo(thawAt + 800f);
            // SFX FreezeEnd: AK_SFX_BM03_thaw (0.7 s); the picture of phase 4 (shells shatter, mist fades) runs on the FX's own clock, same ms
            t.At(thawAt, () => BattlemageSfx.Play(ctx, BattlemageSfx.NovaThaw));
        }

        /// <summary>Staff-tip offset from the feet (picture units: x right, y up): the staff is raised on the side the caster faces.</summary>
        static Vector2 StaffTip(SkillContext ctx)
        {
            float H = BattlemageLook.H, side = ctx.Dir.x < -0.2f ? -1f : 1f;
            return new Vector2(side * 0.34f * H, 1.25f * H);
        }

        /// <summary>Phases 1-2 (0 .. hit), following the caster.</summary>
        static void Charge(SkillContext ctx)
        {
            float H = BattlemageLook.H, hitMs = SkillTable.BmNovaHitMs, r = RadiusUnits(ctx), d = 2f * r;
            HeroController caster = ctx.Body.Hero;
            Vector2 tip = StaffTip(ctx);
            var fx = ClericLightFx.Create("BmNovaCharge", ctx.Feet, caster, hitMs + 150f, ClericLightFx.DimFor(caster, null));
            // phase 1: violet snowflake sigil + pool under the feet, flash and frost swirls at the staff tip
            fx.Ground(BattlemageLook.Fill(Arcane), 0f, hitMs + 100f, 0.6f * H, 1.7f * H, 0.85f).Env(120f, 100f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.M(ElementLightLook.Snowflake, Arcane, ClericLightLook.Role.Glyph), 0f, hitMs + 100f, 0.4f * H, 1.3f * H, 0.55f, ClericLightFx.Squash, 90f, 3).Env(100f, 100f)
              .Upright(BattlemageLook.Flash(Arcane), ClericLightFx.Band.Front, false, 0f, hitMs + 60f, 0.25f * H, 0.75f * H, 0.25f * H, 0.75f * H, 0.8f, tip, 2).Env(80f, 60f);
            Material swirl = BattlemageLook.M(ElementLightLook.SwirlIce, Ice, ClericLightLook.Role.Line);
            for (int k = 0; k < 3; k++)                                    // three staggered swirls at 120 deg read as mist coiling round the staff
            {
                float t0 = k * 110f;
                fx.Upright(swirl, ClericLightFx.Band.Front, false, t0, Mathf.Min(hitMs + 40f, t0 + 300f), 0.5f * H, 1.05f * H, 0.5f * H, 1.05f * H, 0.7f, tip, 1)
                  .Turn(30f + k * 120f).Env(70f, 120f).Kind(k == 0 ? LayerKind.Main : LayerKind.Detail);
            }
            // phase 2: the ice ring spreads from the feet (half the radius by the burst), an arcane ring just inside it
            fx.Ground(BattlemageLook.M(ElementLightLook.FrostRing, Ice, ClericLightLook.Role.Line), 150f, hitMs + 60f, 0.5f * H, d * 0.5f / 0.955f, 0.9f, ClericLightFx.Squash, 40f, 6).Reveal(200f).Env(60f, 80f)
              .Ground(BattlemageLook.Ring(Arcane), 150f, hitMs + 40f, 0.4f * H, d * 0.45f / 0.78f, 0.75f, ClericLightFx.Squash, 0f, 5).Env(60f, 80f);
            Color snow = Ice.Light, violet = BattlemageLook.A(Arcane.Light, 0.9f);
            fx.At(0f, f => BattlemageLook.Converge(f, f.Anchor + tip, 12, 1.1f * H, 380f, 1.5f, 3f, snow, true))
              .At(200f, f => BattlemageLook.Converge(f, f.Anchor + tip, 8, 0.9f * H, 240f, 1.5f, 2.5f, violet, false))
              .At(160f, f => f.Puff(true, f.Anchor, 8, 0.9f * H, 10f, 1.5f, 2.5f, snow, 0.5f));
        }

        /// <summary>Phases 3-4 at `center` (fixed: the caster may walk off after the burst).</summary>
        static void Burst(SkillContext ctx, SkillEffect e, Vector2 center, List<Monster> hit)
        {
            float H = BattlemageLook.H, r = e.Radius * ctx.Units, d = 2f * r, freeze = SkillTable.BmNovaFreezeMs, end = freeze + 600f;
            float dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            var fx = ClericLightFx.Create("BmNovaBurst", center, null, end, dim);
            fx.Upright(BattlemageLook.Flash(Ice), ClericLightFx.Band.Over, false, 0f, 200f, 0.5f * H, 1.8f * H, 0.5f * H, 1.8f * H, 0.9f, new Vector2(0f, 0.5f * H), 3)
              // shockwave + violet wave, both stopping on the gameplay radius (burst-ring band at 0.78 of the quad, war-shock at 0.867)
              .Ground(BattlemageLook.Ring(Ice), 0f, 300f, 0.3f * H, d / 0.78f, 1f, ClericLightFx.Squash, 0f, 9).Env(0f, 120f)
              .Ground(BattlemageLook.Ring(Arcane), 40f, 360f, 0.3f * H, d / 0.78f, 0.8f, ClericLightFx.Squash, 0f, 8).Env(0f, 140f)
              .Ground(BattlemageLook.M(BattlemageLook.Shock, Ice, ClericLightLook.Role.Line), 0f, 280f, 0.3f * H, d / 0.867f, 0.7f, ClericLightFx.Squash, 0f, 9).Env(0f, 140f).Kind(LayerKind.Detail)
              .Ground(BattlemageLook.Fill(Arcane), 0f, 900f, d * 0.5f, d * 1.05f, 1f).Env(40f, 400f).Kind(LayerKind.Glow)
              // the area's rim: an ice rune ring on the real radius with two bright arcs running round, a faint snowflake inside
              .Ground(BattlemageLook.M(ElementLightLook.FrostRing, Ice, ClericLightLook.Role.Arc), 0f, 1000f, d / 0.955f, d / 0.955f, 0.9f, ClericLightFx.Squash, 0f, 6).Reveal(140f).Arc(3.5f, 0f, 2).Env(20f, 400f)
              .Ground(BattlemageLook.M(ElementLightLook.Snowflake, Ice, ClericLightLook.Role.Glyph), 0f, 800f, 0.8f * H, d * 0.6f, 0.35f, ClericLightFx.Squash, 20f, 3).Env(30f, 400f).Kind(LayerKind.Detail)
              // phase 4: frost mist swirling on the ground, lingering through the freeze and fading as it thaws
              .Ground(BattlemageLook.M(ElementLightLook.SwirlIce, Ice, ClericLightLook.Role.Line), 250f, end, d * 0.7f, d * 0.9f, 0.32f, ClericLightFx.Squash, 25f, 2).Env(300f, 650f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.M(ElementLightLook.SwirlIce, Arcane, ClericLightLook.Role.Line), 300f, end, d * 0.45f, d * 0.6f, 0.25f, ClericLightFx.Squash, -18f, 2).Env(300f, 650f).Kind(LayerKind.Glow);
            Markers(fx, r, H);
            SpikeRing(ctx, center, r, H, dim);
            Color snow = Ice.Light, violet = BattlemageLook.A(Arcane.Light, 0.85f), mist = BattlemageLook.A(BattlemageLook.Steam.Main, 0.32f);
            fx.At(0f, f => f.Ring(true, center + new Vector2(0f, 4f), 18, r * 2.2f, 2f, 3.5f, snow, 0.45f))
              .At(30f, f => f.Ring(false, center + new Vector2(0f, 4f), 10, r * 1.8f, 2f, 3f, violet, 0.5f))
              .At(0f, f => BattlemageSkills.Punch(ctx, 0.15f, 30f))
              .At(300f, f => f.Puff(false, center, 16, r * 0.9f, 4f, 4f, 7f, mist, 1.4f))
              .At(freeze, f => f.Puff(false, center, 12, r * 0.8f, 6f, 3f, 6f, mist, 1.1f))
              .At(freeze, f => f.Puff(true, center, 10, r * 0.8f, 12f, 1.5f, 2.5f, snow, 0.6f));
            int shells = 0;
            for (int i = 0; i < hit.Count && shells < BattlemageFrostNovaIceShellFx.MaxShells; i++)
            {
                Monster m = hit[i];
                if (m == null || m.IsDying) continue;
                if (m.IsBoss) { BattlemageFrostNovaIceShellFx.Chill(m, dim); continue; } // bosses are only slowed: a frost puff, no shell
                BattlemageFrostNovaIceShellFx.Encase(m, 60f + shells * FreezeCueGapMs, freeze, dim);
                shells++;
            }
        }

        /// <summary>Gold crescents on the left / right of the rim, gold stars at the front / back (board phase 3 and the range panel).</summary>
        static void Markers(ClericLightFx fx, float r, float H)
        {
            Material moon = BattlemageLook.Glyph(ElementLightLook.SwirlIce, BattlemageLook.Star), star = BattlemageLook.Glyph(ClericLightLook.Star, BattlemageLook.Star);
            for (int k = 0; k < 4; k++)
            {
                bool side = k % 2 == 0;
                Vector2 off = ClericLightFx.GroundRing(k * Mathf.PI * 0.5f, r);
                fx.Upright(side ? moon : star, ClericLightFx.Band.Over, false, 60f, 1000f, 0.15f * H, (side ? 0.5f : 0.42f) * H, 0.15f * H, (side ? 0.5f : 0.42f) * H, 0.95f,
                        off + new Vector2(0f, 0.3f * H), 4)
                  .Floor(0.3f * H).Turn(k == 2 ? 180f : 0f).Pop(140f).Env(0f, 350f);
            }
        }

        /// <summary>Ice spikes erupting on the rim, leaning outward; each cluster y-sorts on its own ground point (back ones behind the caster).</summary>
        static void SpikeRing(SkillContext ctx, Vector2 center, float r, float H, float dim)
        {
            Material tall = BattlemageLook.Glyph(ElementLightLook.IceShard, Ice), accent = BattlemageLook.Glyph(ElementLightLook.IceShard, Arcane);
            float a0 = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < Spikes; i++)
            {
                float a = a0 + i * Mathf.PI * 2f / Spikes, h = (i % 3 == 0 ? 1f : i % 3 == 1 ? 0.75f : 0.55f) * H, lean = -Mathf.Cos(a) * 28f, t0 = 70f + (i % 2) * 25f;
                Vector2 off = ClericLightFx.GroundRing(a, r * 0.95f);
                var fx = ClericLightFx.Create("BmNovaSpike", center, null, 1000f, dim).OverAt(GameConfig.OrderBase(center.y + off.y));
                fx.Upright(tall, ClericLightFx.Band.Over, true, t0, 1000f, 0.16f * H, 0.28f * H, h * 0.25f, h, 0.92f, off + new Vector2(0f, -1f), 1)
                  .Floor().Turn(lean).Pop(130f).Env(20f, 300f).DissolveOut(300f)
                  .Upright(accent, ClericLightFx.Band.Over, true, t0 + 30f, 960f, 0.12f * H, 0.2f * H, h * 0.15f, h * 0.55f, 0.85f, off + new Vector2((Mathf.Cos(a) >= 0f ? 0.12f : -0.12f) * H, -1.5f), 2)
                  .Floor().Turn(lean * 1.6f + (lean >= 0f ? 14f : -14f)).Pop(130f).Env(20f, 300f).DissolveOut(300f).Kind(LayerKind.Detail);
            }
        }

        static float RadiusUnits(SkillContext ctx)
        {
            foreach (SkillEffect e in ctx.Def.Effects) if (e.Kind == EffectKind.Strike) return e.Radius * ctx.Units;
            return 2.8f * ctx.Units;
        }
    }
}
