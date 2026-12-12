using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 1 Cryo Punch V2 "Glacial Cannon Fist" (10/12/2026, user: "skill Cryo punch sửa lại hiệu ứng nhìn ko lực gì cả, bắn ra 1 cái tay đấm
    /// khổng lồ theo chiều ngang, khi va chạm sẽ nổ"; design + paintings ChatGPT, docs/reference/vfx-hybrid-recipe/cryo-punch-glass-vs-hybrid-chatgpt.md):
    ///  - charge (0 -> SkillTable release, 250 ms): RO3 gauntlet charge + painted crystal on the fist + ice shards sucked in;
    ///  - launch: painted launch burst at the gauntlet, cold-air aura round the caster (BattlemageColdAura), ground shock ring, small screen kick;
    ///  - flight (the real SkillBolt, speed / range untouched): ONE giant painted ice fist (HYBRID render), the painting of the nearest of 5 angles
    ///    (side / 3/4 front / front / 3/4 back / back, mirrored for the left half), knuckle front ON the bolt point, growing 0.65 -> 2.3 -> 2.2 H in
    ///    100 ms; drawn BEHIND the caster while it still overlaps them (it is longer than the gap); heavy painted frost ribbon, shed shards + mist;
    ///  - impact: WizardCryoPunchDetonation (fist squash, flipbook detonation, GLASS shards, shock waves, frost decal, 3 hit pulses, kick).
    /// Timing from the SkillTable flight / hit only. Crowd LOD from the ClericLightFx host (rule 12).
    /// </summary>
    public sealed class WizardCryoPunchHybridFx : ISkillBoltArt
    {
        static float H { get { return BattlemageLook.H; } }
        const float LiftH = 0.62f;

        readonly SkillContext ctx;
        readonly SkillEffect fx;
        readonly ClericLightFx host;
        readonly Transform root, tail;
        readonly MeshRenderer head;
        readonly TrailRenderer ribbon;
        readonly HybridFxEmitter shed, mist;
        readonly Vector2 start;
        readonly float dim;
        readonly Vector2 flightDir;
        readonly float contact;                      // predicted distance from the bolt start to the first monster contact
        float fit = 1f;                              // fist size factor that fits the gap to the target (per view)
        int view = -1;
        float nextShard, nextMist, edge, angle;
        bool mirror;
        Vector2 lastPos, screenDir = Vector2.right;

        public static void Cast(SkillContext ctx)
        {
            Vector2 fist = WizardGauntletChargeFx.Play(ctx, BattlemageLook.Cryo, 0.55f, 10);
            float release = Mathf.Max(120f, WizardGauntletChargeFx.ReleaseMs(ctx.Def));
            var fx = ClericLightFx.Create("BmCryoCast", ctx.Feet, ctx.Body.Hero, release + 200f, ClericLightFx.DimFor(ctx.Body.Hero, null));
            Vector2 at = fist - ctx.Feet;
            // ChatGPT V2 charge: glow 0.30 H -> packed to 0.55 H by 230 ms, shrinks to 0.22 H with a white flash in the last 20 ms
            fx.Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.IceShard0 + 1), ClericLightFx.Band.Front, false, 0f, release, 0.3f * H, 0.55f * H, 0.3f * H, 0.55f * H, 0.9f, at, 6).Env(80f, 30f)
              .Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.Sparkle), ClericLightFx.Band.Front, false, release - 25f, release + 60f, 0.22f * H, 0.5f * H, 0.22f * H, 0.5f * H, 1f, at, 7).Pop(40f);
            // ChatGPT r2 review: the fist FORMS at the gauntlet 220-250 ms (0.35 -> 0.65 H), so the 4-6 frame flight is not its first sight
            float sdeg = HybridFxAssets.ScreenAngle(ctx.Feet, ctx.Dir), turn;
            bool mirror;
            int view = WizardCryoPunchArt.View(sdeg, out mirror, out turn);
            float q0 = 0.35f / 0.55f * H, q1 = 0.65f / 0.55f * H, sx = mirror ? -1f : 1f;  // painted fist ~0.55 of its quad high
            fx.Upright(WizardCryoPunchArt.FistLook(view), ClericLightFx.Band.Front, false, release - 30f, release + 8f, q0 * sx, q1 * sx, q0, q1, 1f,
                       at + BattlemageLook.Dir(sdeg) * 0.25f * H, 8).Turn(turn).Env(10f, 6f);
            var shards = new HybridFxEmitter(fx, "CastShards", BattlemageHybridArt.IceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards, HybridFxEmitter.Anim.Pick);
            fx.At(80f, f =>
            {
                int n = f.Count(10);                                                   // 8-12 shards sucked into the gauntlet over 80-180 ms
                for (int i = 0; i < n; i++)
                {
                    float a = i * 360f / n + Random.Range(-15f, 15f), r = Random.Range(0.45f, 0.7f) * H;
                    Vector2 off = BattlemageLook.Dir(a) * r;
                    shards.Emit(HybridFxAssets.Point(f.Anchor, at + off), HybridFxAssets.Vel(-off / 0.12f), Random.Range(0.06f, 0.12f) * H, Color.white, 0.12f, 90f - a);
                }
            });
        }

        public WizardCryoPunchHybridFx(SkillContext ctx, SkillEffect e, Vector2 pos, Vector2 dir)
        {
            this.ctx = ctx; fx = e; start = lastPos = pos; flightDir = dir.sqrMagnitude > 0f ? dir.normalized : Vector2.left;
            contact = PredictContact(ctx, e, pos, flightDir);
            screenDir = ScreenDir(pos, flightDir);       // r4: the first frame used the default (right) and drew the fist backwards for one frame
            // r1 capture: the target stood ~1 H past the bolt start, a 3 H fist could only show behind the caster for 4 frames. The fist now
            // stands fully in FRONT of the gauntlet from the release and rides to the contact; a close target gets a smaller fist (>= 0.82)
            dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            float flight = e.Range * ctx.Units / Mathf.Max(1f, e.Speed * ctx.Units) * 1000f;
            host = ClericLightFx.Create("BmCryoFist", pos, null, flight + 1400f, dim);
            root = new GameObject("CryoFist").transform;
            root.SetParent(host.transform, false);
            head = LightSkillAssets.Quad(root, "Fist", WizardCryoPunchArt.FistLook(WizardCryoPunchArt.Side), false, FeelConfig.FxOrder - 12);
            tail = new GameObject("Tail").transform;
            tail.SetParent(root, false);
            // ChatGPT V2 trail: ribbon 1.8-2.4 H long, 0.85 H wide at the root, 100-130 ms
            ribbon = HybridRibbonTrail.Make(tail, BattlemageHybridArt.TrailV2(2), 0.85f * H, 0.12f, new Color(1f, 1f, 1f, 0.85f), new Color(0.5f, 0.85f, 1f), host.Lod);
            shed = new HybridFxEmitter(host, "Shed", BattlemageHybridArt.IceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Stretch, 60f, 1.2f, orderOffset: 4, max: 24);
            mist = new HybridFxEmitter(host, "Mist", BattlemageHybridArt.IceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.FrostMist, 1, HybridFxEmitter.Anim.Pick, grow: true, orderOffset: -6, max: 16);
            Launch(pos, dir);
            Tick(pos, dir);
            if (ribbon != null) ribbon.Clear();
        }

        /// <summary>Release frame at the gauntlet: painted launch burst, ground shock ring, cold-air aura round the caster, kick (own cast only).</summary>
        void Launch(Vector2 pos, Vector2 dir)
        {
            float deg = HybridFxAssets.ScreenAngle(pos, dir);
            Vector2 feet = ctx.Feet, at = HeroFx.WizardFist(feet, ctx.Dir) - feet;
            var fx = ClericLightFx.Create("BmCryoLaunch", feet, ctx.Body.Hero, 400f, dim);
            fx.Upright(WizardCryoPunchArt.Fist(WizardCryoPunchArt.LaunchBurst), ClericLightFx.Band.Front, false, 0f, 110f, 0.7f * H, 1.25f * H, 0.7f * H, 1.25f * H, 1f, at + BattlemageLook.Dir(deg) * 0.35f * H, 8)
                .Turn(deg).Env(0f, 60f)
              .Ground(BattlemageHybridArt.IceCell(BattlemageHybridArt.IceRing, 0.8f), 0f, 180f, 0.4f * H, 1.5f * H, 0.85f, ClericLightFx.Squash, 0f, 5).Env(0f, 90f);
            BattlemageColdAura.Play(ctx);
            if (ctx.Body.IsLocal) CameraFollow.Kick(2.5f, 85f);                     // ChatGPT V2: 2.5 px kick at the launch, no hit-stop
        }

        public void Tick(Vector2 pos, Vector2 dir)
        {
            if (root == null) return;
            if ((pos - lastPos).sqrMagnitude > 0.01f) screenDir = ScreenDir(pos, dir);
            lastPos = pos;
            angle = Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg;
            float turn;
            int v = WizardCryoPunchArt.View(angle, out mirror, out turn);
            if (v != view) { view = v; head.sharedMaterial = WizardCryoPunchArt.FistLook(v); }
            fit = Mathf.Clamp(0.85f * (contact + 4f) / (WizardCryoPunchArt.LenK[v] * WizardCryoPunchArt.ViewEdgeH[v] * H), 0.82f, 1f);
            float age = host.AgeMs, grow = Grow(age);
            edge = WizardCryoPunchArt.ViewEdgeH[v] * H * grow * fit;
            // visual knuckle: rides the last TravelK of the gap (same on screen for every view) and lands exactly on the contact point
            // 10/12 user: "sao hướng top và down cryo punch bay có vẻ nhanh hơn hướng ngang nhỉ". The knuckle used to start at the fist's own ground
            // length (lenFit - 4, never behind len - 4): the long side painting (~3 H) started AT a close target and barely moved, the short
            // front / back paintings (~1.3 H) started near the caster and rode 15-20 u. Now every view rides the same SCREEN distance in the same
            // time: TravelK of the gap, divided by how long a ground unit of this flight looks on screen (vertical flights are foreshortened).
            // The ride starts no closer than 0.8 of the fist's own ground length (its tail stays at the caster, not behind their back: a first try
            // that let the side fist start at 55 % of a close gap hid the caster behind it), so with a close target it ends past the contact
            // like the approved r4 picture; the detonation still plays at the real contact point.
            float u = Mathf.Clamp01((pos - start).magnitude / Mathf.Max(1f, contact));
            float travel = TravelK * contact / ScreenScale(start, flightDir);
            float lenFit = WizardCryoPunchArt.LenK[v] * WizardCryoPunchArt.ViewEdgeH[v] * H * fit;
            float from = Mathf.Max(contact - travel, 0.8f * lenFit - 4f);
            Vector2 boltPos = pos;
            pos = start + flightDir * Mathf.Lerp(from, from + travel, u);
            LogTravel(boltPos, pos, v, age);
            // knuckle front on the bolt point: the quad centre sits back along the flight on screen, lifted off the ground
            Vector2 centre = new Vector2(0f, LiftH * H * Mathf.Lerp(0.6f, 1f, grow)) - screenDir * WizardCryoPunchArt.KnuckleK[v] * edge;
            root.position = HybridFxAssets.Point(pos, centre);
            head.transform.rotation = HybridFxAssets.Billboard(turn);
            // r4 review P1.1: the back view (aim up) read as a crystal spike: 13 % wider, 10 % shorter, a little dimmer, no ribbon for 50 ms
            float sx = v == WizardCryoPunchArt.Up ? 1.13f : 1f, sy = v == WizardCryoPunchArt.Up ? 0.9f : 1f;
            head.transform.localScale = new Vector3((mirror ? -edge : edge) * sx, edge * sy, 1f);
            tail.position = HybridFxAssets.Point(pos, centre + screenDir * 0.1f * edge);
            bool on = FeelConfig.FxOn;
            head.enabled = on;
            LightSkillAssets.Set(head, (dim >= 0.99f ? 1f : dim >= 0.6f ? 0.85f : 0.6f) * Mathf.Lerp(0.85f, 1f, Mathf.Clamp01(age / 50f)) * (v == WizardCryoPunchArt.Up ? 0.8f : 1f)); // r5 review: back view body emission 0.8x
            // longer than the gap to the caster: behind them until the tail has left their body (ChatGPT V2: the caster always reads)
            int order = Overlapping(pos) ? GameConfig.OrderBase(ctx.Body.Hero.Position.y) - 3 : FeelConfig.FxOrder - 12;
            head.sortingOrder = order;
            if (ribbon != null) { ribbon.emitting = on && (v != WizardCryoPunchArt.Up || age > 50f); ribbon.sortingOrder = order - 2; }
            Shed(pos, age);
            if (on && v == WizardCryoPunchArt.Up) DimLabelsUnder();
        }

        /// <summary>
        /// ChatGPT r5 P1 (10/12/2026): aimed up at a monster right behind the caster's head, its "Lv.N Name" cut across the knuckles in the 33-50 ms
        /// flight frames. Monster names whose text overlaps the fist on screen drop to 35 % (HP bar kept) while it flies, back 50 ms after it is gone.
        /// </summary>
        void DimLabelsUnder()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Bounds b = head.bounds;
            Vector3 p0 = cam.WorldToScreenPoint(b.min), p1 = cam.WorldToScreenPoint(b.max);
            Rect fist = Rect.MinMaxRect(Mathf.Min(p0.x, p1.x), Screen.height - Mathf.Max(p0.y, p1.y), Mathf.Max(p0.x, p1.x), Screen.height - Mathf.Min(p0.y, p1.y));
            var all = Monster.All;
            for (int i = 0; i < all.Count; i++)
            {
                Monster m = all[i];
                if (m != null && m.RoFootLabelScreenRects(cam, out Rect tab, out _, out _) && tab.Overlaps(fist)) m.DimRoName(Time.time + 0.05f);
            }
        }

        /// <summary>Share of the gap to the contact the knuckle visibly rides (on screen, every view the same).</summary>
        const float TravelK = 0.45f;

        /// <summary>Screen length of a ground step along `dir` over the same step to the screen right (1 on the flat view, ~0.85 straight up / down on 2.5D).</summary>
        static float ScreenScale(Vector2 at, Vector2 dir)
        {
            Camera cam = Camera.main;
            if (!ClericLightFx.Deep || cam == null) return 1f;
            Vector3 a = cam.WorldToScreenPoint(new Vector3(at.x, at.y, 0f));
            float along = ((Vector2)(cam.WorldToScreenPoint(new Vector3(at.x + dir.x * 8f, at.y + dir.y * 8f, 0f)) - a)).magnitude;
            float right = ((Vector2)(cam.WorldToScreenPoint(new Vector3(at.x + 8f, at.y, 0f)) - a)).magnitude;
            return right > 0.01f ? Mathf.Clamp(along / right, 0.4f, 1.5f) : 1f;
        }

        /// <summary>Batch captures only: knuckle screen point per frame, new ride vs the old one (lenFit start), for the per-direction speed check.</summary>
        void LogTravel(Vector2 boltPos, Vector2 knuckle, int v, float age)
        {
            if (ReleaseBuild.IsRelease || !Application.isBatchMode) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            float len = WizardCryoPunchArt.LenK[v] * edge, lenFit = WizardCryoPunchArt.LenK[v] * WizardCryoPunchArt.ViewEdgeH[v] * H * fit * 0.9f;
            float u = Mathf.Clamp01((boltPos - start).magnitude / Mathf.Max(1f, contact));
            Vector2 old = start + flightDir * Mathf.Max(len - 4f, Mathf.Lerp(lenFit - 4f, contact, u));
            Vector3 a = cam.WorldToScreenPoint(new Vector3(knuckle.x, knuckle.y, 0f)), b = cam.WorldToScreenPoint(new Vector3(old.x, old.y, 0f));
            Debug.Log("[cryo-fist] view " + v + " age " + age.ToString("0") + " contact " + contact.ToString("0.0") + " new " + a.x.ToString("0") + "," + a.y.ToString("0")
                      + " old " + b.x.ToString("0") + "," + b.y.ToString("0"));
        }

        /// <summary>Distance from the bolt start to where SkillBolt will first touch a live monster box (same circle test, 2 u steps),
        /// the full range when nothing is in the way (client proxies on a replay: same picture).</summary>
        static float PredictContact(SkillContext ctx, SkillEffect e, Vector2 from, Vector2 dir)
        {
            float range = e.Range * ctx.Units, r = Mathf.Max(0.5f, e.Width) * ctx.Units * 0.5f;
            var all = Monster.All;
            for (float d = 0f; d < range; d += 2f)
            {
                Vector2 p = from + dir * d;
                for (int i = 0; i < all.Count; i++)
                {
                    Monster m = all[i];
                    if (m == null || m.IsDying) continue;
                    Rect b = m.Box;
                    if (SkillGeometry.InCircle(p.x, p.y, r, b.xMin, b.yMin, b.xMax, b.yMax)) return Mathf.Max(4f, d);
                }
            }
            return range;
        }

        bool Overlapping(Vector2 pos)
        {
            HeroController hero = ctx.Body.Hero;
            if (hero == null) return false;
            float behind = (pos - hero.Position).magnitude;                          // knuckle -> caster's feet on the ground
            return behind < 0.92f * edge + 0.3f * H;
        }

        /// <summary>ChatGPT r2 review: the fist already formed at the gauntlet (Cast, 220-250 ms), so the flight starts at 80 % and is full 17 ms
        /// later (+5 % overshoot at 33 ms): the real flight is only 4-6 frames.</summary>
        static float Grow(float ms)
        {
            if (ms < 17f) return Mathf.Lerp(0.8f, 1f, ms / 17f);
            if (ms < 33f) return Mathf.Lerp(1f, 1.05f, (ms - 17f) / 16f);
            return Mathf.Lerp(1.05f, 1f, Mathf.Clamp01((ms - 33f) / 30f));
        }

        /// <summary>Unit flight direction as seen on screen (picture plane: x right, y up).</summary>
        static Vector2 ScreenDir(Vector2 at, Vector2 dir)
        {
            float a = HybridFxAssets.ScreenAngle(at, dir) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>ChatGPT V2 trail particles: 30-40 shards / s (0.10-0.22 H, stretched along the flight), 12 mist puffs / s (alpha 0.18-0.28).</summary>
        void Shed(Vector2 pos, float age)
        {
            Vector2 mid = new Vector2(0f, LiftH * H) - screenDir * 0.5f * edge;
            if (age >= nextShard)
            {
                nextShard = age + 28f;
                if (host.Count(1) > 0)
                {
                    float back = angle + 180f + Random.Range(-30f, 30f);
                    Vector2 jitter = new Vector2(-screenDir.y, screenDir.x) * Random.Range(-0.35f, 0.35f) * edge * 0.5f;
                    shed.Emit(HybridFxAssets.Point(pos, mid + jitter), HybridFxAssets.Vel(BattlemageLook.Dir(back) * Random.Range(30f, 60f)), Random.Range(0.1f, 0.22f) * H, Color.white,
                              Random.Range(0.14f, 0.24f), 0f, 0f);
                }
            }
            if (age >= nextMist)
            {
                nextMist = age + 80f;
                if (host.Count(1) > 0)
                    mist.Emit(HybridFxAssets.Point(pos, mid), HybridFxAssets.Vel(BattlemageLook.Dir(angle + 180f) * 12f), Random.Range(0.5f, 0.8f) * H, new Color(0.9f, 0.97f, 1f, Random.Range(0.18f, 0.28f)),
                              Random.Range(0.3f, 0.4f), Random.Range(0f, 360f), Random.Range(-40f, 40f));
            }
        }

        public void Hit(Vector2 at) { }

        public void End(Vector2 pos, bool hit, bool blast)
        {
            if (root == null) return;
            if (ribbon != null) ribbon.emitting = false;
            // ChatGPT V2: the fist squashes on contact (length 72 %, height 110 %) for ~20 ms, then the detonation takes over
            float e = edge > 0f ? edge : WizardCryoPunchArt.ViewEdgeH[0] * H;
            head.transform.localScale = new Vector3((mirror ? -e : e) * (view == WizardCryoPunchArt.Side ? 0.72f : 0.9f), e * 1.1f, 1f);
            head.sortingOrder = FeelConfig.FxOrder - 12;
            MeshRenderer h = head;
            host.At(host.AgeMs + 22f, f => { if (h != null) h.enabled = false; });
            WizardCryoPunchDetonation.Play(ctx, fx, pos, screenDir, dim, hit, blast);
            Object.Destroy(root.gameObject, 0.5f);                                    // the ribbon fades out behind the last point
        }
    }
}
