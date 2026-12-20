using System.Collections.Generic;
using UnityEngine;
using static ZenoniaProto.InfernoCrashArt;

namespace ZenoniaProto
{
    /// <summary>
    /// Inferno Crash V5 "Ember Shockwave" (ChatGPT concept docs/reference/inferno-crash-v2/inferno-v5-concept-chatgpt.png, approved by the user 20/12/2026,
    /// guide inferno-v5-ember-shockwave-guide-chatgpt.txt): restraint instead of a wall of fire. Nine hand-painted one-shot flipbooks (v5/inferno-v5-0N-*.png,
    /// packed by Tools/build-inferno-flipbook-atlas.py into one 3x3 atlas = one material) played on quads of batched ClericRiteQuads meshes, on the host
    /// ClericLightFx clock, at the skill data's own times (InfernoCrashProfile):
    ///  leap     one thin flame trail following the sword + a snow puff where he jumps;
    ///  400      a short spark burst where the sword hits, a thin ground shockwave racing to the 3-tile edge, snow dust thrown out, embers;
    ///  barrage  a flame crescent every other hit (alternating sweep / rising slash, so only 2-3 read at once), small sparks on the hits between;
    ///  940      a second, fainter shockwave + spark burst;
    ///  1100     the biggest beat: an asymmetric flame ring bursting out on the edge (centre left clear for the hero), a fast wide shockwave, snow dust
    ///           all round, then steam rising off the melted snow and embers drifting while it dies down.
    /// Warm ground light only near the fire (no screen wash). Crowd: own cast full, party 0.82 / fewer bits, strangers 0.6.
    /// </summary>
    internal sealed partial class InfernoCrashRite : MonoBehaviour
    {
        const float T = InfernoCrashProfile.Tile, Squash = ClericLightFx.Squash;
        /// <summary>The painted ground ellipses (shockwave, final ring) are flatter (~2.7:1) than the game's ground circle: stretched up by this.</summary>
        const float Flat = 1.4f;

        /// <summary>One flipbook play: `sheet` from t0 for dur ms, centred on p, w x h, turned rot, opacity gain; ground (under heroes) or air (over them).</summary>
        struct Shot { public int Sheet, Slot; public float T0, Dur, W, H, Rot, Gain, Wash; public Vector2 P, V; public bool Air; }

        ClericLightFx clock;
        Material mat;
        InfernoCrashProfile pr;
        ClericRiteQuads ground, air;
        InfernoCrashParticles bits;
        HeroController hero;
        readonly List<Shot> shots = new List<Shot>(64);
        readonly float[] histT = new float[64];
        readonly Vector2[] histP = new Vector2[64];
        int histN, gGlow, gLeap, aBits;
        Vector2 center, takeOff;
        float radius, scale, main, lift;

        /// <summary>Adds the rite to `fx` (a ClericLightFx created at the cast on the landing point). false (nothing drawn) when shader / atlas are missing.</summary>
        public static bool Attach(ClericLightFx fx, InfernoCrashProfile profile, HeroController hero, Vector2 takeOff, float liftUnits)
        {
            Material m = Make();
            if (m == null) return false;
            var rite = fx.gameObject.AddComponent<InfernoCrashRite>();
            rite.clock = fx; rite.mat = m; rite.pr = profile; rite.takeOff = takeOff; rite.lift = liftUnits; rite.hero = hero;
            rite.center = fx.Anchor; rite.radius = profile.RadiusUnits; rite.scale = rite.radius / (3f * T);
            rite.Build();
            rite.Sounds();
            return true;
        }

        void Build()
        {
            FxTier tier = clock.Lod;
            main = tier == FxTier.Own ? 1f : tier == FxTier.Near ? .82f : .6f;
            bits = new InfernoCrashParticles(tier == FxTier.Own ? 1f : tier == FxTier.Near ? .5f : .2f);
            SpawnBits();
            Script();

            int ng = 2, na = 0;
            for (int i = 0; i < shots.Count; i++) { Shot s = shots[i]; s.Slot = s.Air ? na++ : ng++; shots[i] = s; }
            ground = new ClericRiteQuads(transform, mat, ng, UltimateFx.GroundFxOrder + 2);
            gGlow = 0; ground.Tile(gGlow, Glow);
            gLeap = 1; ground.Tile(gLeap, Flip, FrameRect(LeapTrail, 0));       // under every hero: the trail stays BEHIND him (he often leaps straight up the screen)
            aBits = na;
            air = new ClericRiteQuads(transform, mat, na + bits.Count, FeelConfig.FxOrder - 25);
            foreach (Shot s in shots) (s.Air ? air : ground).Tile(s.Slot, Flip, FrameRect(s.Sheet, 0));
            bits.Attach(air, aBits);
            ground.Seal(); air.Seal();
        }

        /// <summary>The spec's sound beats on the host clock: ignite 0, whoosh 100, forge impact on landing, one flame-cut run over the barrage, flare, finale, embers.</summary>
        void Sounds()
        {
            InfernoCrashSound.Body(clock,pr);
            float dim = clock.Dim;
            clock.At(0f, f => InfernoCrashSound.Play(InfernoCrashSound.Beat.Ignite, dim));
            clock.At(100f, f => InfernoCrashSound.Play(InfernoCrashSound.Beat.Whoosh, dim));
            clock.At(pr.LandMs, f => InfernoCrashSound.Play(InfernoCrashSound.Beat.Forge, dim));
            clock.At(pr.Small[0], f => InfernoCrashSound.Play(InfernoCrashSound.Beat.Cuts, dim));
            clock.At(pr.EruptionMs, f => InfernoCrashSound.Play(InfernoCrashSound.Beat.Flare, dim));
            clock.At(pr.FinaleMs, f => InfernoCrashSound.Play(InfernoCrashSound.Beat.Finale, dim));
            clock.At(pr.FinaleMs + 100f, f => InfernoCrashSound.Play(InfernoCrashSound.Beat.Embers, dim));
        }

        /// <summary>Point on the ground ellipse: angle in radians, distance in units from the landing centre.</summary>
        Vector2 G(float a, float reach) { return center + reach * new Vector2(Mathf.Cos(a), Squash * Mathf.Sin(a)); }

        static float Env(float t, float t0, float t1, float inMs, float outMs)
        {
            if (t < t0 || t >= t1) return 0f;
            return Ease((t - t0) / Mathf.Max(1f, inMs)) * (1f - Ease((t - (t1 - outMs)) / Mathf.Max(1f, outMs)));
        }

        void Add(int sheet, float t0, float dur, Vector2 p, float w, float h, float rot, float gain, bool airLayer)
        {
            shots.Add(new Shot { Sheet = sheet, T0 = t0, Dur = dur, P = p, W = w, H = h, Rot = rot, Gain = gain, Air = airLayer });
        }

        /// <summary>A shockwave ellipse (sheet 1) that reaches `reach` x the gameplay radius at its widest frame; its thin painted lines vanished on the
        /// white snow, so they are drawn brighter (wash) and twice (a slightly larger echo).</summary>
        void Shock(float t0, float dur, float reach, float gain)
        {
            float w = 2f * radius * reach / .9f;
            Add(Shockwave, t0, dur, center, w, w * Flat, 0f, gain, false);
            shots[shots.Count - 1] = WithWash(shots[shots.Count - 1], .8f);
            Add(Shockwave, t0 + 30f, dur, center, -w * 1.04f, w * 1.04f * Flat, 0f, gain * .7f, false);
            shots[shots.Count - 1] = WithWash(shots[shots.Count - 1], .5f);
        }

        static Shot WithWash(Shot s, float wash) { s.Wash = wash; return s; }

        /// <summary>The spark burst (sheet 2) `tiles` wide, its base (56 % down the cell) on `at`.</summary>
        void Burst(float t0, Vector2 at, float tiles, float gain, float dur = 240f)
        {
            float w = tiles * T * scale / .8f;
            Add(ImpactBurst, t0, dur, at + new Vector2(0f, .06f * w), w, w, 0f, gain, true);
        }

        /// <summary>A snow dust puff (sheet 6) `tiles` wide, its base (77 % down the cell) on `at`; flip mirrors it.</summary>
        void Dust(float t0, Vector2 at, float tiles, float gain, bool flip)
        {
            float w = tiles * T * scale / .75f;
            Add(SnowDust, t0, 640f, at + new Vector2(0f, .27f * w), flip ? -w : w, w, 0f, gain, false);
        }

        /// <summary>Every one-shot of the cast, laid once on the skill data's times.</summary>
        void Script()
        {
            float u = T * scale;
            // take-off: a small snow puff
            Dust(0f, takeOff, 1.6f, .8f, false);

            // 400 landing: spark burst at the sword point, thin shockwave to the edge, snow thrown out both ways
            Burst(pr.LandMs, center + new Vector2(4f, 0f), 2.4f, 1f);
            Shock(pr.LandMs, 480f, 1f, 1f);
            Dust(pr.LandMs, center + new Vector2(-1.2f * u, -2f), 2.6f, .85f, true);
            Dust(pr.LandMs + 20f, center + new Vector2(1.2f * u, -1f), 2.6f, .85f, false);

            // barrage: a crescent on every other hit, alternating a low sweep and a rising slash, mirrored left / right; small sparks between
            int n = pr.Small.Length;
            for (int i = 0; i < n; i++)
            {
                float h = ClericRiteArt.Hash(i + 7);
                if (i % 2 == 0)
                {
                    bool rising = (i / 2) % 2 == 1, flip = (i / 4) % 2 == 1;
                    float w = (rising ? 2.6f : 3f) * u * Mathf.Lerp(.9f, 1.1f, h) * (i >= n - 3 ? 1.15f : 1f);
                    float rot = (h - .5f) * .6f;
                    Add(rising ? Rising : Crescent, pr.Small[i], 280f, center + new Vector2(0f, 10f), flip ? -w : w, w * .82f, flip ? -rot : rot, 1f, true);
                }
                else Burst(pr.Small[i], G(i * 2.4f, radius * Mathf.Lerp(.35f, .6f, h)) + new Vector2(0f, 4f), 1f, .7f, 200f);
            }

            // 940: a fainter second wave
            Shock(pr.EruptionMs, 420f, .85f, .6f);
            Burst(pr.EruptionMs, center + new Vector2(-3f, 0f), 1.8f, .8f);

            // 1100 finale: ONE flame ring (a mirrored second copy smeared it into a blob), a fast wide wave, a big burst,
            // snow dust all round the rim, then steam off the melted snow
            // the painted flames only stand on the back-right: an exact mirror (same size, place and time, so the ellipse lines coincide) balances them
            float rw = 2f * radius * .95f / .88f, rf = 1.2f;
            Add(FinalRing, pr.FinaleMs, 800f, center + new Vector2(0f, .06f * rw * rf), rw, rw * rf, 0f, 1f, false);
            shots[shots.Count - 1] = WithWash(shots[shots.Count - 1], .25f);
            Add(FinalRing, pr.FinaleMs, 800f, center + new Vector2(0f, .06f * rw * rf), -rw, rw * rf, 0f, .8f, false);
            Shock(pr.FinaleMs, 380f, 1.3f, .8f);
            Burst(pr.FinaleMs, center + new Vector2(4f, 0f), 3f, 1f, 280f);
            for (int k = 0; k < 6; k++)
            {
                float a = (k * 60f + 15f) * Mathf.Deg2Rad;
                Dust(pr.FinaleMs + 30f + k * 15f, G(a, radius * 1.02f), 2f, Mathf.Sin(a) > .3f ? .55f : .8f, Mathf.Cos(a) < 0f);
            }
            for (int k = 0; k < 5; k++)
            {
                float a = (k * 72f + 40f) * Mathf.Deg2Rad, w = 2.6f * u;      // the wisp's foot sits 77 % down the cell, ~2 tiles tall
                Add(Steam, pr.FinaleMs + 350f + k * 80f, 960f, G(a, radius * .95f) + new Vector2(0f, .27f * w), (k % 2 == 0 ? w : -w), w, 0f, 1f, false);
            }
            // painted embers (sheet 8: one ember that flares then cools) thrown out and drifting up
            EmberFan(pr.LandMs, center + new Vector2(0f, 6f), 6, 60f, .25f * radius);
            EmberFan(pr.EruptionMs, center + new Vector2(0f, 6f), 3, 50f, .4f * radius);
            for (int k = 0; k < 9; k++)
            {
                float a = k * 2.4f, t0 = pr.FinaleMs + 60f + ClericRiteArt.Hash(k + 300) * 700f;
                Ember(t0, G(a, radius * Mathf.Lerp(.75f, 1.05f, ClericRiteArt.Hash(k + 310))), new Vector2((ClericRiteArt.Hash(k + 320) - .5f) * 24f, Mathf.Lerp(18f, 42f, ClericRiteArt.Hash(k + 330))), k);
            }
        }

        /// <summary>One painted ember (its art points up-right, ~40 deg) flying at v units / s, turned along its flight.</summary>
        void Ember(float t0, Vector2 p, Vector2 v, int seed)
        {
            float w = Mathf.Lerp(.7f, .95f, ClericRiteArt.Hash(seed + 340)) * T * scale;     // the ember fills ~1/5 of its cell: small, or they read as arrowheads
            int i = shots.Count;
            Add(Embers, t0, Mathf.Lerp(520f, 700f, ClericRiteArt.Hash(seed + 350)), p, w, w, Mathf.Atan2(v.y, v.x) - 40f * Mathf.Deg2Rad, .95f, true);
            Shot s = shots[i]; s.V = v; shots[i] = s;
        }

        void EmberFan(float t0, Vector2 at, int n, float speed, float startReach)
        {
            for (int k = 0; k < n; k++)
            {
                float a = (k + ClericRiteArt.Hash(k + (int)t0) * .6f) * Mathf.PI * 2f / n, sp = speed * Mathf.Lerp(.6f, 1.2f, ClericRiteArt.Hash(k * 3 + (int)t0));
                Vector2 dir = new Vector2(Mathf.Cos(a), Squash * Mathf.Sin(a));
                Ember(t0 + k * 8f, at + dir * startReach, dir * sp + new Vector2(0f, 22f), k + (int)t0);
            }
        }

        void LateUpdate()
        {
            float t = clock.AgeMs;
            mat.SetVector("_Clock", new Vector4(t * .001f, 0f, 0f, 0f));
            GroundLight(t);
            Leap(t);
            foreach (Shot s in shots)
            {
                float u = (t - s.T0) / s.Dur;
                Play(s.Air ? air : ground, s.Slot, s.Sheet, u, s.P + s.V * ((t - s.T0) * .001f), s.W, s.H, s.Rot, s.Gain, s.Wash);
            }
            Record(t);
            bits.Draw(t, 1f);
            ground.Seal(); air.Seal();      // the flipbook quads changed their frame rect
            ground.Upload(); air.Upload();
        }

        /// <summary>Plays frame `u` (0..1) of `sheet` on quad i of batch q, centred on p, w x h, turned `angle`, opacity `gain`.</summary>
        void Play(ClericRiteQuads q, int i, int sheet, float u, Vector2 p, float w, float h, float angle, float gain, float wash)
        {
            if (u < 0f || u >= 1f) { q.Hide(i); return; }
            q.Tile(i, Flip, FrameRect(sheet, Mathf.FloorToInt(u * 15.999f)));
            float solid = sheet == SnowDust || sheet == Steam ? 0f : 1f;       // fire drawn solid and vivid (user 20/12: "lửa hơi mờ nhạt"); dust / steam stay soft
            q.Draw(i, p, w, h, angle, gain * main, 0f, wash, solid);
        }

        /// <summary>Warm light on the snow only near the fire (a tint, not a fog): a short flare at 400 and 940, the long one under the finale ring.</summary>
        void GroundLight(float t)
        {
            float le = t - pr.LandMs, ee = t - pr.EruptionMs;
            float k = Mathf.Max(le >= 0f ? .45f * Mathf.Exp(-le / 300f) : 0f, ee >= 0f ? .3f * Mathf.Exp(-ee / 220f) : 0f, .6f * Env(t, pr.FinaleMs, pr.FinaleMs + 1200f, 80f, 700f));
            float gw = 2.5f * radius;
            ground.Draw(gGlow, center, gw, gw * Squash, 0f, k * main, 0f, .5f * k, 0f);
        }

        /// <summary>The leap's one thin flame trail (sheet 0, 400 ms): its head (top-right of the painted cell) rides the sword, its tail points back along
        /// the flight; mirrored when he leaps left.</summary>
        void Leap(float t)
        {
            float u = (t - 30f) / pr.LandMs;
            if (u < 0f || u >= 1f || hero == null) { ground.Hide(gLeap); return; }
            Vector2 head = At(t) + new Vector2(-4f, -4f), dir = At(t) - At(t - 60f);      // head at the sword hilt, drawn under the hero
            if (dir.sqrMagnitude < .01f) dir = center - takeOff;
            bool left = dir.x < 0f;
            float w = 2.6f * T * scale, ang = Mathf.Atan2(dir.y, dir.x) - (left ? 143f : 37f) * Mathf.Deg2Rad;
            Vector2 off = new Vector2((left ? -.33f : .33f) * w, .23f * w);        // head offset from the cell centre, before turning
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
            Vector2 p = head - new Vector2(c * off.x - s * off.y, s * off.x + c * off.y);
            ground.Tile(gLeap, Flip, FrameRect(LeapTrail, Mathf.FloorToInt(u * 15.999f)));
            ground.Draw(gLeap, p, left ? -w : w, w, ang, main, 0f, .3f, 1f);
        }

        /// <summary>Remembers where the hero's body really was (sim position + the arc height InfernoCrashUltimate lifts him by): the trail follows THAT.</summary>
        void Record(float t)
        {
            if (hero == null || t > pr.LandMs + 200f) return;
            float arc = Mathf.Clamp01(t / pr.LandMs);
            int i = histN % histT.Length; histN++;
            histT[i] = t;
            histP[i] = hero.Position + new Vector2(0f, 10f + Mathf.Sin(arc * Mathf.PI) * lift);
        }

        /// <summary>The hero's recorded body position at host time tMs (interpolated; the analytic curve before the first sample).</summary>
        Vector2 At(float tMs)
        {
            int n = Mathf.Min(histN, histT.Length);
            if (n < 2) return LeapAt(tMs / pr.LandMs);
            Vector2 prev = Vector2.zero; float prevT = float.NaN;
            for (int k = histN - n; k < histN; k++)
            {
                int i = k % histT.Length;
                if (histT[i] >= tMs) return float.IsNaN(prevT) ? histP[i] : Vector2.Lerp(prev, histP[i], Mathf.InverseLerp(prevT, histT[i], tMs));
                prev = histP[i]; prevT = histT[i];
            }
            return prev;
        }

        void OnDestroy()
        {
            if (ground != null) Destroy(ground.mesh);
            if (air != null) Destroy(air.mesh);
            if (mat) Destroy(mat);
        }
    }
}
