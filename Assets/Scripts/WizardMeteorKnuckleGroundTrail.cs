using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Meteor Knuckle ground layer of the flight: the fist skims the ground and carves it.
    /// V4.1 (11/12/2026, user on V4: "cái dung nham trên mặt đất nhìn hài ... giống như 1 sợi dây kéo ra, lúc đầu gom lại lúc sau nó kéo ra, chứ
    /// không phải là nổ từ từ tới đó"): the V3 single stretched MK11 strip (its texture squeezed at first, then pulled out as the fist flew)
    /// read as a rope being pulled => NO stretched strip. The crack is STAMPED as discrete segments of a fixed world size (1.6 x 0.42 H, x1.35
    /// wide up / down) every 1.1 H as the knuckles pass, each a random MK11 variant / flip / +-10 deg / small side offset, and every segment
    /// ERUPTS on its own: opens 0.6 -> 1 in 60 ms, a glow flash 0.55 -> 0.18, 3 embers + 1-2 magma chips + a friction fire tongue, a side
    /// fracture (70 %), then cools on its own clock (hot held 350 ms, gone by 650; cooled 0.5 over 250-450, gone by 1100; x1.3 slower with
    /// follow-through). So the eruption travels from the hero to the target step by step. At the impact the missing segments up to the crush
    /// point are stamped 20 ms apart.
    ///  - contact shadow #40251D 1.05 x 0.45 H under the fist's belly;
    ///  - friction fire (MK12) 3-4 tongues, sparks 30 / s, magma chips 28 / s (unchanged from V3.2).
    /// Close range (flight to contact): &lt; 50 ms nothing (the crush alone), 50-100 ms shorter-lived segments, &gt; 100 ms all.
    /// No damage on the crack (visual only). Crowd LOD from the flight host.
    /// </summary>
    public sealed class WizardMeteorKnuckleGroundTrail
    {
        static float H { get { return BattlemageLook.H; } }
        public enum Mode { None, Short, Full }
        const float SegLenH = 1.6f, SegWideH = 0.42f, SpacingH = 1.1f;

        readonly ClericLightFx host;
        readonly Vector2 dir;
        readonly float worldDeg, width;
        readonly Mode mode;
        readonly HybridFxEmitter fireBack, fireFront, sparks, chips;
        readonly MeshRenderer shadow;
        readonly SegmentDriver driver;
        Vector2 line;                     // a point of the ground line the crack runs on
        float origin = float.NaN, nextCentre, nextFire, nextSpark, nextChip;
        int slot, stamped;
        bool ended, touched, vertical;

        public static Mode For(float flightMs) { return flightMs < 50f ? Mode.None : flightMs <= 100f ? Mode.Short : Mode.Full; }

        public WizardMeteorKnuckleGroundTrail(ClericLightFx host, Vector2 groundDir, Vector2 screenDir, float flightMs)
        {
            this.host = host;
            dir = groundDir.sqrMagnitude > 0f ? groundDir.normalized : Vector2.right;
            worldDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            mode = For(flightMs);
            vertical = Mathf.Abs(screenDir.y) > 0.7f;                     // up / down: wider so the chain does not read as a thin line
            width = SegWideH * H * (mode == Mode.Full ? 1f : 0.85f) * (vertical ? 1.35f : 1f);
            if (mode == Mode.None) return;
            Transform t = host.transform;
            shadow = Flat(t, "ContactShadow", HybridFxAssets.SoftBlob(new Color32(0x40, 0x25, 0x1D, 0xFF)), 5);
            var go = new GameObject("CrackSegments");
            go.transform.SetParent(t, false);
            driver = go.AddComponent<SegmentDriver>();
            driver.Init(mode == Mode.Full ? 1f : 0.55f);
            fireBack = new HybridFxEmitter(host, "FrictionFire", WizardMeteorKnuckleArt.FrictionSheet, WizardMeteorKnuckleArt.FrictionGrid, WizardMeteorKnuckleArt.FrictionFirst,
                WizardMeteorKnuckleArt.FrictionCount, HybridFxEmitter.Anim.Pick, orderOffset: 2, max: 12);
            fireFront = new HybridFxEmitter(host, "FrictionFireNear", WizardMeteorKnuckleArt.FrictionSheet, WizardMeteorKnuckleArt.FrictionGrid, WizardMeteorKnuckleArt.FrictionFirst,
                WizardMeteorKnuckleArt.FrictionCount, HybridFxEmitter.Anim.Pick, orderOffset: 8, max: 6);
            sparks = new HybridFxEmitter(host, "FrictionSparks", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Ember0, BattlemageHybridArt.Embers,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Stretch, 2.5f * H, 1f, orderOffset: 8, max: 24);
            chips = new HybridFxEmitter(host, "MagmaChips", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Wisp0, BattlemageHybridArt.Wisps,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 11.5f * H, 0f, orderOffset: 8, max: 18);
        }

        static MeshRenderer Flat(Transform parent, string name, Material m, int order)
        {
            MeshRenderer r = LightSkillAssets.Quad(parent, name, m, false, UltimateFx.GroundFxOrder + order);
            r.enabled = false;
            return r;
        }

        /// <summary>Ground point `a` along the crack line (host-anchor relative distance along the flight).</summary>
        Vector2 Along(float a) { return line + dir * (a - Vector2.Dot(line - host.Anchor, dir)); }

        /// <summary>`ground` = the ground point under the fist's knuckles (world), `bodyLen` = ground length of the fist body behind them,
        /// `caster` = the caster's feet (the crack starts just in front of them), `screenDir` = the flight on screen.</summary>
        public void Tick(Vector2 ground, float bodyLen, Vector2 caster, Vector2 screenDir, float age)
        {
            if (mode == Mode.None || driver == null || ended) return;
            bool on = FeelConfig.FxOn;
            float along = Vector2.Dot(ground - host.Anchor, dir);
            if (float.IsNaN(origin))
            {
                line = ground;
                origin = Mathf.Min(along - 0.2f * H, Vector2.Dot(caster - host.Anchor, dir) + 0.3f * H);   // near the caster's feet
                nextCentre = origin + 0.5f * SegLenH * H;
            }
            // a segment erupts once the knuckles are past its leading third (it opens right behind the fist, never ahead of it)
            float front = along - 0.05f * H;
            while (nextCentre + 0.3f * SegLenH * H <= front) Stamp(0f);
            // contact shadow under the belly
            Vector2 belly = ground - dir * 0.5f * bodyLen;
            Place(shadow, belly, 1.05f / 1.48f * bodyLen, 0.45f * H, 1f, worldDeg);
            LightSkillAssets.Set(shadow, 0.32f);                                // ChatGPT: 0.30-0.40 sand, 0.22-0.30 snow
            shadow.enabled = on;
            Shed(ground, belly, bodyLen, screenDir, age);
        }

        /// <summary>Stamps the next crack segment (fixed size, random variant / flip / turn / side offset), erupting after `delayMs`.</summary>
        void Stamp(float delayMs)
        {
            Vector2 perp = new Vector2(-dir.y, dir.x);
            float side = Random.Range(-0.07f, 0.07f) * H;
            Vector2 c = Along(nextCentre) + perp * side;
            float deg = worldDeg + Random.Range(-10f, 10f), flip = (stamped % 2 == 0 ? 1f : -1f) * (Random.value < 0.3f ? -1f : 1f);
            int v = Random.Range(0, WizardMeteorKnuckleArt.CrackSegments);
            float len = SegLenH * H * Random.Range(0.92f, 1.08f);
            driver.Add(host.transform, c, deg, flip, len, width, v, -delayMs);
            stamped++;
            nextCentre += SpacingH * H * Random.Range(0.92f, 1.08f);
            if (delayMs <= 0f) Erupt(c, perp, stamped);
            else { Vector2 cc = c; int n = stamped; host.At(host.AgeMs + delayMs, f => Erupt(cc, perp, n)); }
        }

        /// <summary>The eruption of one segment: embers + chips + a friction fire tongue + a side fracture (70 %).</summary>
        void Erupt(Vector2 c, Vector2 perp, int n)
        {
            if (!FeelConfig.FxOn) return;
            float lean = Vector2.Dot(dir, Vector2.right) >= 0f ? -1f : 1f, back = worldDeg + 180f;
            if (host.Lod != FxTier.Far)
            {
                for (int i = 0; i < host.Count(3); i++)
                {
                    float a = 90f + Random.Range(-35f, 35f);
                    sparks.Emit(HybridFxAssets.Point(c + dir * Random.Range(-0.4f, 0.4f) * H, new Vector2(0f, 0.05f * H)), HybridFxAssets.Vel(BattlemageLook.Dir(a) * Random.Range(2.5f, 4f) * H),
                                Random.Range(0.06f, 0.1f) * H, new Color(1f, 0.92f, 0.6f, 0.95f), Random.Range(0.12f, 0.2f), -(a - 90f), 0f);
                }
                for (int i = 0; i < host.Count(Random.value < 0.5f ? 1 : 2); i++) Chip(c + dir * Random.Range(-0.3f, 0.3f) * H, back, lean, true);
                float size = Random.Range(0.35f, 0.5f) * H;
                fireBack.Emit(HybridFxAssets.Point(c, new Vector2(0f, 0.42f * size)), HybridFxAssets.Vel(new Vector2(0f, 0.6f * H)), size,
                              new Color(1f, 1f, 1f, 0.9f), Random.Range(0.14f, 0.2f), lean * Random.Range(5f, 15f), 0f);
            }
            if (mode == Mode.Full && Random.value < 0.7f)
            {
                Vector2 at = c + perp * (n % 2 == 0 ? 1f : -1f) * Random.Range(0.35f, 0.5f) * width - dir * Random.Range(0f, 0.3f) * H;
                float d = Random.Range(0.3f, 0.48f) * H;
                host.Ground(WizardMeteorKnuckleArt.CrackStar(0.4f), host.AgeMs, host.AgeMs + Random.Range(650f, 850f), 0.6f * d, d, 0.8f, 0.6f, 0f, 3, at - host.Anchor)
                    .Turn(worldDeg + Random.Range(-50f, 50f)).Pop(50f).Env(0f, 320f);
            }
        }

        /// <summary>A flat quad on the ground plane (world xy, both the flat and the 2.5D views), long side along `deg`.</summary>
        static void Place(MeshRenderer r, Vector2 centre, float len, float w, float flipY, float deg)
        {
            Transform t = r.transform;
            t.position = new Vector3(centre.x, centre.y, 0f);
            t.rotation = Quaternion.Euler(0f, 0f, deg);
            t.localScale = new Vector3(len, w * flipY, 1f);
        }

        /// <summary>Friction fire / sparks / chips at the fist's ground contact.</summary>
        void Shed(Vector2 knuckles, Vector2 belly, float bodyLen, Vector2 screenDir, float age)
        {
            bool own = host.Lod != FxTier.Far;
            float k = mode == Mode.Full ? 1f : 0.6f, back = Mathf.Atan2(-screenDir.y, -screenDir.x) * Mathf.Rad2Deg, lean = screenDir.x >= 0f ? -1f : 1f;
            Vector2 side = new Vector2(-screenDir.y, screenDir.x);                // picture-plane side of the flight (screen up = far side)
            if (side.y > 0f) side = -side;                                     // side = toward the camera (near side)
            if (!touched)
            {
                touched = true;
                for (int i = 0; i < host.Count(4); i++) Chip(belly + dir * Random.Range(-0.2f, 0.3f) * bodyLen, back, lean, true);
            }
            if (age >= nextFire)
            {
                nextFire = age + 34f / k;                                       // ~4 alive at once (life 100-160 ms)
                if (host.Count(1) > 0 || slot % 2 == 0)
                {
                    // slots: under the knuckles, near belly side, far belly side, behind the wrist (r1 P1.1)
                    int s = slot++ % 4;
                    Vector2 at = s == 0 ? knuckles - dir * 0.15f * bodyLen : s == 3 ? knuckles - dir * Random.Range(0.85f, 1.05f) * bodyLen : belly;
                    float spread = vertical ? Random.Range(0.4f, 0.55f) : Random.Range(0.3f, 0.45f);   // V3.2 P2: up / down the side tongues 0.1 H wider
                    Vector2 off = s == 1 ? side * spread * H : s == 2 ? -side * spread * H : Vector2.zero;
                    float size = Random.Range(0.4f, 0.65f) * H;
                    float alpha = vertical && (s == 0 || s == 3) ? 0.7f : Random.Range(0.85f, 0.95f);   // ...and the tongues on the axis dimmer (no long tail)
                    HybridFxEmitter em = s == 1 ? fireFront : fireBack;
                    em.Emit(HybridFxAssets.Point(at, off + new Vector2(0f, 0.42f * size)),
                            HybridFxAssets.Vel(BattlemageLook.Dir(back) * Random.Range(1f, 1.6f) * H + new Vector2(0f, Random.Range(0.5f, 0.9f) * H)),
                            size, new Color(1f, 1f, 1f, alpha), Random.Range(0.1f, 0.16f), lean * Random.Range(20f, 35f), 0f);
                }
            }
            if (age >= nextSpark && host.Lod == FxTier.Own)
            {
                nextSpark = age + 33f / k;
                float a = back + lean * Random.Range(10f, 40f);                // up and back off the ground
                sparks.Emit(HybridFxAssets.Point(belly, side * Random.Range(-0.3f, 0.3f) * H + new Vector2(0f, 0.05f * H)), HybridFxAssets.Vel(BattlemageLook.Dir(a) * Random.Range(3f, 5f) * H),
                            Random.Range(0.06f, 0.09f) * H, new Color(1f, 0.92f, 0.6f, 0.9f), Random.Range(0.07f, 0.12f), -(a - 90f), 0f);
            }
            if (age >= nextChip && own)
            {
                nextChip = age + 36f / k;                                       // 28 / s
                Chip(belly, back, lean, false);
            }
        }

        /// <summary>One magma chip kicked up (V3.2 review P1.2: 40 % big 0.20-0.28 H, up 2.5-3.5 H/s, flung 1.8-2.8 H/s to either side of the
        /// path so the fist / ribbon do not hide them, a little backward).</summary>
        void Chip(Vector2 at, float back, float lean, bool burst)
        {
            bool big = Random.value < 0.4f;
            Vector2 side = BattlemageLook.Dir(back + 90f) * (Random.value < 0.5f ? -1f : 1f);
            Vector2 v = side * Random.Range(1.8f, 2.8f) * H + BattlemageLook.Dir(back) * Random.Range(0.4f, 0.9f) * H + new Vector2(0f, Random.Range(2.5f, 3.5f) * H);
            chips.Emit(HybridFxAssets.Point(at, new Vector2(0f, 0.06f * H)), HybridFxAssets.Vel(v), (big ? Random.Range(0.2f, 0.28f) : Random.Range(0.08f, 0.14f)) * H,
                       big ? new Color(0.5f, 0.24f, 0.18f, 0.95f) : new Color(0.75f, 0.38f, 0.24f, 0.95f), Random.Range(0.22f, 0.34f), Random.Range(0f, 360f), Random.Range(-360f, 360f));
        }

        /// <summary>The flight ended at `impact` (ground): the segments still missing up to the crush point erupt 20 ms apart, the friction
        /// stops; every segment cools on its own clock (SegmentDriver).</summary>
        public void End(Vector2 impact)
        {
            if (mode == Mode.None || driver == null || ended) return;
            ended = true;
            float hit = Vector2.Dot(impact - host.Anchor, dir);
            if (float.IsNaN(origin)) { line = impact; origin = hit - 0.9f * H; nextCentre = origin + 0.5f * SegLenH * H; }
            int i = 0;
            while (nextCentre <= hit - 0.25f * H && i < 8) Stamp(20f * i++);
            shadow.enabled = false;
        }

        /// <summary>Opens, flashes and cools every stamped segment on the skill clock (GameClock.Dt: a hit-stop holds it).</summary>
        sealed class SegmentDriver : MonoBehaviour
        {
            sealed class Seg { public MeshRenderer Hot, Cooled, Glow; public Vector2 C; public float Deg, Flip, Len, W, Age; }
            readonly List<Seg> segs = new List<Seg>(12);
            float life = 1f;

            public void Init(float lifeK) { life = lifeK; }

            public void Add(Transform parent, Vector2 c, float deg, float flip, float len, float w, int variant, float age)
            {
                var s = new Seg { C = c, Deg = deg, Flip = flip, Len = len, W = w, Age = age };
                s.Glow = Flat(parent, "CrackGlow", BattlemageLook.Fill(BattlemageLook.Blaze), 1);
                s.Hot = Flat(parent, "Crack", WizardMeteorKnuckleArt.Crack(variant, 0.45f), 3);
                s.Cooled = WizardMeteorKnuckleArt.HasCrack && life >= 1f ? Flat(parent, "CrackCooled", WizardMeteorKnuckleArt.Crack(WizardMeteorKnuckleArt.CrackCooled, 0f), 2) : null;
                segs.Add(s);
                Draw(s);
            }

            void Update()
            {
                float dt = GameClock.Dt * 1000f;
                for (int i = 0; i < segs.Count; i++) { segs[i].Age += dt; Draw(segs[i]); }
            }

            void Draw(Seg s)
            {
                bool on = FeelConfig.FxOn && s.Age >= 0f;
                // V4 follow-through: the segments cool 1.3x slower; short flights 0.55x the time
                float t = Mathf.Max(0f, s.Age) / life * (WizardMeteorKnucklePrinciples.FollowThrough ? 0.78f : 1f);
                float open = 1f - (1f - Mathf.Clamp01(t / 60f)) * (1f - Mathf.Clamp01(t / 60f));
                float k = Mathf.Lerp(0.6f, 1f, open);
                float hot = t < 350f ? 0.9f : 0.9f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(350f, 650f, t)));
                float glow = (t < 40f ? 0.55f : Mathf.Lerp(0.55f, 0.18f, Mathf.InverseLerp(40f, 200f, t))) * (hot / 0.9f);
                float cool = t < 450f ? 0.5f * Mathf.InverseLerp(250f, 450f, t) : 0.5f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(650f, 1100f, t)));
                Place(s.Hot, s.C, s.Len * k, s.W * k, s.Flip, s.Deg);
                Place(s.Glow, s.C, s.Len * 1.05f * k, s.W * 2.2f * k, 1f, s.Deg);
                LightSkillAssets.Set(s.Hot, hot); LightSkillAssets.Set(s.Glow, 0.5f * glow);
                s.Hot.enabled = on && hot > 0f; s.Glow.enabled = on && glow > 0f;
                if (s.Cooled != null)
                {
                    Place(s.Cooled, s.C, s.Len, s.W, s.Flip, s.Deg);
                    LightSkillAssets.Set(s.Cooled, cool);
                    s.Cooled.enabled = on && cool > 0f;
                }
            }
        }
    }
}
