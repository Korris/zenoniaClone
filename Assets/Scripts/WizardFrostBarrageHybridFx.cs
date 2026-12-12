using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 3 Frost Barrage / Liên Quyền Băng Vũ, HYBRID look v5 "Glacial Storm" (user 11/12: "sửa lại skill frost barrage theo hướng absolute
    /// frost hiện tại, mây nhìn lỏ quá, vẽ cái mây đẹp đẹp tí và tia băng cũng vậy"; design + numbers: ChatGPT Tan Pham "Thiết kế lại Frost Barrage",
    /// docs/reference/vfx-hybrid-recipe/frost-barrage-v5-glacial-storm-chatgpt.md). Same picture language as the approved Absolute Frost 3D V7.3:
    /// painted see-through ice (alpha from the painted colour, broad white facet, inner cyan light), cold light, soft frost on the ground.
    ///  - a VOLUMETRIC painted storm cloud 2.3 H above the area centre (WizardFrostBarrageCloudFx), belly lighting up before each release;
    ///  - per hit T (SkillTable Strike: AtMs + i x IntervalMs, never typed here): a painted glass "Glacial Lance" leaves the cloud at T - 240
    ///    (finisher T - 300), lands exactly on T (WizardFrostShardFall); impact = flash, ice ring, painted shatter, glass debris, 2-3 Absolute
    ///    Frost painted crystals popping up and breaking, cold mist, frost decal + cold light pool (WizardFrostBarrageImpactFx);
    ///  - hit 6 = the finisher at the centre (WizardFrostBarrageFinisherFx): a crown of 5-7 painted crystals, two rings, the big frost decal;
    ///  - the gameplay area: soft blue frost light over the radius (Absolute Frost ground atlas) + a thin cyan rim; monsters in range lit cyan
    ///    (AbsoluteFrost3DColdLight);
    ///  - own DOWNWARD camera kick only (1.5-2 px / 70 ms, finisher 4.5 px / 140 ms), NO hit-stop.
    /// Fallback: WizardFrostBarrageFx (RO3 masks) when the base textures are missing.
    /// </summary>
    public static class WizardFrostBarrageHybridFx
    {
        const string Dir = "Sprites/classes/wizard/fx/hybrid/";
        // v5 textures (ChatGPT) and their v3 fallbacks; layouts / pivots in the files that use them
        public const string CloudV5 = Dir + "frost-cloud-v5", LanceV5 = Dir + "frost-lance-v5", ShatterV5 = Dir + "frost-shatter-v5";
        public const string CloudTex = Dir + "frost-cloud", DecalTex = Dir + "frost-decal-2", BurstTex = Dir + "frost-burst", ShardTex = Dir + "frost-shard";
        public const string AfDir = WizardAbsoluteFrost3DFx.Folder;               // the approved Absolute Frost 3D atlases, reused
        public static readonly float[] Intensity = { 1f, 1.05f, 0.95f, 1.1f, 1.15f, 1.6f };
        // V3 "Heavy Ice Rain" (user 11/12: "cho mây cao lên tí và rơi nhiều tia băng xuống với mức độ nhiều và nhanh hơn và khi rơi xuống giựt màn hình
        // tí cho có lực"; numbers: ChatGPT same chat, docs/reference/vfx-hybrid-recipe/frost-barrage-v5-glacial-storm-chatgpt.md "V3"): real hits kick
        // 2.8-3.2 px / 85 ms (ChatGPT 2.5, user wants more weight), finisher 6 px / 150 ms (WizardFrostBarrageFinisherFx); cloud 3.0 H up (was 2.3);
        // main lance falls 200 ms, finisher 260 ms (were 240 / 300); 29 visual-only lances (WizardFrostBarrageRainFx) round the 6 real ones.
        static readonly float[] KickPx = { 2.8f, 3f, 2.8f, 3.1f, 3.2f };
        public const float FallMs = 200f, FinisherFallMs = 260f, CloudUpH = 3f, KickMs = 85f;
        static float H { get { return BattlemageLook.H; } }
        static readonly Dictionary<string, bool> Present = new Dictionary<string, bool>();

        /// <summary>The painted texture exists in Resources (cached; no error log for a missing optional file).</summary>
        public static bool Has(string path)
        {
            bool b;
            if (!Present.TryGetValue(path, out b)) Present[path] = b = HybridFxAssets.Ready && Resources.Load<Texture2D>(path) != null;
            return b;
        }

        /// <summary>The Absolute Frost painted pieces this look borrows (crystal quads + its particle / ground atlases).</summary>
        public static bool AfReady { get { return AbsoluteFrost3DPaintedCrystal.Ready && Has(AfDir + "particle-atlas") && Has(AfDir + "ground-atlas"); } }

        /// <summary>The base textures of this look are in the build (each v5 one may still be missing: it falls back to v3).</summary>
        public static bool Ready
        {
            get
            {
                return BattlemageHybridArt.Ready && BattlemageHybridArt.ComboReady && (Has(CloudV5) || Has(CloudTex)) && (Has(LanceV5) || Has(ShardTex))
                       && (Has(ShatterV5) || Has(BurstTex)) && Has(DecalTex);
            }
        }

        public static void Cast(SkillContext ctx)
        {
            SkillEffect strike = WizardLightSkills.Effect(ctx.Def, EffectKind.Strike);
            if (strike == null) return;
            float r = strike.Radius * ctx.Units, first = strike.AtMs, step = Mathf.Max(1, strike.IntervalMs), tile = ctx.Units;
            int hits = Mathf.Max(1, strike.Hits);
            float last = first + (hits - 1) * step;
            Vector2 centre = ctx.Ground ?? (ctx.Feet + ctx.Dir * strike.Range * ctx.Units);
            WizardGauntletChargeFx.Play(ctx, BattlemageLook.Cryo, 0.5f, 12, true, BattlemageLook.Cryo, false);
            var fx = ClericLightFx.Create("BmFrostBarrageHybrid", centre, null, last + 1500f, ClericLightFx.DimFor(ctx.Body.Hero, null));
            Area(fx, r, first, last);
            var kit = new WizardFrostBarrageImpactFx.Kit(fx);
            float cloudSy;
            Vector2 eye = new Vector2(0f, CloudEyeUp(centre, CloudWidth(r), out cloudSy));
            var releases = new float[hits];
            for (int i = 0; i < hits; i++) releases[i] = first + i * step - (i == hits - 1 && hits > 1 ? FinisherFallMs : FallMs);
            float cloudW = CloudWidth(r);
            // review r1 P1.2: the cloud stays while the finisher falls (its lance lands at release + FinisherFallMs)
            WizardFrostBarrageCloudFx.Play(fx, eye, Mathf.Max(0f, releases[0] - 350f), releases[hits - 1] + FinisherFallMs, releases, cloudW, cloudSy);
            if (AfReady) AbsoluteFrost3DColdLight.LightMonsters(fx, centre, r, first, last, 300f);
            bool local = ctx.Body.IsLocal;
            WizardFrostBarrageRainFx.Play(fx, kit, centre, eye, cloudW, r, first, step, hits, ctx.Seed, local);
            for (int i = 0; i < hits; i++)
            {
                float t = first + i * step;
                bool fin = i == hits - 1 && hits > 1;
                float k = Intensity[Mathf.Min(i, Intensity.Length - 1)];
                Vector2 off = fin ? Vector2.zero : Spot(ctx.Seed + 17, i, r), at = centre + off;
                Vector2 sky = FromCloud(eye, off, fin ? 14f : 16f + 12f * Hash(ctx.Seed, i), cloudW);
                float fall = fin ? FinisherFallMs : FallMs, len = (fin ? 1.9f : 1.2f + 0.1f * Hash(ctx.Seed + 5, i)) * H, trail = (fin ? 0.5f : 0.32f) * H;
                int variant = fin ? 3 : i % 3;
                fx.At(t - fall, f => WizardFrostShardFall.Launch(f, at, sky, fall, len, 1f, trail, fin ? 0.11f : 0.08f, variant, fin ? 0.15f : 0.12f));
                if (fin) WizardFrostBarrageFinisherFx.Play(fx, kit, centre, t, r, local);
                else WizardFrostBarrageImpactFx.Hit(fx, kit, centre, off, t, k, local, KickPx[Mathf.Min(i, KickPx.Length - 1)], KickMs);
            }
        }

        /// <summary>Cloud centre height over the zone centre: 3.0 H (V3), lowered in 0.1 H steps (not under 2.3 H) while the cloud's top (~0.33 x
        /// its width above its centre) would sit closer than 40 px (720p) to the top of the screen (ChatGPT V3: clamp so the cloud is never cut).</summary>
        /// Review V3 P1.1: squash the cloud body first (scale Y down to 0.85) and keep it >= 2.6 H; only then go down to 2.3 H. `sy` = body scale Y.
        static float CloudEyeUp(Vector2 centre, float cloudW, out float sy)
        {
            sy = 1f;
            Camera cam = Camera.main;
            if (cam == null) return CloudUpH * H;
            float limit = Screen.height * (1f - 40f / 720f);
            for (int step = 0; step <= 7; step++)                                   // 3.0 .. 2.3 H
            {
                float up = (CloudUpH - 0.1f * step) * H;
                for (int j = 0; j < 4; j++)                                         // scale Y 1 / 0.95 / 0.9 / 0.85 (only 0.85 under 2.6 H)
                {
                    float s = 1f - 0.05f * j;
                    if (step > 4 && j < 3) continue;
                    if (cam.WorldToScreenPoint(HybridFxAssets.Point(centre, new Vector2(0f, up + 0.33f * cloudW * s))).y <= limit) { sy = s; return up; }
                }
            }
            sy = 0.85f;
            return 2.3f * H;
        }

        /// <summary>Cloud width for gameplay radius `r` (units): ChatGPT V3 3.8-4.0 H at r 2.2 H (2.75 tiles), never under 3 H nor over 4.2 H (frame).</summary>
        public static float CloudWidth(float r) { return Mathf.Clamp(1.78f * r, 3f * H, 4.2f * H); }

        /// <summary>The gameplay area: soft blue frost light over the radius (Absolute Frost ground atlas cell 1, alpha 0.12-0.18) and a thin cyan
        /// rim (0.45-0.6), faint while waiting so the hits carry the contrast; no spin on a squashed ground ring (Sổ lỗi 09/12).</summary>
        static void Area(ClericLightFx fx, float r, float first, float last)
        {
            float d = 2f * r * 1.04f, t0 = Mathf.Max(0f, first - 400f);
            if (AfReady)
                fx.Ground(HybridFxAssets.Cell(AfDir + "ground-atlas", 2, 1, 0.15f), t0, last + 700f, d * 0.85f, d, 0.26f, ClericLightFx.Squash, 0f, 1).Env(250f, 450f);
            fx.Ground(BattlemageHybridArt.IceCell(BattlemageHybridArt.IceRing, 0.45f), t0, last + 400f, d, d, 0.58f, ClericLightFx.Squash, 0f, 2).Env(200f, 400f);
        }

        /// <summary>Start of a lance (picture offset from its landing point `off`): the cloud's belly, `deg` off vertical, coming from the left.</summary>
        public static Vector2 FromCloud(Vector2 eye, Vector2 off, float deg, float cloudW)
        {
            // review r2 P1.1: the tip starts 0.4 H under the cloud centre (its belly)
            float h = eye.y - 0.4f * H - off.y, dx = Mathf.Tan(deg * Mathf.Deg2Rad) * h, half = Mathf.Max(0.5f * H, cloudW * 0.5f - 0.35f * H);
            float sx = Mathf.Clamp(off.x - dx, -half, half);                                 // keep the start inside the cloud's width
            return new Vector2(sx - off.x, h);
        }

        /// <summary>Landing point of hit `i` (ground offset): 5 points spread round the centre by angle, 0.2-0.75 of the radius `r` out; same on every viewer.</summary>
        static Vector2 Spot(int seed, int i, float r)
        {
            float a = (Hash(seed, 99) * 360f + i * 144f) * Mathf.Deg2Rad, d = Mathf.Lerp(0.2f, 0.75f, Hash(seed + 11, i)) * r;
            return new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * (ClericLightFx.Deep ? 1f : ClericLightFx.Squash));
        }

        /// <summary>Deterministic 0..1 from (seed, i) (SkillScatter disc point -> its angle).</summary>
        public static float Hash(int seed, int i)
        {
            float dx, dy;
            SkillScatter.InDisc(seed, i, 1f, out dx, out dy);
            return Mathf.Repeat(Mathf.Atan2(dy, dx) / (2f * Mathf.PI), 1f);
        }
    }
}
