using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Short bursts of BM06 Rune Ward (board BM06_Rune_Ward.png) on ClericLightFx timelines; the maintained runes / bubble are
    /// BattlemageRuneWardBubble. Amethyst (BattlemagePhaseStepFx.Amethyst) body, gold star accents. `fx` follows the caster, its clock = the cast's.
    /// </summary>
    static class BattlemageRuneWardBursts
    {
        static float H { get { return BattlemageLook.H; } }
        static ClericLightLook.Pal Am { get { return BattlemagePhaseStepFx.Amethyst; } }
        static ClericLightLook.Pal Gold { get { return BattlemageLook.Star; } }
        static readonly Vector2 Chest = new Vector2(0f, 0.5f * BattlemageLook.H), Mid = new Vector2(0f, 0.56f * BattlemageLook.H);

        /// <summary>Phase 1 "Khắc ấn" (0 .. BmWardShieldMs): soft amethyst pool, a gold rune circle drawing itself in, motes gathered to the runes.</summary>
        public static void Runes(ClericLightFx fx, HeroController h)
        {
            float end = SkillTable.BmWardShieldMs + 260f;
            fx.Ground(BattlemageLook.Fill(Am), 0f, end, 0.6f * H, 1.6f * H, 0.85f, ClericLightFx.Squash, 0f, 3).Env(90f, 200f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.M(ClericLightLook.RuneRing, Gold, ClericLightLook.Role.Line), 0f, end, 1.0f * H, 1.7f * H, 0.7f, ClericLightFx.Squash, 45f, 4).Reveal(260f).Env(40f, 200f);
            Color lilac = Am.Light, gold = Gold.Light;
            fx.At(0f, f => BattlemageLook.Converge(f, h.Position + new Vector2(0f, 0.42f * H), 12, 1.0f * H, 260f, 1.2f, 2.1f, lilac, true));
            fx.At(180f, f => f.Puff(true, h.Position + new Vector2(0f, 0.42f * H), 4, 0.6f * H, 0.6f * H, 1.3f, 2.1f, gold, 0.45f));
        }

        /// <summary>Phase 2 "Kích hoạt": flash behind the body, the sphere's first ring swelling out, a gold star crown pop, sparkles off the surface.</summary>
        public static void Raise(ClericLightFx fx, HeroController h)
        {
            float t = fx.AgeMs;
            fx.Upright(BattlemageLook.Flash(Am), ClericLightFx.Band.Behind, false, t, t + 220f, 0.4f * H, 1.5f * H, 0.4f * H, 1.5f * H, 0.75f, Chest, -2)
              .Upright(BattlemageLook.Ring(Am), ClericLightFx.Band.Behind, false, t, t + 300f, 0.6f * H, 2.0f * H, 0.62f * H, 2.05f * H, 0.8f, Mid, -1)
              .Upright(BattlemageLook.Glyph(ClericLightLook.Star, Gold), ClericLightFx.Band.Behind, false, t + 40f, t + 360f, 0.2f * H, 0.6f * H, 0.2f * H, 0.6f * H, 0.9f, new Vector2(0f, 1.42f * H), 1).Pop(110f)
              .Ground(BattlemageLook.Ring(Gold), t, t + 340f, 0.6f * H, 2.0f * H, 0.6f, ClericLightFx.Squash, 0f, 6);
            Color lilac = Am.Light, gold = Gold.Light;
            Vector2 at = h.Position + Mid;
            fx.At(t + 60f, f => { f.Ring(true, at, 8, 1.4f * H, 1.4f, 2.4f, gold, 0.4f); f.Ring(false, at, 10, 1.1f * H, 1.2f, 2f, lilac, 0.45f); });
        }

        /// <summary>Phase 3 "Chặn đòn": a ripple ring over the bubble and a gold spark where a side of the surface took the blow.</summary>
        public static void Ripple(ClericLightFx fx, HeroController h)
        {
            float t = fx.AgeMs, side = Random.value < 0.5f ? -1f : 1f;
            Vector2 hitOff = new Vector2(side * 0.74f * H, Mid.y + Random.Range(-0.15f, 0.25f) * H); // on the rim, beside the body: never over the face
            fx.Upright(BattlemageLook.Ring(Am), ClericLightFx.Band.Behind, false, t, t + 240f, 1.0f * H, 1.85f * H, 1.03f * H, 1.9f * H, 0.75f, Mid, 2)
              .Upright(BattlemageLook.Flash(Am), ClericLightFx.Band.Front, false, t, t + 170f, 0.2f * H, 0.65f * H, 0.2f * H, 0.65f * H, 0.8f, hitOff, 4)
              .Upright(BattlemageLook.Glyph(ClericLightLook.Star, Gold), ClericLightFx.Band.Front, false, t, t + 220f, 0.14f * H, 0.38f * H, 0.14f * H, 0.38f * H, 0.95f, hitOff, 5).Pop(70f);
            Color gold = Gold.Light;
            Vector2 at = h.Position + hitOff;
            fx.At(t, f => f.Ring(true, at, 6, 1.1f * H, 1.2f, 2f, gold, 0.3f));
        }

        /// <summary>ShieldEnd release: the faceted sphere swells and burns away, a soft flash, stars and motes scatter.</summary>
        public static void Release(ClericLightFx fx, HeroController h)
        {
            float t = fx.AgeMs;
            fx.Upright(BattlemageLook.M(ElementLightLook.HexCells, Am, ClericLightLook.Role.Line), ClericLightFx.Band.Behind, false, t, t + 340f, 1.55f * H, 2.05f * H, 1.6f * H, 2.1f * H, 0.7f, Mid, -1).Dissolve()
              .Upright(BattlemageLook.Flash(Am), ClericLightFx.Band.Behind, false, t, t + 200f, 0.5f * H, 1.3f * H, 0.5f * H, 1.3f * H, 0.65f, Chest, 0);
            Color lilac = Am.Light, gold = Gold.Light;
            Vector2 at = h.Position + Mid;
            fx.At(t, f => { f.Ring(true, at, 12, 1.9f * H, 1.5f, 2.6f, gold, 0.45f); f.Puff(false, at, 12, 0.7f * H, 1.0f * H, 1.2f, 2.2f, lilac, 0.7f); });
        }

        /// <summary>Phase 4 "Phản lực": a mana pulse ring running out to `radius` round `center` (the caster), a gold rune ring behind it, a flash
        /// behind the cat and a spark on each monster when the wave reaches it.</summary>
        public static void Pulse(SkillContext ctx, float radius, Vector2 center, List<Monster> hit)
        {
            if (!SkillLightMaterials.Ready) return;
            HeroController h = ctx.Body.Hero;
            float d = Mathf.Max(2f * radius, 1.2f * H), waveMs = 420f;
            var fx = ClericLightFx.Create("BmRuneWardPulse", center, null, waveMs + 300f, ClericLightFx.DimFor(h, h)).OverAt(GameConfig.OrderBase(center.y) - 3);
            fx.Ground(BattlemageLook.Fill(Am), 0f, waveMs, 0.6f * H, 0.95f * d, 0.8f, ClericLightFx.Squash, 0f, 3).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.Ring(Am), 0f, waveMs, 0.5f * H, d, 0.95f, ClericLightFx.Squash, 0f, 6)
              .Ground(BattlemageLook.M(ClericLightLook.RuneRing, Gold, ClericLightLook.Role.Line), 40f, waveMs + 100f, 0.4f * H, 0.88f * d, 0.6f, ClericLightFx.Squash, 90f, 5)
              .Upright(BattlemageLook.Flash(Am), ClericLightFx.Band.Over, false, 0f, 200f, 0.4f * H, 1.3f * H, 0.4f * H, 1.3f * H, 0.6f, Chest, 0);
            Color lilac = Am.Light, gold = Gold.Light;
            float speed = 0.5f * d / (waveMs * 0.6f / 1000f); // the ring's ease-out covers most of its radius in the first ~60 % of its life
            fx.At(0f, f => { f.Ring(true, center + new Vector2(0f, 0.08f * H), 12, speed, 1.6f, 2.6f, gold, 0.45f); f.Ring(false, center + new Vector2(0f, 0.08f * H), 14, speed * 0.8f, 1.2f, 2.1f, lilac, 0.5f); });
            if (hit == null) return;
            for (int i = 0; i < hit.Count; i++)
            {
                Monster m = hit[i];
                if (m == null) continue;
                Vector2 feet = m.Feet, off = feet - center;
                float at = Mathf.Clamp01(off.magnitude / Mathf.Max(1f, 0.5f * d)) * waveMs * 0.45f;
                fx.Upright(BattlemageLook.Flash(Am), ClericLightFx.Band.Over, false, at, at + 180f, 0.25f * H, 0.8f * H, 0.25f * H, 0.8f * H, 0.8f, off + new Vector2(0f, 0.35f * H), 4).Floor(0.35f * H)
                  .Upright(BattlemageLook.Glyph(ClericLightLook.Star, Gold), ClericLightFx.Band.Over, false, at, at + 240f, 0.15f * H, 0.42f * H, 0.15f * H, 0.42f * H, 0.95f, off + new Vector2(0f, 0.35f * H), 5).Floor(0.35f * H).Pop(80f);
                Vector2 spark = feet + new Vector2(0f, 0.35f * H);
                fx.At(at, f => f.Ring(true, spark, 5, 1.0f * H, 1.2f, 2f, gold, 0.3f));
            }
        }
    }
}
