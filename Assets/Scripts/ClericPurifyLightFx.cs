using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Purification, RO3 Soft Fantasy V1 (spec 4.7 CLERIC_PURIFICATION_V1, Ruwach + Lex Divina light), replacing the painted choreography.
    /// Skill data (SkillTable, 19/12/2026): Cleanse around the caster, radius 3 tiles, at 300 ms = the bell ring / chain break (no damage any more; allies in the circle are cleansed too). 760 ms, white-teal #E3FAED / #B6E8D8, bad status lilac #A58CBD:
    ///  1. a white-teal rune ring under the feet (1.4 H) + a thin wave running out to the cleanse radius, 2. a thin Latin cross over the head,
    ///  3. lilac specks (the bad status) leaving the body and 4. breaking apart (LightBlob _Dissolve), 5. a white-teal flash at the end + sparks.
    /// The identity is "the bad status pulled off and dissolved", not another heal ring. No monster flashes: the skill hits nothing.
    /// </summary>
    public static class ClericPurifyLightFx
    {
        const float Ms = 760f, BreakMs = 300f, H = 24f, ImmuneMs = 3000f;   // H: hero height in world units (as ClericReviveFx)
        static readonly string[] CleanseSounds = { "skills/cleric/purification-cleanse-a", "skills/cleric/purification-cleanse-b" };

        public static void Cast(SkillContext ctx)
        {
            SkillEffect cleanse = null;
            foreach (SkillEffect e in ctx.Def.Effects) if (e.Kind == EffectKind.Cleanse) { cleanse = e; break; }
            if (cleanse == null) return;
            ClericLightLook.Pal p = ClericLightLook.Purify, taint = ClericLightLook.Taint;
            float r = cleanse.Radius * ctx.Units;
            HeroController caster = ctx.Body.Hero;
            var fx = ClericLightFx.Create("Purification", caster.Position, caster, BreakMs + ImmuneMs + 150f, ClericLightFx.DimFor(caster, null)); // the seals last the immunity
            var afflicted = new List<HeroController>();
            var cleansed = new List<HeroController>();
            PartyInCircle(caster, r, afflicted, cleansed);
            // The painted rite (HolyBellRite: bell, water pool + ribbons, droplets, chains, seals) replaces the cross, the wave line and the old sprites
            bool rite = HolyBellRite.Attach(fx, r, caster, afflicted, cleansed);
            fx.Ground(ClericLightLook.M(ClericLightLook.Band, p, ClericLightLook.Role.Fill), 0f, 640f, 16f, 30f, 1f).Kind(LayerKind.Glow)
              .Ground(ClericLightLook.M(ClericLightLook.RuneRing, p, ClericLightLook.Role.Arc), 0f, 700f, 18f / 0.955f, 29f / 0.955f, 0.95f, ClericLightFx.Squash, 30f, 5).Arc(-6f).Env(60f, 300f)
              .Upright(ClericLightLook.M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Behind, false, 470f, 700f, 8f, 20f, 8f, 20f, 0.7f, new Vector2(0f, 10f), 1)
              .At(500f, f => f.Ring(true, f.Anchor + new Vector2(0f, 8f), 6, 34f, 1.6f, 2.4f, p.Light, 0.3f))
              // the status lifted: crystal chime at the white-teal flash (rule 8a; own loud, party quieter, strangers silent)
              .At(BreakMs, f => { if (f.Lod != FxTier.Far) GameSfx.PlayAny(CleanseSounds, f.Lod == FxTier.Own ? 0.8f : 0.45f); }); // at the chain break (SkillTable atMs 300)

            // The bad status: lilac specks start on the body, drift out and up, and crumble (dissolve) on the way
            int specks = fx.Lod == FxTier.Own ? 5 : fx.Lod == FxTier.Near ? 3 : 1;
            Material speck = ClericLightLook.M(ClericLightLook.Mote, taint, ClericLightLook.Role.Glyph);
            for (int i = 0; i < specks; i++)
            {
                float a = (i + 0.5f) / specks * Mathf.PI + Mathf.PI * 0.05f * (i % 2 == 0 ? 1f : -1f);  // fan over the upper half
                Vector2 from = new Vector2(Mathf.Cos(a) * 4f, 6f + Mathf.Sin(a) * 6f), dir = new Vector2(Mathf.Cos(a) * 14f, 6f + Mathf.Sin(a) * 8f);
                float t0 = 90f + i * 35f, s = 4.5f - i % 2;
                fx.Upright(speck, ClericLightFx.Band.Front, false, t0, t0 + 520f, s, s * 0.7f, s, s * 0.7f, 0.9f, from, 2).Move(dir).Dissolve().Env(60f, 0f);
            }
            if (!rite)
                fx.Ground(ClericLightLook.M(ClericLightLook.Band, p, ClericLightLook.Role.Line), 60f, 520f, 12f, 2f * r / 0.78f, 0.6f, ClericLightFx.Squash, 0f, 4)
                  .Upright(ClericLightLook.M(ClericLightLook.Latin, p, ClericLightLook.Role.Glyph), ClericLightFx.Band.Over, false, 40f, 700f, 6.5f, 8f, 9f, 11f, 0.95f, new Vector2(0f, 30f)).Rise(4f).Env(80f, 260f);
            if (!rite) Painted(caster, r, fx);
        }

        /// <summary>
        /// The painted half (ChatGPT "Chuông Thánh Thanh Tẩy", docs/reference/cleric-revive/purification-art-plan-chatgpt.txt): a crystal holy
        /// bell over the Cleric rings, a pure-water ribbon turns and spreads to the 3-tile radius, a cursed chain over every afflicted ally
        /// snaps at the ring (300 ms, the cleanse) and dissolves, and a small crystal seal floats by each cleansed ally's shoulder for the
        /// 3 s immunity. Afflicted = what this process sees (slow / poison / freeze / stun...) before the cleanse lands.
        /// </summary>
        static void Painted(HeroController caster, float r, ClericLightFx fx)
        {
            const string Art = "purification/";
            float dim = fx.Dim;
            ClericPaintedFx.Create("Purification", caster.Position, caster, 1100f, dim)
                .Add(Art + "bell", ClericPaintedFx.Layer.Over, 0f, 1000f, new Vector2(0f, 1.2f * H), new Vector2(0f, 1.35f * H), 0.7f * H, 0.8f * H, 100f, 260f, 1f, 12f) // capture 19/12: 0.5 H read too small
                .Add(Art + "water-ribbon", ClericPaintedFx.Layer.Ground, 60f, 900f, new Vector2(0f, 0.2f * H), new Vector2(0f, 0.2f * H), 0.6f * H, 1.6f * r, 100f, 360f, 0.8f, 0f, true, false, 200f, true);
            fx.At(BreakMs, f => f.Ring(true, f.Anchor + new Vector2(0f, 1.4f * H), 10, 30f, 1.4f, 2.2f, ClericLightLook.Purify.Light, 0.4f));
            var afflictedList = new List<HeroController>();
            var cleansed = new List<HeroController>();
            PartyInCircle(caster, r, afflictedList, cleansed);
            foreach (HeroController h in cleansed)
            {
                bool afflicted = afflictedList.Contains(h);
                var p = ClericPaintedFx.Create("PurifyAlly", h.Position, h, BreakMs + ImmuneMs, dim);
                if (afflicted)
                {
                    p.Add(Art + "broken-chain", ClericPaintedFx.Layer.Over, 0f, BreakMs + 420f, new Vector2(0f, 0.45f * H), new Vector2(0f, 0.75f * H), 0.38f * H, 0.46f * H, 80f, 420f, 0.95f, 5f, false);
                    fx.At(BreakMs, f => f.Puff(true, h.Position + new Vector2(0f, 0.6f * H), 8, 0.25f * H, 0.5f * H, 1.3f, 2f, ClericLightLook.A(ClericLightLook.Taint.Light, 0.9f), 0.5f));
                }
                if (fx.Lod != FxTier.Far)
                    p.Add(Art + "crystal-seal", ClericPaintedFx.Layer.Over, BreakMs, BreakMs + ImmuneMs, new Vector2(0.42f * H, 0.6f * H), new Vector2(0.42f * H, 0.75f * H), 0.3f * H, 0.36f * H, 200f, 450f, 1f, 4f, false);
            }
        }

        /// <summary>The living party (caster included) in the circle, and which of them carry a bad status this process can see.</summary>
        static void PartyInCircle(HeroController caster, float r, List<HeroController> afflicted, List<HeroController> cleansed)
        {
            if (Zone.Main == null) return;
            foreach (HeroController h in Zone.Main.Heroes.All)
            {
                if (h == null || h.IsDead || h != caster && !PartyAllies.Are(caster, h) || (h.Position - caster.Position).sqrMagnitude > r * r) continue;
                cleansed.Add(h);
                if (h.WantedFrozen || h.WantedStatus.Mask != 0 || h.PoisonMsLeft > 0f) afflicted.Add(h);
            }
        }
    }
}
