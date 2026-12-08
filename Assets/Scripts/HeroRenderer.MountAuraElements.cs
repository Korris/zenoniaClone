using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The four element auras of the premium mounts (HeroRenderer.MountAura.cs): what one emission and one paw-down burst look like.
    /// Local units: x across the mount (its length from the side), y up from the feet; `half` = half the ground blob, `seatY` = saddle height.
    /// Storm's jagged bolts are short LineRenderer zigzags (LightTrail ribbon) re-jittered every 40 ms, 90-150 ms each.
    /// </summary>
    public partial class HeroRenderer
    {
        const int BoltPoints = 7, BoltPool = 4;
        LineRenderer[] bolts;
        float[] boltLeft, boltJitter;
        Vector2[] boltFrom, boltTo;
        float boltNext;

        void Emit(MountAuraKind kind, float half, float seatY, bool moving, Color core, Color tint)
        {
            float k = AuraK;
            Color c = Color.Lerp(tint, core, Random.value * 0.6f);
            switch (kind)
            {
                case MountAuraKind.Solar: // sharp embers (thin shard needles) from the paws, rising fast and flickering out
                    SpawnNeedle(auraMain, AuraAt(Random.Range(-half, half), Random.Range(0f, seatY * 0.35f)), AuraVel(Random.Range(-6f, 6f), Random.Range(20f, 36f)),
                        Random.Range(3.6f, 5.4f) * k, 0.5f, new Color(c.r, c.g, c.b, 1f), Random.Range(0.4f, 0.7f), Random.Range(-14f, 14f));
                    if (Random.value < 0.35f) Spawn(auraSpark, AuraAt(Random.Range(-half, half) * 0.8f, Random.Range(0f, seatY * 0.2f)), AuraVel(0f, 4f), Random.Range(4f, 6f) * k, new Color(tint.r, tint.g, tint.b, 0.55f), 0.6f);
                    break;
                case MountAuraKind.Frost: // ice shards turning slowly around the legs (review: fewer, kept low so they never cover the muzzle), snow motes drifting
                    if (Random.value < 0.2f) break;
                    SpawnNeedle(auraMain, AuraAt(Random.Range(-half, half) * 1.1f, Random.Range(0f, seatY * 0.5f)), AuraVel(Random.Range(-3f, 3f), Random.Range(3f, 8f)),
                        Random.Range(3.4f, 5.2f) * k, 0.38f, new Color(c.r, c.g, c.b, 0.95f), Random.Range(0.8f, 1.2f), Random.Range(-60f, 60f));
                    if (Random.value < 0.5f) Spawn(auraSpark, AuraAt(Random.Range(-half, half) * 1.2f, Random.Range(seatY * 0.2f, seatY)), AuraVel(Random.Range(-2f, 2f), Random.Range(-4f, -1f)), Random.Range(1.6f, 2.4f) * k, new Color(core.r, core.g, core.b, 0.9f), Random.Range(0.8f, 1.3f));
                    break;
                case MountAuraKind.Storm: // electric sparks spitting out; bolts are timed in TickBolts
                    SpawnNeedle(auraMain, AuraAt(Random.Range(-half, half), Random.Range(0f, seatY * 0.9f)), AuraVel(Random.Range(-22f, 22f), Random.Range(4f, 20f)),
                        Random.Range(2.6f, 3.8f) * k, 0.22f, new Color(tint.r, tint.g, tint.b, 1f), Random.Range(0.16f, 0.28f));
                    if (Random.value < (moving ? 0.6f : 0.3f)) StartBolt(half, seatY);
                    break;
                default: // void: slow spinning crescents and wisps whose ribbon trail curls (review: -30 % alpha, -25 % count, curves over spikes)
                    if (Random.value < 0.25f) break;
                    if (Random.value < 0.6f) Spawn(auraMain, AuraAt(Random.Range(-half, half) * 0.9f, Random.Range(0f, seatY * 0.5f)), AuraVel(0f, Random.Range(3f, 6f)),
                        Random.Range(5f, 7.5f) * k, new Color(c.r, c.g, c.b, 0.5f), Random.Range(0.7f, 1f), Random.Range(0f, 360f), Random.Range(260f, 420f) * (Random.value < 0.5f ? -1f : 1f));
                    Spawn(auraTrail, AuraAt(Random.Range(-half, half), Random.Range(0f, seatY * 0.4f)), AuraVel(Random.Range(-10f, 10f), Random.Range(8f, 14f)),
                        Random.Range(1.6f, 2.3f) * k, new Color(c.r, c.g, c.b, 0.65f), Random.Range(0.6f, 0.9f));
                    break;
            }
        }

        /// <summary>Paw down (a new run frame, own hero): a small element burst at one paw.</summary>
        void Footfall(MountAuraKind kind, float half, float seatY, Color core, Color tint)
        {
            float k = AuraK, x = Random.Range(-half, half) * 0.7f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = AuraAt(x + Random.Range(-1.5f, 1.5f), Random.Range(0f, 1.5f));
                Color c = i == 0 ? core : tint;
                switch (kind)
                {
                    case MountAuraKind.Solar: SpawnNeedle(auraMain, at, AuraVel(Random.Range(-14f, 14f), Random.Range(12f, 26f)), Random.Range(2.8f, 4f) * k, 0.3f, c, Random.Range(0.3f, 0.5f)); break;
                    case MountAuraKind.Frost: SpawnNeedle(auraMain, at, AuraVel(Random.Range(-12f, 12f), Random.Range(4f, 12f)), Random.Range(2.8f, 4f) * k, 0.38f, c, Random.Range(0.4f, 0.6f)); break;
                    case MountAuraKind.Storm: SpawnNeedle(auraMain, at, AuraVel(Random.Range(-26f, 26f), Random.Range(4f, 18f)), Random.Range(2.4f, 3.2f) * k, 0.22f, tint, Random.Range(0.12f, 0.22f)); break;
                    default: Spawn(auraTrail, at, AuraVel(Random.Range(-14f, 14f), Random.Range(4f, 10f)), Random.Range(1.6f, 2.2f) * k, c, Random.Range(0.4f, 0.6f)); break;
                }
            }
            if (kind == MountAuraKind.Storm) StartBolt(half, seatY);
        }

        /// <summary>Void wisps: ribbon trails (LightTrail, purple) that curl with a little noise.</summary>
        static ParticleSystem VoidWisps(ParticleSystem ps)
        {
            if (ps == null) return null;
            var tr = ps.trails;
            tr.enabled = true;
            tr.mode = ParticleSystemTrailMode.PerParticle;
            tr.ratio = 1f;
            tr.lifetime = 0.45f;
            tr.minVertexDistance = 0.25f;
            tr.worldSpace = true;
            tr.inheritParticleColor = true;
            tr.sizeAffectsWidth = true;
            tr.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 12f;
            noise.frequency = 0.05f;
            noise.scrollSpeed = 0.6f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.trailMaterial = MountAuraLook.Ribbon("void-trail", new Color(0.42f, 0.2f, 0.7f, 0.4f), new Color(0.5f, 0.32f, 0.85f, 1f), 0.2f);
            return ps;
        }

        /// <summary>A bolt down one leg (feet to belly) or along the spine (tail to shoulders), whichever comes up.</summary>
        void StartBolt(float half, float seatY)
        {
            if (Time.time < boltNext) return;
            EnsureBolts();
            for (int i = 0; i < BoltPool; i++)
            {
                if (boltLeft[i] > 0f) continue;
                if (Random.value < 0.55f) { float x = Random.Range(-half, half) * 0.8f; boltFrom[i] = new Vector2(x + Random.Range(-1f, 1f), seatY * Random.Range(0.45f, 0.65f)); boltTo[i] = new Vector2(x + Random.Range(-2.5f, 2.5f), 0f); }
                else { float y = seatY * Random.Range(0.85f, 1.05f); boltFrom[i] = new Vector2(-half * 0.85f, y); boltTo[i] = new Vector2(half * 0.85f, y + Random.Range(-1.5f, 1.5f)); }
                boltLeft[i] = Random.Range(0.09f, 0.15f);
                boltJitter[i] = 0f;
                boltNext = Time.time + 0.06f;
                return;
            }
        }

        void EnsureBolts()
        {
            if (bolts != null) return;
            bolts = new LineRenderer[BoltPool]; boltLeft = new float[BoltPool]; boltJitter = new float[BoltPool]; boltFrom = new Vector2[BoltPool]; boltTo = new Vector2[BoltPool];
            Material mat = MountAuraLook.Ribbon("storm-bolt", new Color(0.1f, 0.38f, 1f, 0.95f), new Color(0.55f, 1f, 1.9f, 1f), 0.9f); // saturated blue body: a white bolt vanishes on snow
            for (int i = 0; i < BoltPool; i++)
            {
                var go = new GameObject("MountBolt" + i);
                go.transform.SetParent(transform, false);
                LineRenderer l = go.AddComponent<LineRenderer>();
                l.useWorldSpace = true; l.positionCount = BoltPoints; l.sharedMaterial = mat; l.textureMode = LineTextureMode.Stretch;
                l.numCapVertices = 0; l.numCornerVertices = 0; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
                l.widthCurve = new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.35f));
                l.enabled = false;
                bolts[i] = l;
            }
        }

        /// <summary>Per frame while Storm is ridden: ages the bolts, re-jitters their zigzag every 40 ms, fades them out.</summary>
        void TickBolts(int order, Color tint, Color core)
        {
            if (bolts == null) return;
            float dt = Time.deltaTime, k = AuraK;
            for (int i = 0; i < BoltPool; i++)
            {
                LineRenderer l = bolts[i];
                boltLeft[i] -= dt;
                if (boltLeft[i] <= 0f) { l.enabled = false; continue; }
                l.enabled = true;
                l.sortingOrder = order;
                l.widthMultiplier = 2.15f * k; // review: -18 %
                Color c = new Color(core.r, core.g, core.b, Mathf.Clamp01(boltLeft[i] / 0.06f));
                l.startColor = c; l.endColor = new Color(tint.r, tint.g, tint.b, c.a);
                boltJitter[i] -= dt;
                if (boltJitter[i] > 0f) continue;
                boltJitter[i] = 0.04f;
                Vector2 a = boltFrom[i], b = boltTo[i], n = new Vector2(-(b - a).y, (b - a).x).normalized;
                float amp = Mathf.Max(1.2f, (b - a).magnitude * 0.16f);
                for (int j = 0; j < BoltPoints; j++)
                {
                    float t = j / (float)(BoltPoints - 1);
                    Vector2 p = Vector2.Lerp(a, b, t) + n * (j == 0 || j == BoltPoints - 1 ? 0f : (j % 2 == 0 ? 1f : -1f) * Random.Range(0.4f, 1f) * amp);
                    l.SetPosition(j, AuraAt(p.x, p.y));
                }
            }
        }

        void HideAuraBolts() { if (bolts != null) for (int i = 0; i < BoltPool; i++) { boltLeft[i] = 0f; bolts[i].enabled = false; } }

        void DestroyBolts()
        {
            if (bolts == null) return;
            foreach (LineRenderer l in bolts) if (l != null) Destroy(l.gameObject);
            bolts = null;
        }
    }
}
