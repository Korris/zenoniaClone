using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM04 Moon Prison, the cage from the lock on (board phases 2-4), times in ms from the lock (= SkillTable.BmPrisonLockMs of the cast):
    ///  2 "Dựng kết giới" 0 .. ~350: six lunar crescent pillars (mask bm-moon-prison/crescent-pillar, Tools/battlemage-frost-nova-moon-prison-masks.py)
    ///    rise on the rim of the real radius, bowed outward, a gold star on each tip; violet flash at the centre;
    ///  3 "Giam giữ" .. BmPrisonHoldMs: a translucent violet dome with bright side arcs and a big gold crescent on top, a gold rune band floating
    ///    round it, the gold rune ring on the ground with arcs running round; every held monster gets a small violet lock ring and a gold crescent
    ///    over its head for the stun; star motes drift up;
    ///  4 "Giải ấn" BmPrisonHoldMs ..+500: pillars and dome dissolve, crescent shards fly out, gold and violet stars burst.
    /// Sorting: back pillars y-sort behind the monsters inside, the dome and the front pillars in front of them (on the ring's front edge).
    /// </summary>
    public static class BattlemageMoonPrisonCageFx
    {
        const int Pillars = 6;
        const string PillarMask = "bm-moon-prison/crescent-pillar";
        const float PillarTipX = 0.282f; // the crescent's two tips sit this share of the quad width right of its centre (the bulge goes left)
        const float ReleaseMs = 500f;

        static int oldPicture = -1;
        /// <summary>The old light-toolkit cage (dome + shader pillars) only with `--prison-old`; the hybrid painted cage
        /// (BattlemageMoonPrisonSpriteCage, 23/12/2026) is the default. Same pattern as `--cleave-a`.</summary>
        static bool UseOld
        {
            get
            {
                if (oldPicture < 0)
                    oldPicture = System.Array.IndexOf(Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs(), "--prison-old") >= 0 ? 1 : 0;
                return oldPicture == 1;
            }
        }

        public static void Build(SkillContext ctx, float r, Vector2 center, List<Monster> held)
        {
            float H = BattlemageLook.H, hold = SkillTable.BmPrisonHoldMs, d = 2f * r, end = hold + ReleaseMs, hp = 2.3f * H;
            float dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            ClericLightLook.Pal lunar = BattlemageMoonPrisonFx.Lunar, gold = BattlemageMoonPrisonFx.Gold;

            if (!UseOld && BattlemageMoonPrisonSpriteCage.Spawn(ctx.BmFx != null ? ctx.BmFx.transform : null, center, r, hold, dim) != null)
            {
                // hybrid picture: painted cage; the per-monster stun marks (small ring + crescent) stay from the old picture
                int m0 = 0;
                for (int i = 0; i < held.Count && m0 < 8; i++)
                {
                    Monster m = held[i];
                    if (m == null || m.IsDying || m.IsBoss) continue;
                    Lock(m, 60f + 40f * m0, hold, dim, lunar, gold);
                    m0++;
                }
                return;
            }

            // ground: rune ring (gold, arcs running round), star sigil, violet pool; held through the prison
            var ground = ClericLightFx.Create("BmPrisonGround", center, null, end, dim);
            ground.Ground(BattlemageLook.Fill(lunar), 0f, hold + 300f, d * 0.9f, d * 1.05f, 1f).Env(80f, 300f).Kind(LayerKind.Glow)
                  .Ground(SkillLightMaterials.M(ClericLightLook.RuneRing, gold, ClericLightLook.Role.Arc), 0f, hold + 300f, d / 0.96f, d / 0.96f, 0.95f, ClericLightFx.Squash, 0f, 6).Arc(2.5f, 0f, 4).Env(0f, 300f)
                  .Ground(SkillLightMaterials.M(ClericLightLook.SigilStar, lunar, ClericLightLook.Role.Line), 0f, hold + 300f, d * 0.78f, d * 0.78f, 0.5f, ClericLightFx.Squash, 15f, 5).Env(0f, 300f).Kind(LayerKind.Detail)
                  .Upright(BattlemageLook.Flash(lunar), ClericLightFx.Band.Over, false, 0f, 240f, 0.4f * H, 1.8f * H, 0.4f * H, 1.8f * H, 0.85f, new Vector2(0f, 0.7f * H), 3);
            BattlemageMoonPrisonFx.Markers(ground, r, 0f, hold + 50f, 250f);

            for (int k = 0; k < Pillars; k++) Pillar(k, center, r, hp, hold, dim, lunar, gold);
            Dome(center, r, hp, hold, dim, lunar, gold);

            Color g = gold.Light, v = BattlemageLook.A(lunar.Light, 0.9f);
            for (float ms = 300f; ms < hold - 100f; ms += 350f)                // star motes drifting up inside the cage
                ground.At(ms, f => { f.Puff(true, center, 3, r * 0.8f, 10f, 1.5f, 2.5f, g, 0.9f); f.Puff(false, center, 3, r * 0.8f, 8f, 2f, 3f, v, 0.9f); });
            Vector2 mid = center + new Vector2(0f, 0.9f * H);
            ground.At(hold, f => f.Ring(true, mid, 16, r * 2.4f, 2f, 3.5f, g, 0.55f))
                  .At(hold + 30f, f => f.Ring(false, mid, 12, r * 2f, 2f, 3.5f, v, 0.6f))
                  .At(hold + 60f, f => f.Puff(true, center, 10, r, 16f, 1.5f, 2.8f, g, 0.7f));

            int n = 0;
            for (int i = 0; i < held.Count && n < 8; i++)
            {
                Monster m = held[i];
                if (m == null || m.IsDying || m.IsBoss) continue;                 // a boss is only slowed: no lock picture
                Lock(m, 60f + 40f * n, hold, dim, lunar, gold);
                n++;
            }
        }

        /// <summary>Pillar k on the rim: bowed outward (mirrored on the right half), narrower toward the front / back where it is seen edge-on.</summary>
        static void Pillar(int k, Vector2 center, float r, float hp, float hold, float dim, ClericLightLook.Pal lunar, ClericLightLook.Pal gold)
        {
            float H = BattlemageLook.H, a = k * Mathf.PI * 2f / Pillars, cx = Mathf.Cos(a), t0 = k * 40f;
            float w = hp / 3f * (0.4f + 0.6f * Mathf.Abs(cx)), outward = cx >= 0f ? 1f : -1f;
            Vector2 foot = ClericLightFx.GroundRing(a, r);
            Vector2 off = foot + new Vector2(outward * PillarTipX * w, 0f);     // shift so both tips sit on the rim and the bulge points out
            var fx = ClericLightFx.Create("BmPrisonPillar", center, null, hold + ReleaseMs, dim).OverAt(GameConfig.OrderBase(center.y + foot.y));
            fx.Upright(SkillLightMaterials.M(PillarMask, lunar, ClericLightLook.Role.Glyph), ClericLightFx.Band.Over, false, t0, hold + 60f, w, w, 0.2f * hp, hp, 0.92f,
                    off + new Vector2(0f, 0.5f * hp), 1)
              .Floor(0.5f * hp).Turn(outward > 0f ? 180f : 0f).Pop(240f).Drop(-0.15f * hp, 260f).Env(100f, 120f).DissolveOut(320f)
              .Upright(BattlemageLook.Glyph(ClericLightLook.Star, gold), ClericLightFx.Band.Over, false, t0 + 200f, hold + 40f, 0.1f * H, 0.32f * H, 0.1f * H, 0.32f * H, 0.95f,
                    foot + new Vector2(0f, hp), 2)
              .Floor(hp).Pop(150f).Env(0f, 200f).Kind(LayerKind.Detail);
        }

        /// <summary>Translucent dome + bright side arcs + gold crescent on top + floating gold rune band, then shards flying out at the release.</summary>
        static void Dome(Vector2 center, float r, float hp, float hold, float dim, ClericLightLook.Pal lunar, ClericLightLook.Pal gold)
        {
            float H = BattlemageLook.H, w = 2.1f * r, h = hp * 1.12f, end = hold + ReleaseMs;
            Vector2 front = ClericLightFx.GroundRing(-Mathf.PI * 0.5f, r), foot = new Vector2(0f, front.y * 0.35f);
            var fx = ClericLightFx.Create("BmPrisonDome", center, null, end, dim).OverAt(GameConfig.OrderBase(center.y + front.y));
            fx.Upright(SkillLightMaterials.M(ClericLightLook.Dome, lunar, ClericLightLook.Role.Glyph), ClericLightFx.Band.Over, true, 150f, hold + 60f, w * 0.7f, w, h * 0.4f, h, 0.24f, foot, 0)
              .Floor().Pop(260f).Env(120f, 120f).DissolveOut(300f).Kind(LayerKind.Glow)
              .Upright(SkillLightMaterials.M("buff-dome-side", lunar, ClericLightLook.Role.Line), ClericLightFx.Band.Over, true, 170f, hold + 60f, w * 0.7f, w, h * 0.4f, h, 0.85f, foot, 1)
              .Floor().Pop(260f).Env(120f, 120f).DissolveOut(300f)
              .Upright(SkillLightMaterials.M(ClericLightLook.RuneRing, gold, ClericLightLook.Role.Line), ClericLightFx.Band.Over, false, 260f, hold + 40f, w * 0.6f, w * 0.92f, w * 0.18f, w * 0.29f, 0.55f,
                    new Vector2(0f, 0.95f * H), 2)
              .Floor(0.95f * H).Env(150f, 250f).Kind(LayerKind.Detail)
              .Upright(BattlemageLook.Flash(gold), ClericLightFx.Band.Over, false, 220f, hold + 40f, 0.3f * H, 1.1f * H, 0.3f * H, 1.1f * H, 0.45f, new Vector2(0f, h * 0.92f), 3)
              .Floor(h * 0.92f).Env(150f, 250f).Kind(LayerKind.Glow)
              .Upright(BattlemageLook.Glyph(ElementLightLook.SwirlIce, gold), ClericLightFx.Band.Over, false, 200f, hold + 60f, 0.2f * H, 0.85f * H, 0.2f * H, 0.85f * H, 0.97f, new Vector2(0f, h * 0.92f), 4)
              .Floor(h * 0.92f).Pop(220f).Env(0f, 120f).DissolveOut(260f)
              // release: the barrier flashes and cracks, crescent shards fly out from its surface
              .Upright(BattlemageLook.Flash(lunar), ClericLightFx.Band.Over, false, hold, hold + 220f, 0.6f * H, 2.2f * H, 0.6f * H, 2.2f * H, 0.8f, new Vector2(0f, 0.5f * h), 5)
              .Floor(0.5f * h);
            Material shard = BattlemageLook.Glyph(ElementLightLook.SwirlIce, lunar), crystal = BattlemageLook.Glyph(ElementLightLook.IceShard, lunar);
            for (int i = 0; i < 10; i++)
            {
                float deg = 10f + i * 16f + Random.Range(-6f, 6f);
                Vector2 dir = BattlemageLook.Dir(deg), from = new Vector2(dir.x * w * 0.42f, 0.35f * h + dir.y * h * 0.5f);
                fx.Upright(i % 3 == 0 ? crystal : shard, ClericLightFx.Band.Over, false, hold + 20f * (i % 3), hold + 460f, 0.3f * H, 0.18f * H, (i % 3 == 0 ? 0.5f : 0.3f) * H, 0.18f * H, 0.9f,
                        from, 4)
                  .Turn(deg - 90f + Random.Range(-30f, 30f)).Move(dir * 0.7f * r).Env(0f, 260f).Kind(i % 2 == 0 ? LayerKind.Main : LayerKind.Detail);
            }
        }

        /// <summary>A held monster: small violet lock ring at its feet and a gold crescent over its head for the stun, gone if it dies.</summary>
        static void Lock(Monster m, float t0, float hold, float dim, ClericLightLook.Pal lunar, ClericLightLook.Pal gold)
        {
            float H = BattlemageLook.H;
            Rect box = m.Box;
            Vector2 feet = m.Feet;
            float w = Mathf.Max(box.width * 1.6f, 0.9f * H);
            var fx = ClericLightFx.Create("BmPrisonLock", feet, null, hold + 200f, dim).OverAt(GameConfig.OrderBase(feet.y) + 12);
            fx.Ground(SkillLightMaterials.M(ClericLightLook.RuneRing, lunar, ClericLightLook.Role.Line), t0, hold, 0.4f * w, w, 0.85f, ClericLightFx.Squash, 40f, 7).Reveal(160f).Env(0f, 200f)
              .Upright(BattlemageLook.Glyph(ElementLightLook.SwirlIce, gold), ClericLightFx.Band.Over, false, t0 + 80f, hold, 0.1f * H, 0.38f * H, 0.1f * H, 0.38f * H, 0.95f,
                    new Vector2(0f, box.height + 0.3f * H), 2)
              .Floor(box.height + 0.3f * H).Pop(160f).Env(0f, 200f);
            for (float ms = t0 + 100f; ms < hold; ms += 100f)
                fx.At(ms, f => { if (f != null && (m == null || m.IsDying)) Object.Destroy(f.gameObject); });
        }
    }
}
