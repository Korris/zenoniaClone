using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 2 Meteor Knuckle V2.2 "Volcanic Titan Fist" (11/12/2026; user: "nhìn ko lực ... nhàm chán ... độ giựt màn hình chả có gì", "từ lúc nó chưởng
    /// cục lửa ra là đã ko hầm hố rồi", "skill tên knuckle mà ... chả liên quan"; design + paintings ChatGPT, docs/reference/vfx-hybrid-recipe/meteor-knuckle-v2-chatgpt.md).
    ///  - charge + launch: WizardMeteorKnuckleLaunch (fist forms on the gauntlet, muzzle blast, pressure rings, release camera recoil 8 px);
    ///  - flight (the real SkillBolt, speed / range untouched): ONE giant painted molten-rock FIST (nearest of 5 painted angles, mirrored for the left
    ///    half, knuckles leading), ~1.85 x 1.35 H side-on, >= 90 % size on the first frame, launch stretch along the flight 0.9 -> 1.22 (17 ms) -> 1.15
    ///    (33) -> 1 (60) and 0.85 -> 0.95 -> 1.05 -> 1 across, then +-4 % pulse, +-3 deg wobble; heat halo 1.8 H; painted flame ribbon 0.85 H / 275 ms +
    ///    hot core streak 0.22 H / 100 ms; hot smoke 24 / s (max 12), embers 36 / s (max 16), magma chips 12 / s (max 6), speed lines 30 / s;
    ///    drawn behind the caster while it still overlaps them (it is bigger than the usual gap);
    ///  - impact: WizardMeteorKnuckleImpact (fist crush 75 % / 115 %, flash, MK02 explosion, shockwave, shrapnel, smoke, scorch, impact camera).
    /// V3.2 "Volcanic Groundbreaker" (11/12/2026, user "ok làm v3 kiểu này"; ChatGPT 8.7 -> 9.2 -> 9.5 FINAL; on when the MK11 crack art is in,
    /// WizardMeteorKnuckleArt.V3): punch tilted 30 deg down, fist x0.8 skimming the ground (belly 0.08 -> 0.04 H above it from the first frame,
    /// knuckles 20 deg down), lava crack + friction fire + contact shadow + chips (WizardMeteorKnuckleGroundTrail), ground crush 12 deg down,
    /// star fracture + vertical impact kick 7 px. Same SkillBolt / SkillTable (no server change). V2.4 chest-high flight when MK11 is missing.
    /// Timing from the SkillTable flight / hit only. Crowd LOD from the ClericLightFx host (rule 12).
    /// </summary>
    public sealed class WizardMeteorKnuckleHybridFx : ISkillBoltArt
    {
        static float H { get { return BattlemageLook.H; } }
        const float LiftH = 0.6f, TravelK = 0.75f;

        readonly SkillContext ctx;
        readonly SkillEffect fx;
        readonly ClericLightFx host;
        readonly Transform root, tail;
        readonly MeshRenderer head, halo;
        readonly TrailRenderer ribbon, core;
        readonly HybridFxEmitter smoke, embers, chips, lines;
        readonly Vector2 start, flightDir;
        readonly float dim, contact;
        int view = -1;
        float edge, angle, maxDist, nextSmoke, nextEmber, nextChip, nextLine;
        bool mirror, tight, vertical;
        MeshRenderer tongueL, tongueR;
        float flightMs, curTurn;
        Vector2 lastPos, screenDir = Vector2.right;
        // V3 "Volcanic Groundbreaker" (WizardMeteorKnuckleArt.V3): the fist skims the ground (0.05-0.1 H gap under it, tilted 15-25 deg down)
        // and carves a lava crack (WizardMeteorKnuckleGroundTrail); V2.4 chest-high flight otherwise
        readonly bool v3;
        readonly WizardMeteorKnuckleGroundTrail trail;
        const float V3GapH = 0.08f, V3TiltDeg = 20f, V3LaunchTiltDeg = 30f, V3DropH = 0.22f, V3DropMs = 45f, V3FistK = 0.8f;
        static readonly Vector2 Sink = new Vector2(0f, -6f);                   // SkillBolt flies at feet + 6: the ground line under the bolt

        public static void Cast(SkillContext ctx) { WizardMeteorKnuckleLaunch.Charge(ctx); }

        public WizardMeteorKnuckleHybridFx(SkillContext ctx, SkillEffect e, Vector2 pos, Vector2 dir)
        {
            this.ctx = ctx; fx = e; start = lastPos = pos; flightDir = dir.sqrMagnitude > 0f ? dir.normalized : Vector2.left;
            contact = WizardMeteorKnuckleImpact.PredictContact(ctx, e, pos, flightDir);
            screenDir = ScreenDir(pos, flightDir);
            dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            float flight = e.Range * ctx.Units / Mathf.Max(1f, e.Speed * ctx.Units) * 1000f;
            flightMs = contact / Mathf.Max(1f, e.Speed * ctx.Units) * 1000f;
            host = ClericLightFx.Create("BmMeteorFist", pos, null, flight + 1900f, dim);   // V4: + the slower crack cooling (follow-through)
            v3 = WizardMeteorKnuckleArt.V3;
            if (v3) trail = new WizardMeteorKnuckleGroundTrail(host, flightDir, screenDir, flightMs);
            root = new GameObject("MeteorFist").transform;
            root.SetParent(host.transform, false);
            halo = LightSkillAssets.Quad(root, "Halo", BattlemageLook.Flash(BattlemageLook.Blaze), false, FeelConfig.FxOrder - 13);
            head = LightSkillAssets.Quad(root, "Fist", WizardMeteorKnuckleArt.Fist(WizardMeteorKnuckleArt.Side), false, FeelConfig.FxOrder - 12);
            tongueL = LightSkillAssets.Quad(root, "TongueL", BattlemageHybridArt.FireCell(BattlemageHybridArt.Wisp0, 0.35f), false, FeelConfig.FxOrder - 14);
            tongueR = LightSkillAssets.Quad(root, "TongueR", BattlemageHybridArt.FireCell(BattlemageHybridArt.Wisp0 + 1, 0.35f), false, FeelConfig.FxOrder - 14);
            tail = new GameObject("Tail").transform;
            tail.SetParent(root, false);
            vertical = Mathf.Abs(ScreenDir(pos, flightDir).y) > 0.7f;          // r6 review P1.1: shot up / down, the fist body hides its own tail
            ribbon = HybridRibbonTrail.Make(tail, BattlemageHybridArt.FireStrip, (vertical ? 0.85f : v3 ? 0.65f : 0.7f) * H, vertical ? 0.28f : 0.24f,
                new Color(1f, 1f, 1f, vertical ? 0.95f : 0.9f), new Color(1f, 0.55f, 0.25f), host.Lod);
            core = host.Lod == FxTier.Own ? HybridRibbonTrail.Make(tail, ClericLightLook.Trail(BattlemageLook.Blaze), 0.22f * H, 0.1f, new Color(1f, 0.97f, 0.8f, 0.95f), new Color(1f, 0.75f, 0.3f), host.Lod, 1) : null;
            smoke = new HybridFxEmitter(host, "Wake", WizardMeteorKnuckleArt.SmokeSheet, BattlemageHybridArt.Grid, WizardMeteorKnuckleArt.SmokeFirst(1), WizardMeteorKnuckleArt.SmokeCount,
                HybridFxEmitter.Anim.Pick, grow: true, orderOffset: -6, max: 12);
            embers = new HybridFxEmitter(host, "Embers", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Ember0, BattlemageHybridArt.Embers,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Stretch, 0f, 1.5f, orderOffset: 4, max: 16);
            chips = new HybridFxEmitter(host, "Chips", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Wisp0, BattlemageHybridArt.Wisps,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 40f, 1f, orderOffset: 3, max: 6);
            lines = new HybridFxEmitter(host, "SpeedLines", BattlemageHybridArt.FireSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Ember0 + 1, 1,
                HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Stretch, orderOffset: 5, max: 8);
            Tick(pos, dir);
            // r3: a close target puts the giant fist over the caster (sorted at the caster - 3): the muzzle blast / pressure rings then sort under
            // it too, else the upright rings sit on the knuckles like a portal (r2 capture, right 350-367 ms)
            HeroController me = ctx.Body.Hero;
            int under = me != null && Overlapping(start) ? GameConfig.OrderBase(me.Position.y) - 25 : int.MinValue;
            // r4 review P0.2: point-blank shot upward (flight <= 50 ms): lighter muzzle / rings / backblast / flash around the caster's head
            tight = screenDir.y > 0.5f && flightMs <= 50f;
            float launchDeg = Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg;
            if (v3) launchDeg = Tilted(launchDeg, V3LaunchTiltDeg);           // V3 phase B: the punch goes 25-35 deg DOWN into the ground
            WizardMeteorKnuckleLaunch.Launch(ctx, launchDeg, dim, under, tight, v3);
            if (ribbon != null) ribbon.Clear();
            if (core != null) core.Clear();
            Vector2 mid = new Vector2(0f, v3 ? 0.35f * H : LiftH * H) - screenDir * 0.5f * edge;   // close range: a first puff + embers right away (ChatGPT V2.1 section 7)
            if (v3) pos += Sink;
            smoke.Burst(2, pos, mid, angle + 180f, 30f, 0.4f * H, 0.8f * H, 0.35f * H, 0.6f * H, new Color(1f, 1f, 1f, 0.35f), 0.28f, 0.42f, 120f);
            embers.Burst(4, pos, mid, angle + 180f, 25f, 1.5f * H, 3f * H, 0.05f * H, 0.12f * H, Color.white, 0.12f, 0.25f, 0f, true);
        }

        public void Tick(Vector2 pos, Vector2 dir)
        {
            if (root == null) return;
            if ((pos - lastPos).sqrMagnitude > 0.01f) screenDir = ScreenDir(pos, dir);
            lastPos = pos;
            angle = Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg;
            float turn, age = host.AgeMs;
            int v = WizardMeteorKnuckleArt.View(v3 ? Tilted(angle, V3TiltDeg) : angle, out mirror, out turn);   // V3: knuckles tilted down at the ground
            if (v != view) { view = v; head.sharedMaterial = WizardMeteorKnuckleArt.Fist(v); }
            float fit = Mathf.Clamp(0.9f * (contact + 4f) / (0.67f * WizardMeteorKnuckleArt.ViewEdgeH[v] * H), 0.8f, 1f); // a very close target: a slightly smaller fist
            edge = WizardMeteorKnuckleArt.ViewEdgeH[v] * H * fit * (v3 ? V3FistK : 1f);   // V3: 0.8 (storyboard: the skimming fist is lower than the caster)
            float pulse = 1f + 0.04f * Mathf.Sin(age * 0.045f), wob = 3f * Mathf.Sin(age * 0.06f);
            // the knuckles land on the contact point; never start behind the caster's back (Cryo Punch rule). r4: start just clear of the caster
            // (>= 1 - TravelK of the gap) instead of 55 % along, so the fist covers most of the gap (r3: 45 % speed = floating, "no force"),
            // and ram in: u (0.6 + 0.4 u) ends 1.4x faster than it starts
            float dist = (pos - start).magnitude, u = Mathf.Clamp01(dist / Mathf.Max(1f, contact));
            Vector2 s = Stretch(age, flightMs >= 100f ? u : 0.5f);
            float len = 0.67f * edge;
            float from = Mathf.Min(contact, Mathf.Max((1f - TravelK) * contact, 0.8f * len - 4f)), travel = contact - from;
            if (flightMs >= 100f) u *= 0.85f + 0.15f * u;                     // r6 review P1.2: 0.85x -> 1.15x (0.6 / 1.4 held the fist at the gauntlet); short flights linear
            // r2: the bolt flew past the predicted contact (the monster moved / died, a box the bolt does not test): keep riding the real bolt
            // instead of parking at the predicted point while the blast later pops up far away (down capture r1)
            pos = start + flightDir * (Mathf.Lerp(from, from + travel, u) + Mathf.Max(0f, dist - contact));
            maxDist = dist;
            // V3: on the ground line, the fist's belly 0.05-0.1 H above it from the very first frame (storyboard gap: it must not fly chest-high
            // first); it drops the last 0.22 H in 45 ms out of the downward punch
            Vector2 at = v3 ? pos + Sink : pos;
            float lift = v3 ? Mathf.Lerp(V3GapH, 0.04f, Mathf.Clamp01((age - V3DropMs) / 30f)) * H + 0.19f * edge * pulse * s.y + V3DropH * H * (1f - Mathf.Clamp01(age / V3DropMs)) : LiftH * H;
            Vector2 centre = new Vector2(0f, lift) - screenDir * WizardMeteorKnuckleArt.KnuckleK[v] * edge * s.x;
            root.position = HybridFxAssets.Point(at, centre);
            head.transform.rotation = HybridFxAssets.Billboard(turn + wob);
            curTurn = turn;
            // stretch along the flight on screen: the side / diagonal paintings run along quad x, the front / back ones along quad y
            bool lengthwise = v != WizardMeteorKnuckleArt.Down && v != WizardMeteorKnuckleArt.Up;
            float qx = edge * pulse * (lengthwise ? s.x : s.y), qy = edge * pulse * (lengthwise ? s.y : s.x);
            head.transform.localScale = new Vector3(mirror ? -qx : qx, qy, 1f);
            halo.transform.rotation = HybridFxAssets.Billboard(age * 0.15f);
            halo.transform.localScale = new Vector3(1.8f * H * pulse, 1.8f * H * pulse, 1f);
            tail.position = HybridFxAssets.Point(at, centre - screenDir * 0.12f * edge);
            bool on = FeelConfig.FxOn;
            head.enabled = on; halo.enabled = on;
            Tongues(at, centre, edge, age, on);
            float a = dim >= 0.99f ? 1f : dim >= 0.6f ? 0.85f : 0.6f;
            LightSkillAssets.Set(head, a);
            LightSkillAssets.Set(halo, a * 0.22f);
            int order = Overlapping(pos) ? GameConfig.OrderBase(ctx.Body.Hero.Position.y) - 3 : FeelConfig.FxOrder - 12;
            head.sortingOrder = order; halo.sortingOrder = order - 1;
            if (tongueL != null) { tongueL.sortingOrder = order - 2; tongueR.sortingOrder = order - 2; }
            if (ribbon != null) { ribbon.emitting = on; ribbon.sortingOrder = order - 3; }
            if (core != null) { core.emitting = on; core.sortingOrder = order - 2; }
            Shed(at, v3 ? 0.3f * H : LiftH * H, age);
            if (trail != null) trail.Tick(at, 0.67f * edge, ctx.Body.Hero != null ? ctx.Body.Hero.Position : start + Sink, screenDir, age);
        }

        /// <summary>V3: screen angle `deg` turned `by` deg toward the ground (down the screen), scaled by how sideways the punch is.</summary>
        static float Tilted(float deg, float by)
        {
            float c = Mathf.Cos(deg * Mathf.Deg2Rad);
            return deg + (c >= 0f ? -1f : 1f) * by * Mathf.Abs(c);
        }

        /// <summary>r6 review P1.1: shot up / down only, two painted flame tongues (0.3-0.45 H, alpha 0.7-0.85) hug the fist's sides and trail
        /// against the flight, behind the magma; flickering in length so they read as fire, not ears.</summary>
        void Tongues(Vector2 pos, Vector2 centre, float e, float age, bool on)
        {
            if (tongueL == null) return;
            bool show = on && vertical;
            tongueL.enabled = show; tongueR.enabled = show;
            if (!show) return;
            Vector2 side = new Vector2(-screenDir.y, screenDir.x);
            float back = angle + 180f;
            for (int i = 0; i < 2; i++)
            {
                MeshRenderer r = i == 0 ? tongueL : tongueR;
                float sgn = i == 0 ? -1f : 1f, flick = 1f + 0.12f * Mathf.Sin(age * 0.05f + i * 2.1f);
                float len = Mathf.Lerp(0.3f, 0.45f, 0.5f + 0.5f * Mathf.Sin(age * 0.031f + i)) * H * flick;
                Vector2 off = centre + side * sgn * 0.3f * e - screenDir * 0.12f * e;
                r.transform.position = HybridFxAssets.Point(pos, off);
                r.transform.rotation = HybridFxAssets.Billboard(back - 90f + sgn * 12f);
                r.transform.localScale = new Vector3(0.55f * len, len, 1f);
                LightSkillAssets.Set(r, 0.78f);
            }
        }

        /// <summary>ChatGPT V2.1 5.4 launch stretch (along, across): 0 ms 0.90 / 0.85, 17 ms 1.22 / 0.95, 33 ms 1.15 / 1.05, 60 ms 1 / 1. Starts at
        /// >= 90 % size (the fist already formed on the gauntlet).</summary>
        /// V4 Squash &amp; Stretch (WizardMeteorKnucklePrinciples): the launch snap is stronger (1.32 / 0.82) and the cruise keeps a stretch that
        /// grows with the speed (the fist rams in: 1.08 -> 1.2 along, volume kept across). Off: no stretch at all.
        static Vector2 Stretch(float ms, float u)
        {
            if (!WizardMeteorKnucklePrinciples.SquashStretch) return Vector2.one;
            float along = 1.08f + 0.12f * u;
            Vector2 cruise = new Vector2(along, 1f / Mathf.Sqrt(along));
            if (ms < 17f) { float t = Ease(ms / 17f); return new Vector2(Mathf.Lerp(0.9f, 1.32f, t), Mathf.Lerp(0.95f, 0.82f, t)); }
            if (ms < 40f) { float t = Ease((ms - 17f) / 23f); return new Vector2(Mathf.Lerp(1.32f, 1.12f, t), Mathf.Lerp(0.82f, 1.0f, t)); }
            if (ms < 75f) { float t = Ease((ms - 40f) / 35f); return Vector2.Lerp(new Vector2(1.12f, 1.0f), cruise, t); }
            return cruise;
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }

        bool Overlapping(Vector2 pos)
        {
            HeroController hero = ctx.Body.Hero;
            return hero != null && (pos - hero.Position).magnitude < 0.75f * edge + 0.3f * H;
        }

        static Vector2 ScreenDir(Vector2 at, Vector2 dir)
        {
            float a = HybridFxAssets.ScreenAngle(at, dir) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>Flight particles at ChatGPT V2.1 rates: smoke 24 / s (0.35-0.6 H, alpha 0.35, 0.45-0.65 H behind the fist), embers 36 / s,
        /// magma chips 12 / s (darker flame tongues), speed lines 30 / s off the axis (0.45-0.85 H). Counts thinned by the crowd LOD.</summary>
        void Shed(Vector2 pos, float liftUnits, float age)
        {
            Vector2 lift = new Vector2(0f, liftUnits), side = new Vector2(-screenDir.y, screenDir.x);
            float back = angle + 180f;
            if (age >= nextSmoke && host.Lod != FxTier.Far)
            {
                nextSmoke = age + 36f;
                if (host.Count(1) > 0)
                    smoke.Emit(HybridFxAssets.Point(pos, lift - screenDir * Random.Range(0.45f, 0.65f) * H + side * Random.Range(-0.15f, 0.15f) * H),
                               HybridFxAssets.Vel(BattlemageLook.Dir(back) * 0.3f * H + new Vector2(0f, Random.Range(0.35f, 0.65f) * H)), Random.Range(0.4f, 0.7f) * H,
                               new Color(1f, 1f, 1f, Random.Range(0.3f, 0.4f)), Random.Range(0.28f, 0.42f), Random.Range(0f, 360f), Random.Range(-160f, 160f));
            }
            if (age >= nextEmber)
            {
                nextEmber = age + 28f;
                if (host.Count(1) > 0)
                    embers.Emit(HybridFxAssets.Point(pos, lift - screenDir * 0.3f * edge + side * Random.Range(-0.3f, 0.3f) * H),
                                HybridFxAssets.Vel(BattlemageLook.Dir(back + Random.Range(-25f, 25f)) * Random.Range(1.5f, 3f) * H), Random.Range(0.05f, 0.12f) * H, Color.white,
                                Random.Range(0.12f, 0.25f), 0f, 0f);
            }
            if (age >= nextChip && host.Lod != FxTier.Far)
            {
                nextChip = age + 83f;
                if (host.Count(1) > 0)
                    chips.Emit(HybridFxAssets.Point(pos, lift - screenDir * 0.35f * edge + side * Random.Range(-0.25f, 0.25f) * H),
                               HybridFxAssets.Vel(BattlemageLook.Dir(back + Random.Range(-35f, 35f)) * Random.Range(0.8f, 1.8f) * H), Random.Range(0.12f, 0.22f) * H,
                               new Color(0.85f, 0.55f, 0.45f, 0.95f), Random.Range(0.15f, 0.3f), Random.Range(0f, 360f), Random.Range(-200f, 200f));
            }
            if (age >= nextLine && host.Lod == FxTier.Own)
            {
                nextLine = age + 25f;
                float off = (vertical ? Random.Range(0.5f, 0.75f) : Random.Range(0.4f, 0.65f)) * H * (Random.value < 0.5f ? -1f : 1f);
                lines.Emit(HybridFxAssets.Point(pos, lift + side * off - screenDir * 0.3f * H), HybridFxAssets.Vel(BattlemageLook.Dir(back) * (vertical ? 7f : 6f) * H), Random.Range(0.02f, 0.035f) * H * 2f,
                           new Color(1f, 0.92f, 0.65f, Random.Range(0.65f, 0.8f)), Random.Range(0.07f, 0.1f), 0f, 0f);
            }
        }

        public void Hit(Vector2 at) { }

        public void End(Vector2 pos, bool hit, bool blast)
        {
            if (root == null) return;
            if (Application.isBatchMode) Debug.Log("[meteor-fist] contact " + contact.ToString("0") + " flown " + Mathf.Max(maxDist, (pos - start).magnitude).ToString("0") + " ms " + host.AgeMs.ToString("0") + " hit " + hit);
            bool follow = WizardMeteorKnucklePrinciples.FollowThrough, squash = WizardMeteorKnucklePrinciples.SquashStretch;
            // r7 review P2: no flame tuft left hanging behind the blast. V4 Follow-through: the ribbons lag, slide on into the crush point and
            // fade over 200 ms instead of being cut (off: cut in 30 ms)
            if (ribbon != null) { ribbon.emitting = false; ribbon.time = follow ? 0.2f : 0.03f; }
            if (core != null) { core.emitting = false; core.time = follow ? 0.14f : 0.03f; }
            if (follow) FollowThrough(pos);
            // V2.2 knuckle crush, V4 eased: squash along the punch 0.62 / 1.3 across at the contact, 0.7 / 1.22 at +15 ms, rebounding 0.88 / 1.08
            // at +30, gone by +45 (never past the target). Squash & stretch off: no deformation.
            float e = edge > 0f ? edge : WizardMeteorKnuckleArt.ViewEdgeH[0] * H;
            bool lengthwise = view != WizardMeteorKnuckleArt.Down && view != WizardMeteorKnuckleArt.Up;
            SetCrush(e, lengthwise, squash ? 0.62f : 1f, squash ? 1.3f : 1f);
            if (squash)
            {
                host.At(host.AgeMs + 15f, f => SetCrush(e, lengthwise, 0.7f, 1.22f));
                host.At(host.AgeMs + 30f, f => SetCrush(e, lengthwise, 0.88f, 1.08f));
            }
            // r4: the crushed knuckles sit ON the real contact (r3 dunes: the bolt hit 4 u early and the flash went off ~1 H ahead of the fist)
            float k = WizardMeteorKnuckleArt.KnuckleK[Mathf.Max(0, view)] * e * 0.75f;
            Vector3 before = head.transform.position;
            if (v3)
            {
                // V3 phase D ground crush: the knuckles grind DOWN into the ground at the contact (belly 0.02 H under the ground line, 12 deg
                // further down) for the 25-45 ms the shell holds before it breaks
                head.transform.rotation = HybridFxAssets.Billboard(lengthwise ? curTurn + (mirror ? 12f : -12f) : 0f);
                head.transform.position = HybridFxAssets.Point(pos + Sink, new Vector2(0f, 0.19f * e * (lengthwise ? 1.15f : 0.75f) - 0.02f * H) - screenDir * k);
                if (trail != null) trail.End(pos + Sink);
            }
            else head.transform.position = HybridFxAssets.Point(pos, new Vector2(0f, LiftH * H) - screenDir * k);
            if (Application.isBatchMode && Camera.main != null)
                Debug.Log("[meteor-fist] head px " + Camera.main.WorldToScreenPoint(before) + " -> " + Camera.main.WorldToScreenPoint(head.transform.position)
                          + " blast px " + Camera.main.WorldToScreenPoint(HybridFxAssets.Point(pos + new Vector2(0f, -6f), new Vector2(0f, 0.6f * H))) + " view " + view);
            head.sortingOrder = FeelConfig.FxOrder - 12;
            MeshRenderer h = head, g = halo;
            if (tongueL != null) { tongueL.enabled = false; tongueR.enabled = false; vertical = false; }
            host.At(host.AgeMs + (tight ? 25f : 45f), f => { if (h != null) h.enabled = false; if (g != null) g.enabled = false; });
            WizardMeteorKnuckleImpact.Play(ctx, fx, pos, screenDir, dim, host.AgeMs, tight, v3);
            WizardMeteorKnucklePrinciples.TryHitStop(ctx.Body.IsLocal);           // V4 Timing: 75 ms freeze on the crush (rate-limited)
            Object.Destroy(root.gameObject, 0.6f);                                    // the ribbons fade out behind the last point
        }

        void SetCrush(float e, bool lengthwise, float along, float across)
        {
            if (head == null) return;
            float qx = e * (lengthwise ? along : across), qy = e * (lengthwise ? across : along);
            head.transform.localScale = new Vector3(mirror ? -qx : qx, qy, 1f);
        }

        /// <summary>V4 Follow-through: the trail end keeps sliding into the crush point (the ribbons drag behind and catch up), embers keep
        /// flying on past the fist with drag, and 3 wake smoke puffs drift on along the punch and rise, settling ~0.6 s later.</summary>
        void FollowThrough(Vector2 pos)
        {
            Vector2 at = v3 ? pos + Sink : pos;
            Vector2 lift = new Vector2(0f, v3 ? 0.3f * H : LiftH * H);
            Vector3 from = tail.position, to = HybridFxAssets.Point(at, lift + screenDir * 0.1f * H);
            Transform t = tail;
            for (int i = 1; i <= 4; i++)
            {
                float k = i / 4f;
                host.At(host.AgeMs + 18f * i, f => { if (t != null) t.position = Vector3.Lerp(from, to, 1f - (1f - k) * (1f - k)); });
            }
            if (host.Lod == FxTier.Far) return;
            embers.Burst(host.Count(10), at, lift, angle, 28f, 2.2f * H, 4.2f * H, 0.05f * H, 0.11f * H, Color.white, 0.3f, 0.5f, 0f, true);
            for (int i = 0; i < host.Count(3); i++)
                smoke.Emit(HybridFxAssets.Point(at, lift - screenDir * (0.3f + 0.35f * i) * H),
                           HybridFxAssets.Vel(BattlemageLook.Dir(angle) * (0.9f - 0.2f * i) * H + new Vector2(0f, 0.45f * H)), Random.Range(0.5f, 0.75f) * H,
                           new Color(1f, 1f, 1f, 0.3f), Random.Range(0.55f, 0.7f), Random.Range(0f, 360f), Random.Range(-90f, 90f));
        }
    }
}
