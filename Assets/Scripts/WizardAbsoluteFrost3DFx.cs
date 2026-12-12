using System;
using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 6 Absolute Frost / Băng Giới Tuyệt Đối, ALTERNATIVE "3D technique" version (10/12/2026; user brief: the RO3 METHOD, not its look:
    /// real 3D particles, custom crystal shader, ground decal on the terrain, post FX + camera, dynamic cold light). User intent unchanged:
    /// "nổ lên khối băng nhiều gai nhọn lên và số dam cũng nhảy nhiều". Design + numbers: ChatGPT
    /// docs/reference/vfx-hybrid-recipe/absolute-frost-3d-design-chatgpt.md; textures (ChatGPT atlases A / B) in Resources/<see cref="Folder"/>.
    /// The only Absolute Frost look since 10/12/2026 (user approved V7.3, sprite hybrid removed); not ready / over the crowd budget -> old RO3 WizardAbsoluteFrostFx.
    /// SkillTable unchanged: hit 1 (slow) / hit 2 (freeze) AtMs + radius come from the two Strike effects; the eruption PEAKS exactly on hit 2.
    /// Pieces (all under one ClericLightFx host: clock, crowd tier, map-change clear):
    ///  - AbsoluteFrost3DSpace: the ground frame (real 3D on 2.5D maps, tilted + squashed on the flat view);
    ///  - AbsoluteFrost3DGround: frost layer, snowflake magic circle, glowing cracks, shockwaves, cold light pool, conformed to the terrain;
    ///  - AbsoluteFrost3DCrystal x clusters: procedural 3D spike meshes (Fresnel, fake refraction, bloom emission, glint, dissolve);
    ///  - AbsoluteFrost3DParticles: mesh shards with gravity + ground collision + chip sub-emitter, noisy mist, cold air streaks, sparkles;
    ///  - AbsoluteFrost3DColdLight: cyan light on the monsters in range (+ real light burst in dark dungeons);
    ///  - camera: KickDown 1.2 px on hit 1, 4.5 px on hit 2 (no hit-stop, no trauma), AbsoluteFrost3DRadialBlur 100 ms on hit 2 (own cast only).
    /// LOD (design H): own cast High, party Medium, others Low; a global budget demotes casts when many are live (1 High, 3 Medium, 8 Low;
    /// beyond that the sprite hybrid). Weak mobile: own cast Medium. Unsupported shader: hybrid fallback (Ready false).
    /// </summary>
    public static class WizardAbsoluteFrost3DFx
    {
        public const string Folder = "Sprites/classes/wizard/fx/absolute-frost-3d/";
        static float H { get { return BattlemageLook.H; } }

        enum Tier { High, Medium, Low }
        struct Live { public float EndAt; public Tier Tier; }
        static readonly List<Live> Lives = new List<Live>(16);
        /// <summary>Shaders + painted textures present and supported on this device.</summary>
        public static bool Ready
        {
            get { return AbsoluteFrost3DCrystal.Ready && AbsoluteFrost3DGround.Ready && AbsoluteFrost3DParticles.Ready && HybridFxAssets.Has(Folder + "particle-atlas"); }
        }

        /// <summary>Plays the 3D version; false when it cannot (not ready / over the crowd budget): the caller plays the light RO3 WizardAbsoluteFrostFx instead.</summary>
        public static bool TryCast(SkillContext ctx)
        {
            if (!Ready) return false;
            SkillEffect hit1 = null, hit2 = null;
            foreach (SkillEffect e in ctx.Def.Effects) if (e.Kind == EffectKind.Strike) { if (hit1 == null) hit1 = e; else hit2 = e; }
            if (hit1 == null) return false;
            if (hit2 == null) hit2 = hit1;
            float dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            Tier tier;
            if (!Budget(ClericLightFx.TierOf(dim), out tier)) return false;
            float r = hit1.Radius * ctx.Units, t1 = hit1.AtMs, t2 = hit2.AtMs, end = t2 + 1800f;
            Lives.Add(new Live { EndAt = Time.time + end / 1000f, Tier = tier });

            WizardGauntletChargeFx.Play(ctx, BattlemageLook.Cryo, 0.6f, 12, true, BattlemageLook.Cryo, false);
            Vector2 feet = ctx.Feet;                                   // stays where it was cast (the caster may walk after the 700 ms lock)
            var fx = ClericLightFx.Create("BmAbsoluteFrost3D", feet, null, end, dim);
            Transform frame = AbsoluteFrost3DSpace.Create(fx.transform, feet, "Frame");
            bool own = fx.Own;
            AbsoluteFrost3DGround.Spawn(fx, frame, feet, r, t1, t2, end, own && tier == Tier.High);
            Material atlas = HybridFxAssets.Sheet(Folder + "particle-atlas", 0.3f);
            var parts = new AbsoluteFrost3DParticles(fx, frame, 0f, atlas, HybridFxAssets.Sheet(Folder + "particle-atlas", 0f)); // mist: no additive glow

            Gather(fx, parts, feet, r, t1, t2);
            Eruption(fx, frame, parts, feet, r, t2, end, tier, FreezeMs(ctx.Def));
            CameraFx(fx, ctx, feet, t1, t2, r, tier);
            AbsoluteFrost3DColdLight.LightMonsters(fx, feet, r, t1, t2, FreezeMs(ctx.Def));
            // one flash per damage number (SkillHitSplit, "số dam cũng nhảy nhiều"): glints on the hits
            WizardLightSkills.Pulses(fx, ctx.Def.Id, t1, HybridFxAssets.Cell(Folder + "particle-atlas", 4, AbsoluteFrost3DParticles.CellGlint, 0.6f), 0.18f * H, 0.34f * H, new Vector2(0f, 0.9f * H), 0.65f);
            WizardLightSkills.Pulses(fx, ctx.Def.Id, t2, HybridFxAssets.Cell(Folder + "particle-atlas", 4, AbsoluteFrost3DParticles.CellGlint, 0.6f), 0.2f * H, 0.38f * H, new Vector2(0f, 1.2f * H), 0.6f); // review r3: the 5 glints stacked white at +30..+50
            return true;
        }

        /// <summary>Crowd budget (design H): own / party / other wish a tier, demoted when too many casts of that tier are live.</summary>
        static bool Budget(FxTier wish, out Tier tier)
        {
            float now = Time.time;
            Lives.RemoveAll(l => l.EndAt < now);
            int high = 0, med = 0, low = 0;
            foreach (Live l in Lives) { if (l.Tier == Tier.High) high++; else if (l.Tier == Tier.Medium) med++; else low++; }
            tier = wish == FxTier.Own ? Tier.High : wish == FxTier.Near ? Tier.Medium : Tier.Low;
            if (tier == Tier.High && (WeakDevice || high >= 1)) tier = Tier.Medium;
            if (tier == Tier.Medium && med >= 3) tier = Tier.Low;
            return tier != Tier.Low || low < 8;
        }

        static bool WeakDevice { get { return Application.isMobilePlatform && SystemInfo.systemMemorySize < 3000; } }

        /// <summary>0 .. hit 1: cold motes converge, low mist swirls in, cold air sucked to the centre, then (hit 1 .. hit 2) to the spike points.</summary>
        static void Gather(ClericLightFx fx, AbsoluteFrost3DParticles p, Vector2 feet, float r, float t1, float t2)
        {
            float s = t1 / 500f;
            fx.At(180f * s, f => p.MistRing(r * 0.9f, 4, 0.6f, 1.1f, 0.3f));
            fx.At(330f * s, f => p.MistRing(r * 0.9f, 4, 0.6f, 1.0f, 0.25f));
            fx.At(420f * s, f => p.WindBurst(Vector2.zero, r, 6, true));
            fx.At(t1 + 20f, f => p.MistRing(r, 4, 0.8f, 1.1f, 0.3f));
            fx.At(t1 + 60f, f => p.WindBurst(Vector2.zero, r * 0.75f, 4, true));
            for (int k = 0; k < 3; k++) fx.At(40f + k * 45f * s, f => p.Sparkles(Vector3.zero, r * 0.5f, 4, 0.2f, 0.35f));
        }

        /// <summary>Hit 2: 7 / 5 / 3 clusters (design B) peaking exactly on t2, flash, shards, sparkles; then the collapse.</summary>
        static void Eruption(ClericLightFx fx, Transform frame, AbsoluteFrost3DParticles p, Vector2 feet, float r, float t2, float end, Tier tier, float freezeMs)
        {
            // RADIAL ERUPTION V5 (user 10/12 with a reference: "băng của bạn làm chưa tỏa ra nhiều từ 1 chỗ ở giữa ... chưa có độ trong suốt";
            // ChatGPT "Radial Glass Ice Eruption" in docs/reference/vfx-hybrid-recipe/absolute-frost-3d-ice-material-chatgpt.md): ONE burst from the
            // caster's feet: 12 core spikes (feet 0.10-0.40 H, 1.2-1.65 H long, 15-35 deg off vertical), 20 fanning (0.40-0.85 H, 0.85-1.45 H,
            // 40-60 deg), 10 low chips on the rim (1.65-2.05 H, 0.18-0.35 H, 55-75 deg); all lean straight out from the centre (+-12 deg); length by
            // side: behind 100 %, sides 80-95 %, in front 30-45 % (the caster stays visible); 35 % flat blades; width / length 0.22-0.26 (rim 0.25-0.35).
            // Draw groups (renderers sorted at their mean foot): core behind / in front of the caster, then 6 sectors for the fan + rim.
            // V6 (user "nhọn quá và chưa có độ trong giống trong hình tui chụp"; ChatGPT "Glass Shard Ice"): fewer, WIDE flat glass plates
            // (width / length 0.32-0.42, thickness 0.08-0.14 of the width, short wide tip) facing the camera; 8 core + 12 fan + 8 rim + 8 flat debris
            int nCore = tier == Tier.High ? 8 : tier == Tier.Medium ? 6 : 4, nFan = tier == Tier.High ? 12 : tier == Tier.Medium ? 8 : 5, nRim = tier == Tier.High ? 8 : tier == Tier.Medium ? 5 : 0,
                nDebris = tier == Tier.High ? 8 : tier == Tier.Medium ? 4 : 0;
            int sides = tier == Tier.Low ? 5 : 6;
            float refract = tier == Tier.High ? 0.03f : tier == Tier.Medium ? 0.015f : 0f;
            float collapse = t2 + 850f;                                                   // 1650 of the design
            var groups = new List<AbsoluteFrost3DSpikeMesh.Spike>[8];
            for (int g = 0; g < groups.Length; g++) groups[g] = new List<AbsoluteFrost3DSpikeMesh.Spike>(10);
            float lead0 = UnityEngine.Random.Range(150f, 165f);
            System.Action<int, float, float, float, float, float, float, float, float> ring = (count, r0, r1, l0, l1, lean0, lean1, wh0, wh1) =>
            {
                float a0 = UnityEngine.Random.value * 360f;
                for (int k = 0; k < count; k++)
                {
                    float deg = a0 + (k + UnityEngine.Random.Range(-0.3f, 0.3f)) * 360f / count, a = deg * Mathf.Deg2Rad;
                    Vector2 dir2 = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    float rr = Mathf.Lerp(r0, r1, Mathf.Sqrt(UnityEngine.Random.value)) * H;
                    float sy = dir2.y;                                                    // +1 behind (north), -1 in front (south)
                    float sideScale = sy > 0.35f ? 1f : sy > -0.35f ? UnityEngine.Random.Range(0.85f, 1f) : UnityEngine.Random.Range(0.45f, 0.65f);
                    float len = Mathf.Lerp(l0, l1, UnityEngine.Random.value) * H * sideScale * UnityEngine.Random.Range(0.85f, 1.15f);
                    float wh = Mathf.Lerp(wh0, wh1, UnityEngine.Random.value);
                    var sp = new AbsoluteFrost3DSpikeMesh.Spike
                    {
                        Foot = dir2 * rr,
                        Height = len,
                        Radius = wh * len * 0.5f + 0.3f,
                        LeanDeg = Mathf.Lerp(lean0, lean1, UnityEngine.Random.value),
                        LeanDirRad = a + UnityEngine.Random.Range(-12f, 12f) * Mathf.Deg2Rad,
                        Twist = UnityEngine.Random.value * Mathf.PI,
                        Sides = sides,
                        LeadMs = lead0 + rr / H * 6f + UnityEngine.Random.Range(0f, 12f),   // the centre leads a hair: the burst runs outward
                        ShatterEarly = len < 0.9f * H && UnityEngine.Random.value < 0.4f,
                        Bend = UnityEngine.Random.Range(0f, 0.42f),                          // 0-5 deg
                        Jagged = false,
                        Flat = UnityEngine.Random.Range(0.08f, 0.14f),                     // glass plate
                        ThinRad = Mathf.PI * 0.5f + UnityEngine.Random.Range(-35f, 35f) * Mathf.Deg2Rad,   // plates face the camera (south)
                    };
                    int g = rr < 0.42f * H ? (sp.Foot.y >= 0f ? 0 : 1) : 2 + Mathf.FloorToInt(Mathf.Repeat(deg, 360f) / 60f) % 6;
                    groups[g].Add(sp);
                }
            };
            ring(nCore, 0.10f, 0.35f, 1.10f, 1.45f, 18f, 32f, 0.32f, 0.42f);
            ring(nFan, 0.35f, 0.90f, 0.85f, 1.25f, 38f, 58f, 0.32f, 0.42f);
            if (nRim > 0) ring(nRim, 1.45f, 2.05f, 0.22f, 0.42f, 55f, 72f, 0.32f, 0.42f);
            if (nDebris > 0) ring(nDebris, 0.9f, 1.8f, 0.14f, 0.28f, 30f, 70f, 0.32f, 0.42f);
            var points = new List<Vector3>(8);
            bool painted = AbsoluteFrost3DPaintedCrystal.Ready;
            if (painted) PaintedCrystals(fx, feet, t2, collapse, tier, points);
            for (int g = 0; g < groups.Length && !painted; g++)   // V6 procedural glass meshes: fallback when the painted atlas is missing
            {
                if (groups[g].Count == 0) continue;
                Vector2 c = Vector2.zero;
                foreach (var sp in groups[g]) c += sp.Foot;
                c /= groups[g].Count;
                if (g == 0) c.y = Mathf.Max(c.y, 0.5f); else if (g == 1) c.y = Mathf.Min(c.y, -0.5f);   // core halves sort behind / in front of the caster
                for (int k = 0; k < groups[g].Count; k++) { var sp = groups[g][k]; sp.Foot -= c; groups[g][k] = sp; }
                float stagger = g * 25f;
                AbsoluteFrost3DCrystal.Spawn(fx, frame, feet, c, groups[g], t2, collapse, collapse + 300f, collapse + 120f + stagger, end - 330f + stagger * 0.5f, refract);
                points.Add(new Vector3(c.x, c.y, 0f));
            }

            // eruption flash (painted impact cell) on the peak, a cold air burst outward, shards, sparkles
            Material flash = HybridFxAssets.Cell(Folder + "particle-atlas", 4, AbsoluteFrost3DParticles.CellImpact, 0.45f);
            if (flash != null)
                fx.Upright(flash, ClericLightFx.Band.Over, false, t2 - 10f, t2 + 85f, 0.35f * H, 0.45f * H, 0.35f * H, 0.45f * H, 0.85f, new Vector2(0f, 0.3f * H), 2).Env(10f, 60f); // V7: impact star 0.35-0.45 H, ~95 ms
            Material pool = HybridFxAssets.Cell(Folder + "particle-atlas", 4, AbsoluteFrost3DParticles.CellGlow, 0.6f);
            if (pool != null)                                                    // V7: cold light gathering at the centre from 650 ms (0.6 H)
                fx.Ground(pool, t2 - 150f, t2 + 450f, 0.6f * H, 1.3f * H, 0.7f * AbsoluteFrost3DPaintedCrystal.Polish(0.85f), ClericLightFx.Squash, 0f, 7).Env(100f, 300f);
            int shards = tier == Tier.High ? 16 : tier == Tier.Medium ? 10 : 6;   // V7: 12-16 fragments (was 48)
            fx.At(t2, f =>
            {
                // review r2: 1/4 big shards 0.18-0.28 H, 3/4 small 0.05-0.13 H, 4-7 H/s (they did not read on the 2D maps)
                for (int i = 0; i < points.Count; i++)
                {
                    int n = shards / points.Count + 1;
                    p.BurstShards(points[i] + new Vector3(0f, 0f, -0.5f * H), Vector2.zero, Mathf.Max(1, n / 4), 0.18f, 0.28f, 4f, 7f, 0.55f, 0.85f);
                    p.BurstShards(points[i] + new Vector3(0f, 0f, -0.5f * H), Vector2.zero, n - n / 4, 0.05f, 0.13f, 4f, 7f, 0.5f, 0.8f);
                }
                p.WindBurst(Vector2.zero, r, tier == Tier.High ? 12 : 6, false);
            });
            for (int k = 0; k < 4; k++)
                fx.At(t2 + k * 250f, f => { foreach (Vector3 pt in points) p.Sparkles(pt, 0.6f * H, 1, 0.15f, 0.35f); });
            fx.At(t2 + 60f, f => p.MistRing(r * 0.95f, 3, 0.8f, 1.1f, 0.14f));
            fx.At(t2 + 500f, f => p.MistRing(r * 0.95f, 3, 0.8f, 1.1f, 0.1f));
            // collapse: early-break spikes shatter into small shards
            fx.At(collapse + 40f, f =>
            {
                foreach (Vector3 pt in points) p.BurstShards(pt + new Vector3(0f, 0f, -0.6f * H), Vector2.zero, tier == Tier.High ? 3 : 2, 0.04f, 0.12f, 0.8f, 2f, 0.35f, 0.5f);
            });
        }

        /// <summary>
        /// V7 "Painted Crystal Volume" (ChatGPT approach review, docs/reference/vfx-hybrid-recipe/absolute-frost-3d-approach-review-chatgpt.md):
        /// 9 painted crystals (atlas crystals.png) on foot quads, every root within 0.18 H of the centre: 3 core 1.5-1.9 H (8-25 deg), 4 side
        /// 1.2-1.6 H (35-55 deg out to the left / right), 2 front 0.65-0.9 H (45-65 deg, in front of the caster); core from 700, the others from
        /// 730-760, all full exactly on hit 2; 30 % turned 15-25 deg (narrower, mirrored); each sorted at its own foot; break 1650-1950.
        /// </summary>
        const float PaintedSizeMul = 0.7f, PaintedSpreadMul = 0.8f; // V7.4 (user on V7.3: "băng đang bị to quá rồi"): crystals x0.7 long, roots x0.8 closer

        static void PaintedCrystals(ClericLightFx fx, Vector2 feet, float t2, float collapse, Tier tier, List<Vector3> points)
        {
            int nCore = 3, nSide = tier == Tier.Low ? 2 : 4, nFront = tier == Tier.Low ? 0 : 2;
            int cell = UnityEngine.Random.Range(0, 4);
            System.Action<float, float, float, float, float, float, float, float, float> one = (len, leanDeg, fx0, fy, wRatio, start, dis, core, sortBias) =>
            {
                len *= 1.25f * PaintedSizeMul; wRatio *= 1.05f; // PaintedSizeMul: user 10/12 on V7.3 "băng đang bị to quá rồi"   // V7.3 (user: "cho dài và nhọn hơn xíu"): +25 % long; the repainted crystals.png is itself ~15 % slimmer, sharper
                bool turned = UnityEngine.Random.value < 0.3f;
                float w = len * wRatio * (turned ? Mathf.Cos(UnityEngine.Random.Range(15f, 25f) * Mathf.Deg2Rad) : 1f);
                Vector2 foot = feet + new Vector2(fx0, fy + sortBias);
                AbsoluteFrost3DPaintedCrystal.Spawn(fx, foot, cell++, turned || UnityEngine.Random.value < 0.4f, w, len, leanDeg, start, t2, dis, dis + 300f, core);
                points.Add(new Vector3(fx0 + Mathf.Sin(leanDeg * Mathf.Deg2Rad) * len * 0.5f, fy, 0f));
            };
            // V7.2 (user on V7: "ok đẹp rồi nhưng mà băng nhỏ quá"): x1.4-1.6 of V7.1, roots spread to fill the area: 3 behind 2.8-3.2 H at
            // 0.5-0.75 H, 4 sides 2.3-2.7 H at 0.8-1.1 H, 2 front 1.2-1.5 H at 0.6-0.8 H. (V7.1, ChatGPT review of the V7 capture: 5.5/10, hidden
            // behind the hero + wings: bigger and OUT of the silhouette.)
            // Ground offsets from the centre (flat view: north / south x Squash): 3 behind 2.0-2.3 H at 0.35-0.50 H, 4 sides 1.6-1.9 H at
            // 0.45-0.65 H, 2 front 0.8-1.1 H at 0.40-0.55 H (sorted over the caster)
            float sq = ClericLightFx.Deep ? 1f : ClericLightFx.Squash;
            for (int k = 0; k < nCore; k++)                                         // behind the caster
            {
                float ang = (90f + (k - 1) * 40f + UnityEngine.Random.Range(-8f, 8f)) * Mathf.Deg2Rad, d = UnityEngine.Random.Range(0.5f, 0.75f) * H * PaintedSpreadMul;
                float side = Mathf.Abs(Mathf.Cos(ang)) < 0.2f ? (UnityEngine.Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(Mathf.Cos(ang));
                one(UnityEngine.Random.Range(2.8f, 3.2f) * H, side * UnityEngine.Random.Range(10f, 25f), Mathf.Cos(ang) * d, Mathf.Sin(ang) * d * sq,
                    UnityEngine.Random.Range(0.62f, 0.72f), t2 - 100f, collapse + UnityEngine.Random.Range(60f, 220f), 1f, 0f);
            }
            for (int k = 0; k < nSide; k++)
            {
                float side = k % 2 == 0 ? -1f : 1f, ang = (side < 0f ? 180f : 0f) + side * (k < 2 ? 18f : -12f) + UnityEngine.Random.Range(-8f, 8f);
                float a = ang * Mathf.Deg2Rad, d = UnityEngine.Random.Range(0.8f, 1.1f) * H * PaintedSpreadMul;
                one(UnityEngine.Random.Range(2.3f, 2.7f) * H, side * UnityEngine.Random.Range(30f, 50f), Mathf.Cos(a) * d, Mathf.Sin(a) * d * sq,
                    UnityEngine.Random.Range(0.62f, 0.72f), t2 - UnityEngine.Random.Range(40f, 70f), collapse + UnityEngine.Random.Range(0f, 200f), 0.4f, 0f);
            }
            for (int k = 0; k < nFront; k++)                                        // low, in front of the caster: the face stays visible
            {
                float side = k % 2 == 0 ? -1f : 1f, a = (270f + side * UnityEngine.Random.Range(35f, 55f)) * Mathf.Deg2Rad, d = UnityEngine.Random.Range(0.6f, 0.8f) * H * PaintedSpreadMul;
                one(UnityEngine.Random.Range(1.2f, 1.5f) * H, side * UnityEngine.Random.Range(40f, 55f), Mathf.Cos(a) * d, Mathf.Sin(a) * d * sq,
                    UnityEngine.Random.Range(0.7f, 0.8f), t2 - UnityEngine.Random.Range(40f, 70f), collapse + UnityEngine.Random.Range(0f, 150f), 0.2f, 0f);
            }
        }

        /// <summary>Camera (design G): kicks on the two hits only, radial blur on hit 2; local player's own cast only (rule 12).</summary>
        static void CameraFx(ClericLightFx fx, SkillContext ctx, Vector2 feet, float t1, float t2, float r, Tier tier)
        {
            if (!ctx.Body.IsLocal) return;
            fx.At(t1, f => CameraFollow.KickDown(1.2f, 65f));
            fx.At(t2, f => CameraFollow.KickDown(tier == Tier.Low ? 2.2f : 4.5f, 115f));
            if (tier == Tier.High)
                fx.At(t2, f => AbsoluteFrost3DRadialBlur.Pulse(ClericLightFx.Deep ? new Vector3(feet.x, feet.y, 0f) + View25D.Tilt * new Vector3(0f, 0.5f * H, 0f)
                                                                                  : new Vector3(feet.x, feet.y + 0.5f * H, 0f), 2.8f * H, 0.012f, 65f)); // review r2: 0.035 / 100 ms blurred the peak
        }

        static float FreezeMs(SkillDef def)
        {
            foreach (SkillEffect e in def.Effects) if (e.Kind == EffectKind.Strike && e.Status.Kind == StatusKind.Freeze) return e.Status.Ms;
            return 1500f;
        }
    }
}
