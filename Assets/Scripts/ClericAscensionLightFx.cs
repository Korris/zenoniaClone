using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Divine Ascension (Cleric ultimate, 19/12/2026: revive + heal), ChatGPT "VFX Design Specification V1.0"
    /// (docs/reference/cleric-revive/divine-ascension-revive-vfx-spec-chatgpt.txt). Theme "grace descends, life wakes": 70 % ivory / gold, 20 % gold,
    /// 10 % life green; no giant angel, no solid white column, no screen flash. 2900 ms; the release (heal + revive, SkillTable atMs 900) at 900 ms:
    ///  A01 0-2400    sacred ground glow, soft pool 0.6 H -> the full 5-tile circle (opens by 850 ms);
    ///  A02 80-2400   divine seal: the boundary ring exactly on the 5-tile radius (does not spin: it shows the range) + an inner ring + the
    ///                8-petal star seal at the centre, brightest 900-1100 ms, dissolves 1700-2400;
    ///  A03 240-2100  astral rune orbit (r 1.95 H, 12 deg / s), flares at 900 ms;
    ///  A04 900-1400  blessing wave: a thin ring running out to the radius (reaches it at 1250 ms);
    ///  B01 0-1150    holy focus at the raised hand, growing through the cast, swells at 900 ms;
    ///  B02 100-950   gathering stardust curling into the hand;
    ///  B03 650-1550  wings of grace: light wings + 3 trail ribbons a side opening behind the caster (Ease Out), dissolving tip -> root;
    ///  B04 450-1600  ascension halo over the head, rising 0.12 H;
    ///  B05 880-1080  release flash + 4-point star at the hand;
    ///  C01 1500-2900 sacred afterglow motes drifting up.
    /// Revived allies: ClericReviveFx (R01-R05) at the release; healed allies: ClericLightSkills.AllySpark. Crowd: ClericLightFx tiers (rule 12).
    /// </summary>
    public static class ClericAscensionLightFx
    {
        const float Ms = 2900f, ReleaseMs = 900f, H = 24f, Hand = 25f;   // H: hero height in world units (as ClericReviveFx); Hand: raised hand lift

        public static void Cast(SkillContext ctx)
        {
            float rTiles = 5f;
            foreach (SkillEffect e in ctx.Def.Effects) if (e.Radius > 0f) { rTiles = e.Radius; break; }
            ClericLightLook.Pal p = ClericLightLook.Ascend, sage = ClericLightLook.Sage;
            HeroController caster = ctx.Body.Hero;
            float r = rTiles * ctx.Units, d = 2f * r, ring = d / 0.955f;
            var fx = ClericLightFx.Create("Ascension", caster.Position, caster, Ms, ClericLightFx.DimFor(caster, null));
            Vector2 hand = new Vector2(0f, Hand);
            // The painted rite (PhoenixRebirth: lotus pond + field, deformable phoenix, ~200 motes) replaces A01, A03, A04, B02, B03 and the old sprites
            bool rite = PhoenixRebirth.Attach(fx, r, FallenAllies(caster, r));

            // A01 sacred ground glow
            if (!rite) fx.Ground(ClericLightLook.M(ClericLightLook.Band, p, ClericLightLook.Role.Fill), 0f, 2400f, 0.6f * H, d, 1f).Env(450f, 1300f).Kind(LayerKind.Glow);

            // A02 divine seal: boundary ring on the radius (no spin), inner ring, 8-petal star seal at the centre
            fx.Ground(ClericLightLook.M(ClericLightLook.RuneRing, p, ClericLightLook.Role.Arc), 80f, 2400f, ring * 0.9f, ring, 0.82f, ClericLightFx.Squash, 0f, 5).Arc(1.6f, 0f, 2).Env(470f, 700f).Dissolve()
              .Ground(ClericLightLook.M(ClericLightLook.Band, p, ClericLightLook.Role.Line), 80f, 2400f, d * 0.85f, d * 0.94f / 0.78f, 0.55f, ClericLightFx.Squash, 0f, 5).Env(470f, 700f).Dissolve().Kind(LayerKind.Detail)
              .Ground(ClericLightLook.M(ClericLightLook.SigilStar, p, ClericLightLook.Role.Line), 80f, 2400f, d * 0.3f, d * 0.42f, 0.75f, ClericLightFx.Squash, 6f, 6).Env(470f, 700f).Dissolve();

            // A03 astral rune orbit
            if (!rite) fx.Ground(ClericLightLook.M(ClericLightLook.Rune, p, ClericLightLook.Role.Line), 240f, 2100f, 3.6f * H, 3.9f * H, 0.55f, ClericLightFx.Squash, 12f, 6).Env(300f, 500f).Kind(LayerKind.Detail);

            // A04 blessing wave at the release, out to the radius by 1250 ms
            if (!rite) fx.Ground(ClericLightLook.M(ClericLightLook.Band, p, ClericLightLook.Role.Line), ReleaseMs, 1400f, 0.7f * H, d / 0.78f, 0.65f, ClericLightFx.Squash, 0f, 8).Env(40f, 180f);

            // B01 holy focus at the raised hand (grows through the cast), B05 the release flash + star
            fx.Upright(ClericLightLook.M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Over, false, 0f, 1150f, 0.16f * H, 0.32f * H, 0.16f * H, 0.32f * H, 0.7f, hand).Env(250f, 220f)
              .Upright(ClericLightLook.M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Over, false, 880f, 1080f, 0.15f * H, 0.65f * H, 0.15f * H, 0.65f * H, 0.75f, hand, 2)
              .Upright(ClericLightLook.M(ClericLightLook.Star, p, ClericLightLook.Role.Glyph), ClericLightFx.Band.Over, false, 880f, 1100f, 0.2f * H, 0.5f * H, 0.2f * H, 0.5f * H, 0.9f, hand, 3);

            // B02 stardust curling into the hand during the cast
            int dustCues = rite ? 0 : fx.Lod == FxTier.Own ? 8 : fx.Lod == FxTier.Near ? 4 : 2;
            for (int k = 0; k < dustCues; k++)
            {
                float ms = 100f + k * (800f / dustCues);
                fx.At(ms, f =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float a = Random.value * Mathf.PI * 2f, rad = Random.Range(0.5f, 1.1f) * H;
                        Vector2 from = new Vector2(Mathf.Cos(a) * rad, Hand * 0.4f + Mathf.Sin(a) * rad * 0.6f);
                        f.Emit(i % 2 == 0, f.Anchor + from, (hand - from) / 0.5f, Random.Range(1.1f, 1.8f), ClericLightLook.A(i % 2 == 0 ? p.Light : p.Main, 0.8f), 0.5f);
                    }
                });
            }

            // B03 wings of grace: soft light wings + 3 trail ribbons a side sweeping out and up from the shoulders
            if (!rite) fx.Upright(ClericLightLook.M(ClericLightLook.Wings, p, ClericLightLook.Role.Glyph), ClericLightFx.Band.Behind, false, 650f, 1550f, 0.6f * H, 2.5f * H, 0.4f * H, 1.55f * H, 0.45f, new Vector2(0f, 0.75f * H), -2).Env(400f, 350f).Dissolve();
            if (fx.Lod != FxTier.Far && !rite)
            {
                float[] len = { 1.35f, 1.05f, 0.72f }, lift = { 0.75f, 0.45f, 0.18f }, wid = { 0.22f, 0.16f, 0.12f };
                int ribbons = fx.Lod == FxTier.Own ? 3 : 2;
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < ribbons; i++)
                    {
                        Vector2 root = new Vector2(side * 0.12f * H, 0.6f * H);
                        Vector2 reach = new Vector2(side * len[i] * H, lift[i] * H);
                        fx.Upright(ClericLightLook.M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Behind, false, 650f + i * 40f, 1250f + i * 40f, 0.12f * H, 0.06f * H, 0.12f * H, 0.06f * H, 0.7f, root, -1)
                          .Move(reach).Trail(i == 0 ? p : ClericLightLook.Spirit, wid[i] * H, 0.45f);
                    }
            }

            // B04 ascension halo over the head, rising
            fx.Upright(ClericLightLook.M(ClericLightLook.Band, p, ClericLightLook.Role.Line), ClericLightFx.Band.Over, false, 450f, 1600f, 0.5f * H, 0.58f * H, 0.12f * H, 0.14f * H, 0.6f, new Vector2(0f, 1.13f * H), 1).Rise(0.12f * H).Env(200f, 300f).Dissolve();

            // C01 afterglow motes + a soft green lift for the healed
            fx.At(1500f, f => f.Puff(false, f.Anchor, 14, r * 0.7f, 0.25f * H, 1.2f, 2f, ClericLightLook.A(p.Light, 0.45f), 1.4f))
              .At(1100f, f => f.Puff(true, f.Anchor, 8, r * 0.5f, 0.6f * H, 1.4f, 2f, ClericLightLook.A(sage.Light, 0.8f), 0.8f));

            if (!rite) Painted(caster, r, fx);
            if (ctx.Body.IsLocal) fx.At(ReleaseMs, f => CameraFollow.SkillShake(0.2f));
        }

        /// <summary>
        /// The painted half (ChatGPT "Phượng hoàng tái sinh", docs/reference/cleric-revive/divine-ascension-art-plan-chatgpt.txt): the holy phoenix
        /// folded behind the Cleric rises while the cast gathers, at the release it spreads its wings (~3 H) and climbs away dissolving into light;
        /// a sacred lotus bud grows under every fallen ally in the circle and blooms when they stand up at the release.
        /// </summary>
        static void Painted(HeroController caster, float r, ClericLightFx fx)
        {
            const string Art = "divine-ascension/";
            float dim = fx.Dim;
            ClericPaintedFx.Create("Ascension", caster.Position, caster, Ms, dim)
                .Add(Art + "phoenix-folded", ClericPaintedFx.Layer.Behind, 0f, 1000f, new Vector2(0f, 0.3f * H), new Vector2(0f, 0.8f * H), 1.2f * H, 1.6f * H, 250f, 150f, 0.95f, 3f)
                .Add(Art + "phoenix-spread", ClericPaintedFx.Layer.Behind, 880f, 2300f, new Vector2(0f, 0.15f * H), new Vector2(0f, 0.9f * H), 2.1f * H, 2.5f * H, 120f, 700f, 0.95f, 2f); // capture 19/12: 3.2 H rising 1.7 H left the screen
            fx.At(1700f, f => f.Puff(true, f.Anchor + new Vector2(0f, 2f * H), 14, 1.1f * H, 0.5f * H, 1.4f, 2.2f, ClericLightLook.A(ClericLightLook.Ascend.Light, 0.9f), 0.9f));
            if (fx.Lod == FxTier.Far || Zone.Main == null) return;
            foreach (Vector2 at in FallenAllies(caster, r))
            {
                ClericPaintedFx.Create("Lotus", at, null, Ms, dim)
                    .Add(Art + "lotus-bud", ClericPaintedFx.Layer.Behind, 120f, 1000f, new Vector2(0f, -0.15f * H), new Vector2(0f, -0.15f * H), 0.35f * H, 0.7f * H, 200f, 120f, 0.95f)
                    .Add(Art + "lotus-bloom", ClericPaintedFx.Layer.Behind, 900f, 2300f, new Vector2(0f, -0.2f * H), new Vector2(0f, -0.2f * H), 0.6f * H, 0.95f * H, 120f, 600f, 0.95f);
            }
        }

        /// <summary>Where the fallen party allies in the circle lie (picture only: the authority decides the revive).</summary>
        static List<Vector2> FallenAllies(HeroController caster, float r)
        {
            var list = new List<Vector2>();
            if (Zone.Main == null) return list;
            foreach (HeroController h in Zone.Main.Heroes.All)
                if (h != null && h.IsDead && PartyAllies.Are(caster, h) && (h.Position - caster.Position).sqrMagnitude <= r * r) list.Add(h.Position);
            return list;
        }
    }
}
