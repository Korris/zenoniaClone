using UnityEngine;
using L = ZenoniaProto.EnhanceSparkLooks;

namespace ZenoniaProto
{
    /// <summary>
    /// Idle particles of one enhanced item (EnhanceSparkLooks: +7 flash, +9 twin darts, +11 twin stars, +13 tri-flame, +15 inflow).
    /// A tiny custom simulation in the ITEM frame (distance along grip -> tip, distance across, both in world units), mapped to world each frame,
    /// so the particles ride the swing and the facing flip; two ParticleSystems only render them (SetParticles, no emission module):
    /// `front` over the weapon, `back` under it (the far half of the +11 orbit). Fixed-size buffers: nothing allocates per frame.
    /// </summary>
    public sealed class HeldEnhanceSparks
    {
        struct Spark { public bool On, Back; public float Age, Life, A, C, VA, VC, Turn, W, H, Fade; }

        const int Max = 10; // +13: two bursts of three plus the fast-swing burst
        static int screenFrame = -1, screenUsed;

        readonly Spark[] sparks = new Spark[Max];
        readonly ParticleSystem.Particle[] bufFront = new ParticleSystem.Particle[Max], bufBack = new ParticleSystem.Particle[Max];
        readonly ParticleSystem front, back;
        readonly ParticleSystemRenderer frontR, backR;
        float clock, pending = -1f, orbit, burstCool;
        int fireCount, kindShown = -1;

        public HeldEnhanceSparks(Transform parent, float phase)
        {
            front = Make(parent, "EnhSparkFront", out frontR);
            back = Make(parent, "EnhSparkBack", out backR);
            clock = Mathf.Repeat(phase, 0.6f); // heroes and the two hands do not blink in lockstep (offhand: half a cycle, HeldEnhanceFx)
        }

        static ParticleSystem Make(Transform parent, string name, out ParticleSystemRenderer r)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = false; main.startSpeed = 0f; main.gravityModifier = 0f; main.maxParticles = Max;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.scalingMode = ParticleSystemScalingMode.Local; main.startSize3D = true;
            var em = ps.emission;
            em.enabled = false;
            r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>One frame. plane: the hero's holder (its local x / y = the picture plane the hero is drawn on, tilted toward the camera on the
        /// 2.5D / 3D maps); grip / dir / len: the item's grip, unit grip -> tip direction and length in that plane, z its depth. sizeK: the holder's
        /// world scale (2.5D unit scale). reach: 1 main weapon, 0.7 offhand. cap: live particles this item may draw (own / other hero budget).
        /// tipSpeed: u/s of the tip (the +13 fast-swing burst).</summary>
        public void Tick(int band, Transform plane, Vector2 grip, float z, Vector2 dir, float len, float reach, int motion, Color body, int orderFront, int orderBack,
                         float dt, int cap, bool own, float tipSpeed, float sizeK)
        {
            L.Look look = L.For(band);
            if (look.Kind == L.Kind.None || EnhanceSparkAssets.Diamond == null) { Clear(); return; }
            if ((int)look.Kind != kindShown)
            {
                Clear();
                kindShown = (int)look.Kind;
                frontR.sharedMaterial = backR.sharedMaterial = look.Kind == L.Kind.Flash ? EnhanceSparkAssets.Dot : EnhanceSparkAssets.Diamond;
            }
            frontR.sortingOrder = orderFront;
            backR.sortingOrder = orderBack;
            Emit(look, len, reach, motion, dt, own, tipSpeed);

            Vector2 perp = new Vector2(-dir.y, dir.x);
            float axisDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            if (Time.frameCount != screenFrame) { screenFrame = Time.frameCount; screenUsed = 0; }
            int nf = 0, nb = 0;
            for (int i = 0; i < Max; i++)
            {
                if (!sparks[i].On) continue;
                Spark s = sparks[i];
                if (look.Kind != L.Kind.TwinStar)
                {
                    s.Age += dt;
                    if (s.Age >= s.Life) { sparks[i].On = false; continue; }
                    s.A += s.VA * dt;
                    s.C += s.VC * dt;
                }
                sparks[i] = s;
                // own hero: always up to its cap; others share what the screen cap leaves after the own hero's reserve
                if (nf + nb >= cap || (!own && screenUsed >= L.ScreenCap - L.OwnCap)) continue;
                screenUsed++;
                float k = s.Life > 0f ? s.Age / s.Life : 0.5f;
                float env = s.Life > 0f ? Mathf.Clamp01(Mathf.Min(k / s.Fade, (1f - k) / 0.35f)) : 1f; // quick rise, soft tail (twin stars: steady)
                Vector2 p = grip + dir * s.A + perp * s.C;
                var c = new Color(body.r, body.g, body.b, env * body.a * (s.Back ? 0.7f : 1f)); // body.a: the hero's own fade (death, hurt blink)
                var q = new ParticleSystem.Particle
                {
                    position = plane.TransformPoint(new Vector3(p.x, p.y, z)), startSize3D = new Vector3(s.W * sizeK * L.SparkSizeK, s.H * sizeK * L.SparkSizeK, 1f), rotation = 90f - (axisDeg + s.Turn), // texture long axis = Y; billboard rotation turns clockwise
                    startColor = c, startLifetime = 10f, remainingLifetime = 5f,
                };
                if (s.Back) bufBack[nb++] = q; else bufFront[nf++] = q;
            }
            front.SetParticles(bufFront, nf);
            back.SetParticles(bufBack, nb);
        }

        void Emit(L.Look look, float len, float reach, int motion, float dt, bool own, float tipSpeed)
        {
            float every = motion == 1 ? look.EveryWalk : look.Every;
            if (look.Kind == L.Kind.TwinStar) { Orbit(look, len, reach, dt); return; }
            clock += dt;
            burstCool -= dt;
            if (pending >= 0f) { pending -= dt; if (pending < 0f) Fire(look, len, reach, true); }
            if (clock >= every)
            {
                clock -= every;
                fireCount++;
                bool skip = !own && look.Kind == L.Kind.TriFlame && (fireCount & 1) == 1; // other heroes: every other burst (still three branches)
                if (!skip) Fire(look, len, reach, false);
                if (look.Kind == L.Kind.TriFlame && own) pending = L.BurstGap; // double burst, own hero only
            }
            if (look.Kind == L.Kind.TriFlame && motion == 2 && tipSpeed > L.FastSwing && burstCool <= 0f) { burstCool = 0.35f; Fire(look, len, reach, true); }
        }

        void Fire(L.Look look, float len, float reach, bool second)
        {
            switch (look.Kind)
            {
                case L.Kind.Flash:
                {
                    float side = Random.value < 0.5f ? -1f : 1f; // centre on the blade edge: half the dot sits outside the red groove
                    Spawn(look, len * Random.Range(0.5f, 0.92f), side * len * L.EdgeK, 0f, side * look.Speed * reach, 0f, 0.3f);
                    break;
                }
                case L.Kind.TwinDart: // two darts racing along the SAME edge, a clear gap between them
                {
                    float edge = (fireCount & 1) == 0 ? len * L.EdgeK : -len * L.EdgeK;
                    Spawn(look, len * 0.45f, edge, look.Speed * reach, 0f, 0f, 0.15f);
                    Spawn(look, len * 0.45f - L.DartSpacing * reach, edge, look.Speed * reach, 0f, 0f, 0.15f);
                    break;
                }
                case L.Kind.TriFlame:
                {
                    float a = len + L.FanPastTip * reach; // from just past the tip: the three heads read apart and the tip art stays visible
                    for (int f = -1; f <= 1; f++)
                    {
                        float r = f * L.FanDeg * Mathf.Deg2Rad;
                        Spawn(look, a, 0f, Mathf.Cos(r) * look.Speed * reach, Mathf.Sin(r) * look.Speed * reach, f * L.FanDeg, 0.15f);
                    }
                    break;
                }
                case L.Kind.Inflow: Spawn(look, len + L.InflowStart * reach, 0f, -look.Speed * reach, 0f, 180f, 0.3f); break; // points INTO the tip
            }
        }

        void Spawn(L.Look look, float a, float c, float va, float vc, float turn, float fade)
        {
            for (int i = 0; i < Max; i++)
            {
                if (sparks[i].On) continue;
                sparks[i] = new Spark { On = true, Age = 0f, Life = look.Life, A = a, C = c, VA = va, VC = vc, Turn = turn, W = look.W, H = look.H, Fade = fade };
                return;
            }
        }

        /// <summary>+11: two diamonds face to face on a flat ellipse round the tip, one turn per Every s; the far half goes behind the weapon.</summary>
        void Orbit(L.Look look, float len, float reach, float dt)
        {
            orbit = Mathf.Repeat(orbit + dt / look.Every, 1f);
            for (int i = 0; i < 2; i++)
            {
                float t = (orbit + i * 0.5f) * Mathf.PI * 2f, s = Mathf.Sin(t);
                sparks[i] = new Spark { On = true, Life = 0f, A = len + Mathf.Cos(t) * L.OrbitA * reach, C = s * L.OrbitB * reach, W = look.W * (s > 0f ? 0.85f : 1f), H = look.H * (s > 0f ? 0.85f : 1f), Back = s > 0f, Fade = 1f };
            }
        }

        public void Clear()
        {
            if (kindShown < 0) return;
            kindShown = -1;
            pending = -1f;
            for (int i = 0; i < Max; i++) sparks[i].On = false;
            front.SetParticles(bufFront, 0);
            back.SetParticles(bufBack, 0);
        }
    }
}
