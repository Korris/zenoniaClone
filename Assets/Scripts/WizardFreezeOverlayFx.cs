using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Battlemage freeze picture (spec "Freeze shader #B9EFFF, ice overlay alpha 0.45"): an ice block round a frozen monster for the freeze's time,
    /// then it shatters in 150 ms. Shared by Glacier Breaker, Absolute Frost and Stellar Zero; drawn per monster caught (at most `max`), never on a
    /// boss (StatusRules.ForBoss turns their freeze into a slow) and not for strangers' casts (rule 12). Ice crystals standing round the feet sort
    /// with the ground (Floor), a pale cyan sheen + a white rim over the body.
    /// </summary>
    public static class WizardFreezeOverlayFx
    {
        static readonly ClericLightLook.Pal P = new ClericLightLook.Pal("BmFreeze", 0xB9EFFF, 0xE9FBFF, 0xFFFFFF, 0x3A8CA8, new Color(0.04f, 0.12f, 0.18f));

        /// <summary>Freezes every non-boss monster within `r` of `centre` (at most `max`) for `ms`; `delayMs` = when the freeze lands in the caller's timeline.</summary>
        public static void Around(Vector2 centre, float r, float ms, float dim, float delayMs = 0f, int max = 8)
        {
            if (ClericLightFx.TierOf(dim) == FxTier.Far) return;
            int n = 0;
            foreach (Monster m in Monster.All)
            {
                if (m == null || m.IsDying || m.IsBoss || (m.Feet - centre).sqrMagnitude > r * r) continue;
                if (n++ >= max) break;
                On(m.Feet, ms, dim, delayMs);
            }
        }

        /// <summary>The monster nearest to `at` (within 12 units) freezes, if it is not a boss.</summary>
        public static void Nearest(Vector2 at, float ms, float dim)
        {
            if (ClericLightFx.TierOf(dim) == FxTier.Far) return;
            Monster best = null; float bd = 12f * 12f;
            foreach (Monster m in Monster.All)
            {
                if (m == null || m.IsDying) continue;
                float d = (m.Feet - at).sqrMagnitude;
                if (d < bd) { bd = d; best = m; }
            }
            if (best != null && !best.IsBoss) On(best.Feet, ms, dim, 0f);
        }

        /// <summary>One ice block at the feet `feet`, from `t0` for `ms`, then a 150 ms shatter.</summary>
        public static void On(Vector2 feet, float ms, float dim, float t0)
        {
            float H = BattlemageLook.H, end = t0 + ms;
            var fx = ClericLightFx.Create("BmFreeze", feet, null, end + 200f, dim);
            Material shard = BattlemageLook.Glyph(ElementLightLook.IceShard, P);
            fx.Ground(BattlemageLook.Fill(P), t0, end, 0.7f * H, 0.8f * H, 0.9f).Env(80f, 150f).Kind(LayerKind.Glow)
              .Upright(BattlemageLook.Flash(P), ClericLightFx.Band.Over, false, t0, end, 0.6f * H, 0.7f * H, 0.7f * H, 0.8f * H, 0.3f, new Vector2(0f, 0.4f * H), -2).Pop(120f).Env(60f, 120f).Kind(LayerKind.Glow); // pale ice sheen (alpha ~0.45 with the crystals)
            for (int i = 0; i < 4; i++)                                    // crystals round the feet, the tallest at the back
            {
                float x = (i - 1.5f) * 0.22f * H, h = (i == 1 || i == 2 ? 0.75f : 0.5f) * H;
                fx.Upright(shard, ClericLightFx.Band.Over, true, t0 + 20f * i, end, 0.16f * H, 0.24f * H, h * 0.3f, h, 0.85f, new Vector2(x, -1f), -1)
                  .Turn((i - 1.5f) * -12f).Pop(110f).Env(30f, 150f).Kind(i % 2 == 0 ? LayerKind.Main : LayerKind.Detail);
            }
            // shatter: shards fly off, a short flash (150 ms, spec)
            Color c = P.Light;
            fx.Upright(BattlemageLook.Flash(P), ClericLightFx.Band.Over, false, end, end + 150f, 0.4f * H, 0.9f * H, 0.4f * H, 0.9f * H, 0.6f, new Vector2(0f, 0.4f * H), 2)
              .At(end, f => f.Ring(true, f.Anchor + new Vector2(0f, 0.4f * BattlemageLook.H), 7, 1.8f * BattlemageLook.H, 1.5f, 2.5f, c, 0.3f));
        }
    }
}
