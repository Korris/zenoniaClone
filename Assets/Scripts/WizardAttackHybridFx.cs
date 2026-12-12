using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Battlemage 4-hit gauntlet combo, "Astral Frost Combo" v2 (10/12/2026). User: "hiện tại vẽ kiểu này xấu quá và đường đạn đang bay nhanh quá
    /// làm cho tui ko biết cái gì bay ra và cái sprite cũng nhỏ nữa"; redesigned FROM SCRATCH by ChatGPT (chat Tan Pham "Thiết kế hiệu ứng đánh
    /// Battlemage", docs/reference/vfx-hybrid-recipe/battlemage-combo-v2/design-chatgpt.md), every texture painted there (BattlemageHybridArt v2).
    /// One big, solid, readable silhouette per hit, slower bolts (ComboConfigs 200 / 180 / 160 u/s), escalation 1 -> 4:
    ///  - hit 1 "Cold Snap Star": a thick 4-point ice star 0.46 H, soft diamond ribbon;
    ///  - hit 2 "Orbit Breaker": a star core held by two curved ice blades 0.68 H, wobbling slightly, twin-arc ribbon;
    ///  - hit 3 "Comet Ram": a long faceted comet 0.9 H, thick comet ribbon, a few star motes;
    ///  - impacts: one painted 4-frame flipbook per hit (flash -> burst at its peak 0.9 / 1.15 / 1.45 H -> chips -> fade), hit 3 leaves a frost scar;
    ///    the fist landing (direct punch) plays the same burst at 0.9 / 1.0 / 1.05x;
    ///  - hits 1-3 since 10/12: the ice fists ("Astral Frost Fist", bmc2-fists), all at hit 2's size (see the sizes below);
    ///  - hit 4 since 10/12: "Glacial Breakwave", an ice wave flying straight ahead through every monster (WizardAttackWaveFx; the "Polar Nova Ring"
    ///    slam round the hero was dropped with the gameplay change).
    /// Another player's combo: thinned by the ClericLightFx tiers (rule 12): no ribbon, fewer particles, 0.8 size.
    /// </summary>
    public static class WizardAttackHybridFx
    {
        static float H { get { return BattlemageLook.H; } }

        // ChatGPT design numbers per hit 1-3: visible head length (H), the painted fraction of its atlas cell, ribbon width (H) and life (s)
        // "Astral Frost Fist" (user on 1012t: "sửa lại các sprite kia thành 1 cú đấm nhưng trông to to"; ChatGPT same chat): right fist 0.9 H,
        // left fist 1.05 H, charged fist 1.25 H (longest side), ribbon 0.22 / 0.28 / 0.36 H wide, impact 1.1 / 1.3 / 1.6 H; speeds unchanged.
        // 10/12 user: "cú đấm băng thôi ko có bao tay như vậy" => bmc2-fists repainted as FISTS MADE OF ICE (no glove / star), same 2 x 2 layout;
        // HeadFrac 1-2 kept so the fist itself stays the approved size (hit 2's swirl / shards spread ~0.73 of the cell); ice review P1: hit 3 repainted
        // with a 25-30 % shorter tail and a 10-15 % bigger fist (sheet bmc2-fists-ice-chatgpt-2), painted 0.83 of the cell, still 1.25 H long.
        // 10/12 user: "đồng nhất kích thước cú đấm, ... chọn kích thước thành của attack 2 cho mọi cú đấm trừ combo" => hits 1-3 all draw hit 2's
        // sizes: the ice FIST itself (knuckle block, measured in bmc2-fists: its height is 0.262 / 0.336 / 0.527 of the cell) reads 0.53 H on every
        // hit (hit 2's approved 1.05 H drawing), so the whole drawing is 1.16 / 1.05 / 0.84 H long (hit 1's tail streaks / hit 3's short tail);
        // ribbon 0.28 H / 140 ms, impact peak 1.3 H, the fist landing 1.0x. Each hit keeps its own painted fist, flipbook and timing.
        // Fallback when bmc2-fists is missing: the first v2 heads (star 0.46 / orbit 0.68 / comet 0.9 H).
        static bool Fists { get { return HybridFxAssets.Has(BattlemageHybridArt.FistsV2); } }
        const float FistH = 0.53f;                                                // hit 2's fist height on screen (H)
        static readonly float[] FistFrac = { 0.262f, 0.336f, 0.527f };           // fist height / cell, per painted cell
        /// <summary>Quad side (units, before the crowd factor) of the flying head of hit `i`.</summary>
        static float HeadQuad(int i) { return Fists ? FistH / FistFrac[i] * H : new[] { 0.46f / 0.53f, 0.68f / 0.73f, 0.9f / 0.91f }[i] * H; }
        const float TrailW = 0.28f, TrailS = 0.14f, TrailA = 0.85f;              // hit 2's ribbon on every hit
        // impact flipbook per hit: peak size (H) of frame 2 (hit 2's 1.3 H on every hit), its painted fraction of the cell, total ms
        const float HitPeak = 1.3f;
        static readonly float[] HitFrac = { 0.64f, 0.9f, 0.93f }, HitMs = { 180f, 220f, 280f };
        // ChatGPT review r1 (P1.3): uneven frame times flash / burst / break / fade (sum = HitMs); the burst pops 0.8 -> 1.06 of the peak, the fade
        // frame fades out over its whole time (4 frames held evenly read like icons swapping)
        static readonly float[][] FrameMs = { new[] { 23f, 72f, 50f, 35f }, new[] { 28f, 87f, 60f, 45f }, new[] { 33f, 107f, 80f, 60f } };
        static readonly float[] Wobble = { 4f, 6f, 0f };                   // fists rock a little (+-4 / 6 deg), the charged fist keeps its heading

        public static bool Ready { get { return BattlemageHybridArt.Ready && BattlemageHybridArt.ComboV2Ready; } }

        static int Step(WizardAttackLightFx.Shot s) { return (int)s; }

        /// <summary>The flying head of hits 1-3, or the hit 4 wave (pooled with its ComboProjectile).</summary>
        public sealed class Rig
        {
            readonly Transform root;
            readonly MeshRenderer head;
            readonly TrailRenderer trail;
            ClericLightFx host;
            HybridFxEmitter motes;
            WizardAttackLightFx.Shot shot;
            Vector2 last;
            float nextMote, w, age;
            WizardAttackWaveFx.Rig wave;                                          // hit 4 (made on first use)

            public Rig(Transform parent)
            {
                root = new GameObject("BmPunchHybrid").transform;
                root.SetParent(parent, false);
                head = LightSkillAssets.Quad(root, "Head", BattlemageHybridArt.HeadV2(0), false, FeelConfig.FxOrder - 12);
                trail = HybridRibbonTrail.Make(root, BattlemageHybridArt.TrailV2(0), 3f, 0.1f, new Color(1f, 1f, 1f, 0.9f), new Color(0.6f, 0.88f, 1f), FxTier.Own, -1);
                root.gameObject.SetActive(false);
            }

            public void Begin(Vector2 at, WizardAttackLightFx.Shot s, bool isOwn)
            {
                shot = s;
                root.position = HybridFxAssets.Point(at, Vector2.zero);         // before activating: no ribbon streak from the last bolt's end
                last = at;
                if (s == WizardAttackLightFx.Shot.Wave)
                {
                    root.gameObject.SetActive(false);
                    if (wave == null) wave = new WizardAttackWaveFx.Rig(root.parent);
                    wave.Begin(at, isOwn);
                    return;
                }
                int i = Step(s);
                float k = isOwn ? 1f : 0.8f;
                w = HeadQuad(i) * k;                                              // same fist size every hit
                head.sharedMaterial = BattlemageHybridArt.HeadV2(i);
                LightSkillAssets.Set(head, isOwn ? 1f : 0.7f);
                trail.sharedMaterial = BattlemageHybridArt.TrailV2(i);
                trail.widthMultiplier = TrailW * H * k;
                trail.time = TrailS;
                trail.startColor = new Color(1f, 1f, 1f, TrailA);
                root.gameObject.SetActive(true);
                trail.Clear();
                trail.emitting = isOwn;
                age = 0f;
                nextMote = 0.03f;
                host = null; motes = null;
                // hit 3: a few star motes along the comet (1 every 60 ms); hits 1-2 (ice-fist review P1, "the ice looks static in flight"): small
                // ice chips falling off behind the fist (1 every 45 ms, 0.05-0.09 H, 100-160 ms)
                host = ClericLightFx.Create(i == 2 ? "BmCometMotes" : "BmFistChips", at, null, 900f, isOwn ? 1f : 0.35f);
                motes = i == 2
                    ? new HybridFxEmitter(host, "Motes", BattlemageHybridArt.ComboIceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Sparkle, 1, HybridFxEmitter.Anim.Pick, max: 16)
                    : new HybridFxEmitter(host, "Chips", BattlemageHybridArt.ComboIceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards, HybridFxEmitter.Anim.Pick, max: 16);
            }

            public void Tick(Vector2 at, float dt)
            {
                if (shot == WizardAttackLightFx.Shot.Wave) { if (wave != null) wave.Tick(at, dt); return; }
                age += dt;
                root.position = HybridFxAssets.Point(at, Vector2.zero);
                Vector2 d = at - last;
                if (d.sqrMagnitude > 0.01f)
                {
                    float deg = HybridFxAssets.ScreenAngle(at, d.normalized);
                    float wobble = Wobble[Step(shot)] * Mathf.Sin(age * Mathf.PI * 2f * 1.3f);   // rocks, never spins
                    head.transform.rotation = HybridFxAssets.Billboard(deg + wobble);
                    head.transform.localScale = new Vector3(w, w * (Mathf.Cos(deg * Mathf.Deg2Rad) < 0f ? -1f : 1f), 1f); // painted flying right: flip, not upside down
                    if (motes != null && host != null && host.Count(1) > 0 && (nextMote -= dt) <= 0f)
                    {
                        bool comet = Step(shot) == 2;
                        nextMote = comet ? 0.06f : 0.045f;
                        Vector2 v = BattlemageLook.Dir(deg + 180f + Random.Range(-30f, 30f)) * Random.Range(10f, 22f);
                        motes.Emit(HybridFxAssets.Point(at, Random.insideUnitCircle * 2f), HybridFxAssets.Vel(v),
                                   (comet ? Random.Range(0.1f, 0.15f) : Random.Range(0.05f, 0.09f)) * H, Color.white,
                                   comet ? Random.Range(0.16f, 0.24f) : Random.Range(0.1f, 0.16f), Random.Range(0f, 360f), Random.Range(-200f, 200f));
                    }
                }
                last = at;
                head.enabled = FeelConfig.FxOn;
            }

            public void End() { trail.emitting = false; root.gameObject.SetActive(false); if (wave != null) wave.End(); }
        }

        /// <summary>One painted flipbook (4 frames of the v2 impact atlas, row `row`) as upright quads at `pos` + `off`, peak `size` units,
        /// frame times `ms` (flash, burst, break, fade): the burst pops 0.8 -> 1.06, the fade frame fades out over its whole time.</summary>
        internal static void Flipbook(ClericLightFx fx, int row, Vector2 off, float size, float[] ms, int order = 5)
        {
            float t = 0f;
            for (int f = 0; f < 4; f++)
            {
                float a = t, b = t + ms[f], s0 = f == 1 ? 0.8f : 1f, s1 = f == 1 ? 1.06f : 1f;
                fx.Upright(BattlemageHybridArt.ImpactV2(row * 4 + f), ClericLightFx.Band.Over, false, a, b + 8f, size * s0, size * s1, size * s0, size * s1, f == 3 ? 0.65f : 1f, off, order)
                  .Env(0f, f == 3 ? ms[f] : 8f);
                t = b;
            }
        }

        /// <summary>Muzzle burst at the gauntlet as a punch of hits 1-3 leaves (review P1.1, own shots only): the painted glove burst (fists cell 3,
        /// else the heads' accent star) 0.4 H for 80 ms + 3 chips. Links the glove to the shot. Hit 4: WizardAttackWaveFx.Launch.</summary>
        public static void Muzzle(Vector2 tip)
        {
            bool big = false;
            float s = 0.34f / (Fists ? 0.56f : 0.27f) * H, ms = 70f;                // the ice-fist sheet's burst fills ~56 % (accent star ~27 %) of its cell
            var fx = ClericLightFx.Create("BmFistMuzzle", tip, null, 260f, true);
            fx.Upright(BattlemageHybridArt.HeadV2(3), ClericLightFx.Band.Over, false, 0f, ms, s * 0.7f, s, s * 0.7f, s, 1f, Vector2.zero, 7).Env(0f, ms * 0.5f);
            var chips = new HybridFxEmitter(fx, "Chips", BattlemageHybridArt.ComboIceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 120f, 1.5f, max: 6);
            fx.At(0f, f => chips.Burst(big ? 4 : 3, tip, Vector2.zero, 90f, 180f, 30f, 60f, 0.06f * H, 0.1f * H, Color.white, 0.12f, 0.2f, 300f));
        }

        /// <summary>A punch landing at ground point `pos` (bolt flies at feet + 6). `near` = the fist itself landed (direct punch).</summary>
        public static void Punch(Vector2 pos, WizardAttackLightFx.Shot s, bool near, Vector2 dir, bool own)
        {
            int i = Step(s);
            float k = own ? 1f : 0.8f, deg = HybridFxAssets.ScreenAngle(pos, dir);
            // review P0.1: burst centred on the monster body
            Vector2 chest = new Vector2(0f, 8f);                                     // pos = the monster's feet line (ComboProjectile.Strike), mid body
            var fx = ClericLightFx.Create("BmPunchHit", pos, null, 520f, own ? 1f : 0.35f);
            Flipbook(fx, i, chest, HitPeak / HitFrac[i] * H * k, FrameMs[i]);
            if (i == 2)                                                            // hit 3: a frost scar under the monster, fading
                fx.Ground(BattlemageHybridArt.GroundV2(BattlemageHybridArt.GroundDisc), 60f, 460f, 0.8f * H, 1.2f * H, 0.45f, ClericLightFx.Squash, 0f, 3).Env(60f, 220f).Kind(LayerKind.Detail);
            var chips = new HybridFxEmitter(fx, "Chips", BattlemageHybridArt.ComboIceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 140f, 1.5f, max: 12);
            fx.At(HitMs[i] * 0.3f, f => chips.Burst(4, pos, chest, deg, 55f, 45f, 95f, 0.06f * H, 0.12f * H, Color.white, 0.12f, 0.22f, 400f));
            if (own) CameraFollow.Kick(0.6f + 0.3f * i, 50f + 10f * i);          // local player only
        }
    }
}
