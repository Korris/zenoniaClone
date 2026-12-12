using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Battlemage combo hit 4 "Glacial Breakwave" (10/12/2026). User: "sửa lại đòn attack 4 combo nó ko đánh lan ra xung quanh nữa mà sẽ là 1 đợt sóng
    /// đi thẳng tới trước dính tới những con đằng sau". Designed + painted by ChatGPT (chat Tan Pham "Thiết kế hiệu ứng đánh Battlemage",
    /// docs/reference/vfx-hybrid-recipe/battlemage-combo-v2/breakwave-design-chatgpt.md; sheet BattlemageHybridArt.WaveV2Atlas). Gameplay =
    /// ComboConfigs.IceWave (BoltDef.Pierce, 210 u/s, 84 units from the muzzle, 30 wide): this only draws.
    ///  - Launch: a low ice snap-burst at the fists on the ground (sheet cell 3) + a small shock ring + chips, at the release (180 ms);
    ///  - the wave (Rig, on the pooled ComboProjectile): a ground-hugging ice wedge 1.45 H wide x 1.05 H tall, heads A / B alternating every 70 ms,
    ///    a cold ribbon on the ground behind it, chips falling off; every 12 units a spike cluster (centre spike 0.55 H) pops 18 ms after the crest
    ///    passed, lives 160 ms; a short frost skid decal every 24 units (alpha 0.3, 200 ms); the crest breaks up where the flight ends;
    ///  - WaveHit: on every monster it passes: the heavy flipbook (hit 3 row) peaking 1.55 H in 170 ms (25 / 65 / 45 / 35), 7 chips, a frost puff.
    /// Without the wave sheet the head falls back to the hit 3 fist cell.
    /// 10/12 r2, user on the first build: "làn sóng cao cao lên, coi sóng gì nhỏ xíu vậy"; ChatGPT r1 6.6/10 (P0: too low, aim up / down was the side
    /// art turned 90° = a standing ice spear, not finisher-sized). Now TALL heads (BattlemageHybridArt.Wave2Atlas): side 2.7 H tall (A / B), a front
    /// view 2.55 H for aiming down, a back view 2.35 H for aiming up (never turned); the head grows 0.6 -> 1 over the first 28 units and its crystal
    /// body never starts nearer than 4 units in front of the hero's feet (no full-size pop on the caster); vertical aims sort with the actors by
    /// their ground y (going up the wave is behind the hero). Spikes 0.9 H, hit burst 1.85 H / 190 ms, hit box 34 x 12 (ComboConfigs).
    /// </summary>
    public static class WizardAttackWaveFx
    {
        static float H { get { return BattlemageLook.H; } }

        // ChatGPT numbers (H) and the painted fractions of the sheet's cells (measured on bmc2-wave: painted width / cell, painted foot below the
        // cell centre / cell, spike cluster height / cell, burst width / cell)
        const float HeadW = 1.45f, SpikeH = 0.9f, BurstW = 1.0f, HitPeak = 1.45f;   // hit 1.85 -> 1.45 H (ChatGPT r3: the stars drowned the rolling crests)
        const float HeadFrac = 0.85f, HeadFoot = 0.19f, SpikeFrac = 0.43f, SpikeFoot = 0.32f, BurstFrac = 0.85f; // foot: head below its centre, spike above the cell bottom
        const float SpikeStep = 12f, SpikeFirst = 6f, SpikeLast = 78f, DecalStep = 24f, Ground = 10f; // Ground = VisualLift 6 + BoltLift 4
        static readonly float[] HitFrame = { 20f, 60f, 35f, 25f };          // 140 ms, flash 20 (r3)
        // tall heads (bmc2-wave2, measured on the 512 cells): painted height / cell, painted foot below the cell centre / cell; per view
        //   side 0.717 / 0.367, front 0.785 / 0.355, back 0.69 / 0.324; target heights (ChatGPT r1) 2.7 / 2.55 / 2.35 H.
        //   Side cells: crystal body front edge +0.44 cell from the centre (aligned with the hit box front), body back edge -0.30 cell.
        static readonly float[] TallH = { 2.7f, 2.55f, 2.35f }, TallFrac = { 0.717f, 0.785f, 0.69f }, TallFoot = { 0.367f, 0.355f, 0.324f };
        const float BodyFront = 0.44f, BodyBack = 0.30f, TailBack = 0.46f, GrowFrom = 0.6f, GrowUnits = 28f, Clear = 4f;

        static bool Sheet { get { return BattlemageHybridArt.WaveReady; } }
        static bool Tall { get { return BattlemageHybridArt.Wave2Ready; } }
        enum View { Side, Front, Back }
        static Material TallMat(View v, bool b) { return BattlemageHybridArt.Wave2(v == View.Front ? BattlemageHybridArt.Wave2Front : v == View.Back ? BattlemageHybridArt.Wave2Back : b ? BattlemageHybridArt.Wave2SideB : BattlemageHybridArt.Wave2SideA); }
        static Material HeadMat(bool b) { return Sheet ? BattlemageHybridArt.WaveV2(b ? BattlemageHybridArt.WaveHeadB : BattlemageHybridArt.WaveHeadA) : BattlemageHybridArt.HeadV2(2); }

        /// <summary>The travelling wave (lives on the pooled ComboProjectile). 10/12 r3 (user: "làm sóng nhỏ to nhấp nhô được ko thay vì 1 hình
        /// cứng"): a TRAIN of 5 crests (ChatGPT "Dynamic Rolling Wave", Crest table below), each bobbing on its own phase (scale Y min-max with an
        /// opposite X squash, small along / across sway, its own A/B swap), rising in one after another, hidden while its back would still cover
        /// the hero, each sorted by its own foot; ice chips pop up off the crests and fall (parabola, gravity), spikes pop at varied heights.</summary>
        public sealed class Rig
        {
            // per crest (ChatGPT r3; r3 review P1: W2 / W4 alpha 0.6, W5 0.4, W3 max 1.05, squash 0.35): side height (H), along offset from the hit box front (u, minus = behind), across offset (u), alpha,
            // bob period (ms), scale Y min / max, phase (deg), A/B swap period (ms), starts on B, appears at (ms after release), rise (ms)
            static readonly float[] CH = { 1.35f, 1.75f, 2.7f, 1.55f, 0.9f }, CAlong = { -4f, -10f, -16f, -12f, -28f }, CAcross = { 0f, -7f, 0f, 7f, 2f };
            static readonly float[] CAlpha = { 0.9f, 0.6f, 1f, 0.6f, 0.4f }, CPeriod = { 180f, 230f, 280f, 210f, 160f };
            static readonly float[] CMin = { 0.65f, 0.65f, 0.72f, 0.6f, 0.5f }, CMax = { 1.15f, 1.2f, 1.05f, 1.2f, 1.25f }, CPhase = { 0f, 75f, 150f, 225f, 300f };
            static readonly float[] CSwap = { 60f, 75f, 85f, 65f, 55f }, CAppear = { 0f, 35f, 55f, 70f, 120f }, CRise = { 55f, 65f, 85f, 65f, 50f };
            static readonly float[] CSway = { 1.5f, 2f, 1f, 2f, 1.5f }, CSwayN = { 0.5f, 1.5f, 0.5f, 1.5f, 1f }, CEndDelay = { 0f, 15f, 25f, 35f, 50f }, CEndMs = { 70f, 85f, 100f, 90f, 75f };
            static readonly bool[] CStartB = { false, true, false, true, false };
            // painted width : height of each view's cell -> squash to ChatGPT's footprint (side 1.90 : 2.70, front 1.85 : 2.55, back 1.60 : 2.35)
            static readonly float[] XSquash = { 0.56f, 0.64f, 0.52f };
            // appearing per view (side, front = aim down, back = aim up): scale from, alpha from, alpha ms, scale ms, crest foot not nearer the feet than (u)
            static readonly float[] AScale = { 0.6f, 0.45f, 0.65f }, AAlpha = { 0.35f, 0.2f, 0.45f }, AAlphaMs = { 80f, 100f, 65f }, AScaleMs = { 130f, 140f, 130f }, AClear = { 20f, 30f, 16f };
            const int N = 5;

            readonly Transform root;
            readonly MeshRenderer head;                                           // low fallback head (no bmc2-wave2)
            readonly MeshRenderer[] crests = new MeshRenderer[N];
            readonly Vector2[] cPos = new Vector2[N];
            readonly float[] cSx = new float[N], cSy = new float[N], cVis = new float[N];
            readonly bool[] cB = new bool[N];
            readonly TrailRenderer trail;
            ClericLightFx host;
            HybridFxEmitter chips, puffs;
            Vector2 start, last, dir;
            float travelled, nextSpike, nextDecal, nextChip, nextPuff, age, size, gain;
            int spikeIndex;
            bool own, active, flipB;
            View view;

            public Rig(Transform parent)
            {
                root = new GameObject("BmWaveHybrid").transform;
                root.SetParent(parent, false);
                head = LightSkillAssets.Quad(root, "Head", HeadMat(false), false, FeelConfig.FxOrder - 12);
                for (int i = 0; i < N; i++) crests[i] = LightSkillAssets.Quad(root, "Crest" + i, HeadMat(false), false, FeelConfig.FxOrder - 12);
                trail = HybridRibbonTrail.Make(root, BattlemageHybridArt.TrailV2(3), 0.9f * H, 0.2f, new Color(1f, 1f, 1f, 0.75f), new Color(0.6f, 0.88f, 1f), FxTier.Own, -2);
                root.gameObject.SetActive(false);
            }

            public void Begin(Vector2 at, bool isOwn)
            {
                own = isOwn;
                start = last = at - new Vector2(0f, Ground);
                dir = Vector2.zero;
                travelled = 0f; nextSpike = SpikeFirst; nextDecal = DecalStep * 0.5f; nextChip = 0.02f; nextPuff = 0.03f; age = 0f; flipB = false; view = View.Side; spikeIndex = 0;
                gain = own ? 1f : 0.8f;
                size = HeadW / (Sheet ? HeadFrac : 0.83f) * H * gain;
                root.position = HybridFxAssets.Point(start, Vector2.zero);
                head.sharedMaterial = HeadMat(false);
                head.enabled = false;                                             // shown on the first Tick, once the aim is known
                for (int i = 0; i < N; i++) { crests[i].enabled = false; cB[i] = CStartB[i]; cVis[i] = 0f; if (Tall) crests[i].sharedMaterial = TallMat(View.Side, cB[i]); }
                LightSkillAssets.Set(head, own ? 1f : 0.7f);
                trail.widthMultiplier = 0.9f * H * gain;
                root.gameObject.SetActive(true);
                trail.Clear();
                trail.emitting = own;
                host = ClericLightFx.Create("BmWaveChips", start, null, 1100f, own ? 1f : 0.35f);
                chips = new HybridFxEmitter(host, "Chips", BattlemageHybridArt.ComboIceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards,
                    HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 120f, 1.5f, max: 32);
                puffs = own && HybridFxAssets.Has(BattlemageHybridArt.FrostPuff) ? new HybridFxEmitter(host, "Puffs", BattlemageHybridArt.FrostPuffSheet, 4, 0, BattlemageHybridArt.PuffFrames,
                    HybridFxEmitter.Anim.Flip, HybridFxEmitter.Shape.Billboard, 0f, 2f, true, -4, max: 10) : null;
                active = true;
            }

            public void Tick(Vector2 at, float dt)
            {
                if (!active) return;
                age += dt;
                Vector2 g = at - new Vector2(0f, Ground), d = g - last;
                float step = d.magnitude;
                if (step > 0.01f) dir = d / step;
                travelled += step;
                bool b = Mathf.FloorToInt(age / 0.07f) % 2 == 1;
                if (dir != Vector2.zero)
                {
                    root.position = HybridFxAssets.Point(g, Vector2.zero);
                    if (Tall) Crests();
                    else PlaceLow(g);
                }
                if (b != flipB && !Tall) { head.sharedMaterial = HeadMat(b); LightSkillAssets.Set(head, own ? 1f : 0.7f); }
                flipB = b;
                while (travelled >= nextSpike && nextSpike <= SpikeLast) { Spike(start + dir * nextSpike, own, spikeIndex++); nextSpike += SpikeStep; }
                if (own && travelled >= nextDecal) { Skid(start + dir * nextDecal); nextDecal += DecalStep; }
                if (chips != null && host != null && (nextChip -= dt) <= 0f)
                {
                    nextChip = 0.045f;                                            // ~45 chips / s for the train, half off the big crest
                    float back = HybridFxAssets.ScreenAngle(g, -dir);
                    if (Tall)
                    {
                        int i = Random.value < 0.5f ? 2 : Random.Range(0, N);
                        if (cVis[i] > 0.3f)
                            chips.Burst(2, cPos[i], new Vector2(0f, cSy[i] * 0.55f), 90f + Mathf.DeltaAngle(90f, back) * 0.25f, 40f, 30f, 46f, 0.05f * H, 0.12f * H, Color.white, 0.16f, 0.24f, 300f);
                    }
                    else chips.Burst(2, g, new Vector2(0f, 0.4f * H), back, 50f, 15f, 35f, 0.05f * H, 0.1f * H, Color.white, 0.1f, 0.16f, 300f);
                }
                if (puffs != null && Tall && (nextPuff -= dt) <= 0f)
                {
                    nextPuff = 0.055f;                                            // ~18 low frost puffs / s round the crests' feet
                    int i = Random.Range(0, N);
                    if (cVis[i] > 0.3f)
                        puffs.Burst(1, cPos[i], new Vector2(0f, 0.08f * H), 90f, 60f, 3f, 8f, 0.2f * H, 0.3f * H, new Color(0.9f, 0.97f, 1f, 0.22f), 0.18f, 0.26f);
                }
                head.enabled = !Tall && FeelConfig.FxOn && dir != Vector2.zero;
                last = g;
            }

            /// <summary>The 5-crest train (tall art): view by the aim on screen, each crest bobbing on its own phase, rising in one after another,
            /// kept back while it would still cover the hero (its painted back / mist tail too near the feet), sorted by its own foot.</summary>
            void Crests()
            {
                Vector2 g0 = start;
                float deg = HybridFxAssets.ScreenAngle(g0, dir), c = Mathf.Cos(deg * Mathf.Deg2Rad);
                View v = Mathf.Abs(c) >= 0.45f ? View.Side : Mathf.Sin(deg * Mathf.Deg2Rad) < 0f ? View.Front : View.Back;
                int vi = (int)v;
                bool left = v == View.Side && c < 0f;
                float tms = age * 1000f, viewK = TallH[vi] / TallH[0];
                float frontFromFeet = Rpg.RangedAimRules.MuzzleAhead + travelled + ComboConfigs.WaveDepth * 0.5f;   // hit box front, from the hero's feet
                float turn = v == View.Side ? Mathf.Clamp(Mathf.DeltaAngle(left ? 180f : 0f, deg), -12f, 12f) : 0f;
                Vector2 across = new Vector2(-dir.y, dir.x), feet = start - dir * Rpg.RangedAimRules.MuzzleAhead;
                float appearS = Mathf.Lerp(AScale[vi], 1f, Mathf.SmoothStep(0f, 1f, tms / AScaleMs[vi]));
                float appearA = Mathf.Lerp(AAlpha[vi], 1f, Mathf.Clamp01(tms / AAlphaMs[vi]));
                for (int i = 0; i < N; i++)
                {
                    MeshRenderer r = crests[i];
                    float local = tms - CAppear[i];
                    if (local < 0f || !FeelConfig.FxOn) { r.enabled = false; cVis[i] = 0f; continue; }
                    float rise = Mathf.SmoothStep(0f, 1f, local / CRise[i]);
                    float th = 2f * Mathf.PI * tms / CPeriod[i] + CPhase[i] * Mathf.Deg2Rad;
                    float sy = Mathf.Lerp(CMin[i], CMax[i], (Mathf.Sin(th) + 1f) * 0.5f), sx = 1f - (sy - 1f) * 0.35f;    // taller = slimmer
                    float h = CH[i] * viewK * H * gain * appearS;                // painted height of this crest (H), before the bob
                    float cell = h / TallFrac[vi];                                // its quad (cell) size
                    float qy = cell * sy * rise, qx = cell * XSquash[vi] * sx * Mathf.Lerp(0.6f, 1f, rise);
                    float along = frontFromFeet + CAlong[i] + Mathf.Sin(th + 0.8f) * CSway[i];
                    float side = (v == View.Front && i != 2 ? CAcross[i] * 9f / 7f : CAcross[i]) + Mathf.Sin(th + 1.6f) * CSwayN[i];
                    // keep it off the caster: side view by the painted back / mist tail along the aim, front / back views by the foot distance
                    float clear = v == View.Side ? Mathf.Min(along - BodyBack * qx - 10f, along - TailBack * qx - 6f) : along - AClear[vi];
                    float vis = Mathf.Clamp01(clear / 6f + 1f) * (clear < -6f ? 0f : 1f);
                    cVis[i] = vis * rise;
                    if (vis <= 0.01f) { r.enabled = false; continue; }
                    Vector2 p = feet + dir * along + across * side;
                    cPos[i] = p; cSx[i] = qx; cSy[i] = qy;
                    bool b = CStartB[i] ^ (Mathf.FloorToInt(tms / CSwap[i]) % 2 == 1);
                    if (b != cB[i] || v != view || r.sharedMaterial == null) { cB[i] = b; r.sharedMaterial = TallMat(v, v == View.Side ? b : false); }
                    r.transform.rotation = HybridFxAssets.Billboard(turn);
                    bool mirror = left || (v != View.Side && i == 3);             // front / back: the right shoulder crest mirrored for variety
                    r.transform.localScale = new Vector3(mirror ? -qx : qx, qy, 1f);
                    r.transform.position = HybridFxAssets.Point(p, new Vector2(0f, TallFoot[vi] * qy));   // painted foot stays on the ground line
                    int order = GameConfig.OrderBase(p.y) + 6 + i;                // y-sorted with heroes / monsters by its own foot
                    if (v == View.Front && tms < 60f) order = GameConfig.OrderBase(feet.y) - 6;   // aiming down: behind the caster for the first 60 ms
                    r.sortingOrder = order;
                    LightSkillAssets.Set(r, (own ? 1f : 0.7f) * CAlpha[i] * appearA * vis * Mathf.Clamp01(local / 40f));
                    r.enabled = true;
                }
                view = v;
            }

            /// <summary>The first (low) head: side art turned along the aim (fallback when bmc2-wave2 is missing).</summary>
            void PlaceLow(Vector2 g)
            {
                float deg = HybridFxAssets.ScreenAngle(g, dir), c = Mathf.Cos(deg * Mathf.Deg2Rad);
                bool flat = Mathf.Abs(c) >= 0.45f;                                // mostly sideways on screen: the painted side view, mirrored going left
                float turn = flat ? Mathf.Clamp(Mathf.DeltaAngle(c < 0f ? 180f : 0f, deg), -25f, 25f) : deg;  // a gentle tilt along the aim
                float sx = flat && c < 0f ? -size : size, sy = !flat && c < 0f ? -size : size;      // mirrored, never upside down
                head.transform.rotation = HybridFxAssets.Billboard(turn);
                head.transform.localScale = new Vector3(sx, sy, 1f);
                head.transform.position = HybridFxAssets.Point(g, new Vector2(0f, HeadFoot * size));   // painted foot on the ground line
            }

            public void End()
            {
                trail.emitting = false;
                if (active && Tall && dir != Vector2.zero) Collapse();
                root.gameObject.SetActive(false);
                if (!active) return;
                active = false;
                Breakup(last, dir, own);                                          // the crest breaks up where it stopped
            }

            /// <summary>Out of range: each visible crest slumps (scale Y -> 0.15, X -> 1.1, fade) on its own delay, not all at once.</summary>
            void Collapse()
            {
                for (int i = 0; i < N; i++)
                {
                    if (!crests[i].enabled || cVis[i] <= 0.05f) continue;
                    Material m = crests[i].sharedMaterial;
                    float sx = crests[i].transform.localScale.x, sy = cSy[i], t0 = CEndDelay[i], t1 = t0 + CEndMs[i];
                    int vi = (int)view;
                    var fx = ClericLightFx.Create("BmWaveCrestEnd", cPos[i], null, t1 + 40f, own ? 1f : 0.35f);
                    fx.Upright(m, ClericLightFx.Band.Over, true, 0f, t1, sx, sx * 1.1f, sy, sy * 0.15f, CAlpha[i] * cVis[i], new Vector2(0f, (TallFoot[vi] - 0.5f) * sy), 1 + i)
                      .Env(0f, CEndMs[i]);
                }
            }
        }

        /// <summary>A spike cluster popping on the ground at `p` 40 ms after the wave front passed, heights varied per cluster (ChatGPT r3).</summary>
        static readonly float[] SpikeHeights = { 0.65f, 0.9f, 0.75f, 1.05f, 0.8f, 0.95f };
        static void Spike(Vector2 p, bool own, int index)
        {
            float hk = (Tall ? SpikeHeights[index % SpikeHeights.Length] : SpikeH) * Random.Range(0.92f, 1.08f);
            float s = hk / (Sheet ? SpikeFrac : 0.5f) * H * (own ? 1f : 0.8f);
            float w = s * Random.Range(0.9f, 1.1f);
            Material m = Sheet ? BattlemageHybridArt.WaveV2(BattlemageHybridArt.WaveSpikes) : BattlemageHybridArt.ComboIceCell(BattlemageHybridArt.IceShard0);
            float foot = -SpikeFoot * s;
            ClericLightFx.Create("BmWaveSpike", p, null, 260f, own ? 1f : 0.35f)
                .Upright(m, ClericLightFx.Band.Over, true, 40f, 40f + 180f, w * 0.35f, w, s * 0.1f, s, 1f, new Vector2(0f, foot), 2)
                .Turn(Random.Range(-6f, 6f)).Floor(foot).Pop(35f).DissolveOut(70f);
        }

        /// <summary>A short frost skid on the ground (old slam disc decal, small, alpha 0.3, 200 ms).</summary>
        static void Skid(Vector2 p)
        {
            ClericLightFx.Create("BmWaveSkid", p, null, 260f, true)
                .Ground(BattlemageHybridArt.GroundV2(BattlemageHybridArt.GroundDisc), 0f, 200f, 0.6f * H / 0.9f, 0.8f * H / 0.9f, 0.3f, ClericLightFx.Squash, 0f, 3).Env(30f, 120f).Kind(LayerKind.Detail);
        }

        static void Breakup(Vector2 p, Vector2 dir, bool own)
        {
            float deg = dir == Vector2.zero ? 0f : HybridFxAssets.ScreenAngle(p, dir);
            var fx = ClericLightFx.Create("BmWaveEnd", p, null, 320f, own ? 1f : 0.35f);
            if (Sheet)
            {
                float s = (Tall ? 1.1f : 0.7f) / BurstFrac * H;
                fx.Upright(BattlemageHybridArt.WaveV2(BattlemageHybridArt.WaveBurst), ClericLightFx.Band.Over, false, 0f, 110f, s * 0.8f, s, s * 0.8f, s, 0.8f, new Vector2(0f, 0.3f * H), 5)
                  .Turn(deg).Env(0f, 90f);
            }
            var chips = new HybridFxEmitter(fx, "Chips", BattlemageHybridArt.ComboIceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 140f, 1.5f, max: 8);
            fx.At(0f, f => chips.Burst(5, p, new Vector2(0f, 0.3f * H), deg, 60f, 30f, 70f, 0.06f * H, 0.11f * H, Color.white, 0.12f, 0.2f, 300f));
        }

        /// <summary>Release at the fists on the ground (`tip`), aimed along `dir`: snap-burst + small shock ring + chips (own hero only).</summary>
        public static void Launch(Vector2 tip, Vector2 dir)
        {
            float deg = dir == Vector2.zero ? 0f : HybridFxAssets.ScreenAngle(tip, dir);
            var fx = ClericLightFx.Create("BmWaveLaunch", tip, null, 320f, true);
            if (Sheet)
            {
                bool up = Mathf.Sin(deg * Mathf.Deg2Rad) > 0.7f;                  // aiming up: small and short, it would cover the caster's back (ChatGPT r2)
                float s = (up ? 0.45f : BurstW) / BurstFrac * H;
                fx.Upright(BattlemageHybridArt.WaveV2(BattlemageHybridArt.WaveBurst, 0.6f), ClericLightFx.Band.Over, false, 0f, up ? 65f : 120f, s * 0.6f, s, s * 0.6f, s, 1f, new Vector2(0f, 0.2f * H), 7)
                  .Turn(deg).Env(0f, 70f);
            }
            fx.Ground(BattlemageHybridArt.GroundV2(BattlemageHybridArt.GroundRing), 0f, 140f, 0.3f * H / 0.92f, 0.9f * H / 0.92f, 0.85f, ClericLightFx.Squash, 0f, 6).Env(0f, 60f);
            var chips = new HybridFxEmitter(fx, "Chips", BattlemageHybridArt.ComboIceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 140f, 1.5f, max: 8);
            fx.At(0f, f => chips.Burst(6, tip, new Vector2(0f, 0.15f * H), deg, 50f, 40f, 90f, 0.06f * H, 0.11f * H, Color.white, 0.12f, 0.22f, 300f));
            CameraFollow.Kick(1.2f, 70f);                                          // Launch only plays for the local hero (WizardAttackLightFx.Muzzle)
        }

        /// <summary>The wave passing a monster whose feet are at `pos`: heavy flipbook 1.45 H / 140 ms (20 / 60 / 35 / 25), 9 chips, a frost puff.</summary>
        public static void WaveHit(Vector2 pos, Vector2 dir, bool own)
        {
            float k = own ? 1f : 0.8f, deg = HybridFxAssets.ScreenAngle(pos, dir);
            Vector2 chest = new Vector2(0f, 8f);
            var fx = ClericLightFx.Create("BmWaveHit", pos, null, 420f, own ? 1f : 0.35f);
            WizardAttackHybridFx.Flipbook(fx, 2, chest, HitPeak / 0.93f * H * k, HitFrame);    // hit 3 row, painted 0.93 of its cell
            fx.Ground(BattlemageHybridArt.GroundV2(BattlemageHybridArt.GroundDisc), 0f, 120f, 0.4f * H / 0.9f, 0.65f * H / 0.9f, 0.3f, ClericLightFx.Squash, 0f, 3).Env(0f, 60f).Kind(LayerKind.Detail);
            var chips = new HybridFxEmitter(fx, "Chips", BattlemageHybridArt.ComboIceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 140f, 1.5f, max: 10);
            fx.At(40f, f => chips.Burst(9, pos, chest, deg, 60f, 40f, 80f, 0.06f * H, 0.12f * H, Color.white, 0.09f, 0.14f, 400f));
            if (own) CameraFollow.Kick(0.8f, 50f);
        }
    }
}
