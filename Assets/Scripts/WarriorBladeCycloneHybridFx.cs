using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Picture of the Warrior's BLADE CYCLONE V2 "Astral Blade Vortex" (user 11/12/2026: "cây kiếm bay xung quanh và rộng dần ra, nhớ làm cả dư ảnh",
    /// then "làm skill mới giống chatgpt đề xuất"; design ChatGPT Tan Pham "Thiết kế Blade Cyclone V2", text docs/reference/vfx-hybrid-recipe/
    /// blade-cyclone-redesign-chatgpt.md, storyboard blade-cyclone-concept/storyboard-chatgpt-1.png). Hybrid VFX = Sprite + Trail + Particle:
    ///  - the hero's own greatsword flies a widening spiral round him with 2-6 champagne afterimages (WarriorBladeCycloneVortex / Orbit / GhostArt);
    ///  - two PAINTED blade trails on the same flight (bc-trail-heavy at the blade's middle 0.22 H / 180 ms, bc-trail-edge at the tip 0.07 H / 110 ms),
    ///    sorted round the hero (far half behind him);
    ///  - 3 painted wind ribbons at 0.45 / 0.68 / 0.97 R (bc-trail-wind, ~90 degrees, 15 % slower than the blade) fill the hit area: the sword is the
    ///    source, the sword-qi over the whole circle is what hits (ChatGPT 13: the hitbox stays a full disc);
    ///  - a thin champagne ground ring exactly on R from the launch; sword-light shards off the blade; painted metal sparks on every monster hit;
    ///  - hit 17: ring pulse + shock 0.45 -> 1 R; finisher "Cyclone Break": painted 360-degree slash on R (bc-trail-final), shock 0.45 -> 1.12 R in
    ///    180 ms, small flash on the hero, 20 shards burst out, dust; the blade then spirals home.
    /// Hit times, radius and phases come from BladeCycloneUltimate / LegacySkillNumbers (never typed here). Camera stays in BladeCycloneUltimate.
    /// Falls back to WarriorCycloneLightFx when the painted strips are missing.
    /// </summary>
    public static class WarriorBladeCycloneHybridFx
    {
        public const string Dir = "Sprites/classes/warrior/fx/blade-cyclone/";
        public const string Heavy = Dir + "bc-trail-heavy", Edge = Dir + "bc-trail-edge", Wind = Dir + "bc-trail-wind", Final = Dir + "bc-trail-final", Shards = Dir + "bc-shards";
        static float H { get { return WarriorLightLook.H; } }
        static readonly Vector2[] Facing = { new Vector2(0f, -1f), new Vector2(0f, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f) }; // HeroController order

        public static bool Ready { get { return HybridFxAssets.Ready && WarriorLightLook.Ready && HybridFxAssets.Has(Heavy) && HybridFxAssets.Has(Edge) && HybridFxAssets.Has(Final); } }

        /// <summary>`launchMs` = the blade leaves the hands (cast lock end), `waveAt` = the real hit times (last = finisher).</summary>
        public static void Build(HeroController hero, float r, float[] waveAt, float castMs, float launchMs, float totalMs)
        {
            if (hero == null) return;
            int n = waveAt.Length;
            float fin = n > 0 ? waveAt[n - 1] : totalMs - 500f, penult = n > 1 ? waveAt[n - 2] : fin - 150f;
            var orbit = new WarriorBladeCycloneOrbit(launchMs, fin, r, WarriorLightSkills.AngleOf(Facing[Mathf.Clamp(hero.Facing, 0, 3)]) + 90f);
            ClericLightLook.Pal p = WarriorLightLook.Blade;
            var fx = ClericLightFx.Create("BladeCycloneV2", hero.Position, hero, totalMs + 400f, ClericLightFx.DimFor(hero, null));

            // cast 0 - launch: energy runs up the blade, one opening slash round him (ChatGPT 5: 150-450 ms)
            WarriorGrandFx.Charge(fx, 60f, castMs, new Vector2(0f, 12f), 0.9f * H, p);
            float face = orbit.StartDeg;
            WarriorLightSkills.Slash(fx, ArcRibbonFx.Arc(new Vector2(0f, 5f), r * 0.45f, ClericLightFx.Squash, face + 120f, face - 160f), launchMs - 110f, 110f, 160f, 0.28f * H, p, 0.8f, RibbonSort.Split, 0, hero, 5f);

            // the gameplay circle: thin champagne rim exactly on R from the launch to the finisher (ChatGPT 13)
            // review r1 P1.1: it read as a white buff aura on snow / sand at 0.08 / 0.5 -> body 0.03, rim 0.24 and 1/5 of the sector's glow
            Ring(fx, p, launchMs - 40f, 90f, fin + 300f - (launchMs - 40f), 280f, r, 0.02f, 0.21f, 0.2f, 2); /* r4 P1.3 */

            Material shardMat = HybridFxAssets.Has(Shards) ? HybridFxAssets.Sheet(Shards, 0.55f) : null;
            HybridFxEmitter shards = shardMat != null ? new HybridFxEmitter(fx, "BcShards", shardMat, 4, 0, 8, HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 0f, 1.5f, false, 4, 160) : null;
            Material sparkMat = shardMat != null ? HybridFxAssets.Sheet(Shards, 0.32f) : null;                        // review r1 P2: hit sparks -25 % glow
            HybridFxEmitter sparks = sparkMat != null ? new HybridFxEmitter(fx, "BcSparks", sparkMat, 4, 8, 8, HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 0f, 2f, false, 6, 96) : null;
            WarriorBladeCycloneVortex vortex = WarriorBladeCycloneVortex.Start(fx, hero, orbit, shards);

            // painted blade trails on the exact flight (heavy at the blade's middle, sharp edge at the tip), and 3 wind ribbons over the area
            float up = WarriorBladeCycloneVortex.HeightAt(launchMs), tFrom = launchMs, tTo = orbit.HomeMs - 40f;
            // widths: ChatGPT 0.18-0.26 H / 0.035-0.06 H of PAINT; the painted strips fill ~60 % / ~40 % of their height, so the quads are wider
            Trail(fx, hero, Heavy, orbit, tFrom, tTo, 0f, 0f, 175f, 0.28f * H, 0.76f, up, -2); /* r4 P1.2: 175 ms */ /* r3 P1.2: alpha 0.78 */     // r1 P1.2 / r2 P1.1: 0.28 H, alpha 0.7; 200 ms = ~95 deg at the slowed spin (user 11/12), under the ghosts
            Trail(fx, hero, Edge, orbit, tFrom, tTo, vortex != null ? vortex.TipAlong : 0f, vortex != null ? vortex.TipOut : 0f, 160f, 0.14f * H, 0.95f, up, 0);
            if (HybridFxAssets.Has(Wind))
            {
                float[] at = { 0.45f, 0.68f, 0.97f }, alpha = { 0.4f, 0.32f, 0.25f };   // review r1 P1.3: alphas 0.40 / 0.32 / 0.25, height wobble +-0.12 H
                for (int k = 0; k < 3; k++)
                {
                    float rk = at[k] * r, from = orbit.LaunchMs + 150f + 80f * k, off = k * 120f + 40f, baseUp = (0.25f + 0.1f * k) * H;
                    ArcRibbonFx.PathFn path = u =>
                    {
                        float t = Mathf.Lerp(from, fin, u), a = (orbit.StartDeg + (orbit.AngleAt(t) - orbit.StartDeg) * 0.85f + off) * Mathf.Deg2Rad;
                        return ArcRibbonFx.P(new Vector2(Mathf.Cos(a) * rk, Mathf.Sin(a) * rk), ClericLightFx.Squash, baseUp + 0.12f * H * Mathf.Sin(a * 2f + k));
                    };
                    ArcRibbonFx w = ArcRibbonFx.Add(fx, path, from, fin - from, 260f, (0.26f + 0.05f * k) * H, p, alpha[k], RibbonSort.Split, -1, hero, baseUp,
                        HybridFxAssets.Sheet(Wind, 0.35f));
                    if (w != null) w.Linear().Painted();
                }
            }

            for (int i = 0; i < n; i++)
            {
                float t = waveAt[i];
                bool last = i == n - 1, pen = i == n - 2;
                if (!last) fx.At(t, f => HitSparks(f, sparks, r, pen ? 4 : 2, p));
                if (pen)
                {
                    Ring(fx, p, t - 20f, 1f, 240f, 190f, r, 0.05f, 0.57f, 0.52f, 3); /* r4 P2.1 +14 % */                                       // ring pulse (r1 P1.1: dimmer ring)
                    WarriorGrandFx.Shock(fx, t, 280f, Vector2.zero, r * 0.45f, r, p, 0.6f, 6);
                }
            }
            Finisher(fx, hero, orbit, sparks, shards, fin, r, p);
            // the blade lifts off the hand by itself (no throw pose, user 11/12) and lands back in it: a small grip flash at both moments
            WarriorGrandFx.Impact(fx, launchMs - 60f, new Vector2(0f, 0.45f * H), 0.55f * H, p, 4, ClericLightFx.Band.Front);
            WarriorGrandFx.Impact(fx, orbit.HomeMs - 20f, new Vector2(0f, 0.45f * H), 0.5f * H, p, 3, ClericLightFx.Band.Front);
        }

        static readonly System.Collections.Generic.Dictionary<string, Material> Rings = new System.Collections.Generic.Dictionary<string, Material>();

        /// <summary>The thin gameplay circle on R: the Warrior RoSoftSector full ring with a thin rim (0.03) and its additive glow scaled by `glow`
        /// (the stock sector's 1.1 x glow turned it into a white aura on sand). Fallback: the stock sector.</summary>
        static void Ring(ClericLightFx fx, ClericLightLook.Pal p, float t, float sweepMs, float life, float outMs, float r, float bodyA, float rimA, float glow, int order)
        {
            string key = bodyA.ToString("0.00") + "|" + rimA.ToString("0.00") + "|" + glow.ToString("0.00");
            Material m;
            if (!Rings.TryGetValue(key, out m) || m == null)
            {
                Material src = WarriorLightLook.Sector(p, 360f, bodyA, rimA, 0.3f, 0.03f);
                if (src == null) { WarriorGrandFx.Sector(fx, t, sweepMs, life, outMs, Vector2.zero, 90f, 360f, r, p, bodyA, rimA, false, 0.3f, order); return; }
                m = new Material(src) { name = src.name + "|bc" };
                Color g = src.GetColor("_EmissionColor");
                m.SetColor("_EmissionColor", new Color(g.r * glow, g.g * glow, g.b * glow, 1f));
                m.SetColor("_OuterColor", ClericLightLook.A(p.Rim, Mathf.Clamp01(rimA * 1.6f)));   // the stock dark outer edge is opaque: a thick gold ellipse on sand (r4 P1.3)
                m.SetFloat("_CoreWhite", 0.55f * glow);                                             // and its white core line (0.55) glowed on sand
                m.SetFloat("_Streaks", 0f);
                Rings[key] = m;
            }
            float d = 2f * r / WarriorLightLook.SectorRim;
            fx.Ground(m, t, t + life, d * 0.97f, d, 1f, 1f, 0f, order).Aim(90f, ClericLightFx.Squash).Reveal(Mathf.Max(1f, sweepMs)).Env(0f, outMs);
        }

        /// <summary>One painted ribbon riding the blade flight: `along` / `outUnits` (units along the ring / outward) move it from the blade centre to the tip.</summary>
        static void Trail(ClericLightFx fx, HeroController hero, string strip, WarriorBladeCycloneOrbit orbit, float from, float to, float along, float outUnits,
            float tailMs, float width, float alpha, float up, int order)
        {
            ArcRibbonFx.PathFn path = u =>
            {
                float t = Mathf.Lerp(from, to, u), rad = orbit.RadiusAt(t);
                float ahead = rad > 4f ? Mathf.Min(40f, along / rad * Mathf.Rad2Deg) : 0f;   // the tip leads the centre along the ring
                float a = (orbit.AngleAt(t) - ahead) * Mathf.Deg2Rad;
                rad += rad > 4f ? outUnits : 0f;
                return ArcRibbonFx.P(new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad), ClericLightFx.Squash, WarriorBladeCycloneVortex.HeightAt(t));
            };
            ArcRibbonFx rib = ArcRibbonFx.Add(fx, path, from, to - from, tailMs, width, WarriorLightLook.Blade, alpha, RibbonSort.Split, order, hero, up, HybridFxAssets.Sheet(strip, 0.5f));
            if (rib != null) rib.Linear().Painted();
        }

        /// <summary>Painted metal sparks on every monster inside the circle at a real hit (2-4 each), light sparkles when the atlas is missing.</summary>
        static void HitSparks(ClericLightFx f, HybridFxEmitter sparks, float r, int per, ClericLightLook.Pal p)
        {
            Vector2 c = f.Anchor;
            int shown = 0;
            foreach (Monster m in Monster.All)
            {
                if (m == null || m.IsDying || (m.Feet - c).sqrMagnitude > r * r) continue;
                if (++shown > 8) break;                                                  // a crowd: 8 monsters spark, the rest are covered by them
                Vector2 at = m.Feet + new Vector2(Random.Range(-4f, 4f), 0f);
                if (sparks != null) sparks.Burst(per, at, new Vector2(0f, 0.45f * H), Random.Range(0f, 360f), 180f, 0.6f * H, 1.6f * H, 0.13f * H, 0.24f * H, Color.white, 0.1f, 0.18f, 200f);
                else MechanicLightBursts.Sparks(f, at + new Vector2(0f, 0.45f * H), 3, 130f, 90f, 360f, p.Light, 0.2f, 1.5f);
            }
        }

        /// <summary>Cyclone Break (ChatGPT 6): painted 360-degree slash on R, shock 0.45 -> 1.12 R, small flash, 16-24 shards burst out, dust.</summary>
        static void Finisher(ClericLightFx fx, HeroController hero, WarriorBladeCycloneOrbit orbit, HybridFxEmitter sparks, HybridFxEmitter shards, float fin, float r, ClericLightLook.Pal p)
        {
            float up = 0.35f * H;
            ArcRibbonFx.PathFn ring = u =>
            {
                float a = (orbit.AngleAt(fin) - 360f * u) * Mathf.Deg2Rad;   // read late: the start angle is set at the throw
                return ArcRibbonFx.P(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r), ClericLightFx.Squash, up);
            };
            // review r1 P1.5: wider (0.42 H) and short: full at 2250-2310, mostly gone by 2450 (was sweep 160 / tail 250, still loud at 2450)
            ArcRibbonFx slash = ArcRibbonFx.Add(fx, ring, fin - 50f, 110f, 150f, 0.42f * H, p, 0.95f, RibbonSort.Split, 2, hero, up, HybridFxAssets.Sheet(Final, 0.6f));
            if (slash != null) slash.Linear().Painted();
            WarriorGrandFx.Shock(fx, fin, 180f, Vector2.zero, r * 0.45f, r * 1.12f, p, 0.7f, 7);
            WarriorGrandFx.Impact(fx, fin, new Vector2(0f, 0.45f * H), 0.8f * H, p, 0, ClericLightFx.Band.Behind);
            fx.At(fin, f =>
            {
                if (shards != null)
                    for (int k = 0; k < f.Count(28); k++)                                                  // r1 P1.5: 20 -> 28
                    {
                        float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                        Vector2 g = ClericLightFx.GroundRing(a, r * Random.Range(0.5f, 1f));
                        Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        shards.Emit(HybridFxAssets.Point(f.Anchor + g, new Vector2(0f, Random.Range(0.2f, 0.7f) * H)), HybridFxAssets.Vel(dir * Random.Range(1.2f, 2.4f) * H + Vector2.up * Random.Range(0.5f, 1.4f) * H),
                            Random.Range(0.15f, 0.35f) * H, Color.white, Random.Range(0.25f, 0.45f), Random.Range(0f, 360f), Random.Range(-260f, 260f));
                    }
                UltimateFx.Dust(f.Anchor, f.Own ? 10 : 3, r * 0.75f);
            });
        }
    }
}
