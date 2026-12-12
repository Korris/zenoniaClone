using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Real 3D particle systems of Absolute Frost 3D (design D), all simulated in the skill's ground frame (AbsoluteFrost3DSpace, Local space:
    /// x right, y north, z down) so gravity, the ground plane and the 3D rotation are true on the 2.5D maps and projected the same way on the
    /// flat view:
    ///  - Shards: ParticleSystem in Mesh mode with 3 procedural faceted shard meshes (long, broad, wedge; shader AbsoluteFrost3DShard), random
    ///    3D rotation + spin 180-540 deg/s, launched up and out 35-75 deg, gravity, collision with the ground plane (bounce 0.22, dampen 0.45,
    ///    the second hit kills it) and a chip sub-emitter on collision (2 tiny mesh chips each, no collision);
    ///  - mist / cold air streaks / sparkles: billboards textured with the painted particle atlas (ChatGPT atlas B; HybridFxSprite shader via
    ///    HybridFxAssets.Sheet), mist with a noise module.
    /// Counts follow the crowd tier (host) and the design's LOD table; collision off for strangers.
    /// </summary>
    public sealed class AbsoluteFrost3DParticles
    {
        public const int CellShard0 = 0, CellChips = 3, CellMist0 = 4, CellWind = 7, CellGlint = 8, CellRing = 9, CellImpact = 10, CellGlow = 11, CellCluster0 = 12, CellSparkle = 15;

        static Mesh[] shardMeshes;
        static Material shardMat;
        static bool tried;

        public readonly ParticleSystem Shards, Mist, Wind, Sparkle;
        readonly ClericLightFx host;
        readonly Transform frame;

        public static bool Ready
        {
            get
            {
                if (!tried)
                {
                    tried = true;
                    Shader sh = Resources.Load<Shader>("Shaders/AbsoluteFrost3DShard");
                    if (sh != null && sh.isSupported)
                    {
                        shardMat = new Material(sh) { name = "AF3D_Shard" };
                        shardMeshes = new[] { ShardMesh(0.18f, 1f, 5), ShardMesh(0.42f, 0.7f, 6), ShardMesh(0.5f, 0.55f, 3) };
                    }
                }
                return shardMat != null;
            }
        }

        /// <summary>Elongated faceted shard of unit length along y (bipyramid: `sides` faces, waist `width` at `waist` of the length), flat normals.</summary>
        static Mesh ShardMesh(float width, float waist, int sides)
        {
            var v = new Vector3[sides * 6]; var n = new Vector3[v.Length]; var t = new int[v.Length];
            Vector3 top = new Vector3(0f, 0.5f, 0f), bot = new Vector3(0f, -0.5f, 0f);
            float wy = Mathf.Lerp(-0.5f, 0.5f, 1f - waist * 0.6f);
            int k = 0;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                float w0 = width * (i % 2 == 0 ? 0.5f : 0.38f), w1 = width * ((i + 1) % 2 == 0 ? 0.5f : 0.38f);
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * w0, wy, Mathf.Sin(a0) * w0 * 0.7f), p1 = new Vector3(Mathf.Cos(a1) * w1, wy, Mathf.Sin(a1) * w1 * 0.7f);
                Face(v, n, t, ref k, p0, p1, top);
                Face(v, n, t, ref k, p1, p0, bot);
            }
            var m = new Mesh { name = "AF3D_Shard", vertices = v, normals = n, triangles = t };
            m.RecalculateBounds();
            return m;
        }

        static void Face(Vector3[] v, Vector3[] n, int[] t, ref int k, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 nr = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(nr, (a + b + c) / 3f) < 0f) nr = -nr;          // outward
            for (int i = 0; i < 3; i++) n[k + i] = nr;
            v[k] = a; v[k + 1] = b; v[k + 2] = c;
            t[k] = k; t[k + 1] = k + 1; t[k + 2] = k + 2;
            k += 3;
        }

        public AbsoluteFrost3DParticles(ClericLightFx host, Transform frame, float groundZ, Material atlas, Material mistAtlas)
        {
            this.host = host; this.frame = frame;
            bool collide = host.Lod != FxTier.Far;
            Shards = MeshSystem("AF3D_Shards", 160, true, collide, groundZ);
            if (collide)
            {
                ParticleSystem chips = MeshSystem("AF3D_Chips", 128, false, false, groundZ);
                chips.transform.SetParent(Shards.transform, false);
                var sub = Shards.subEmitters;
                sub.enabled = true;
                sub.AddSubEmitter(chips, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
                var em = chips.emission;
                em.enabled = true; em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)2, (short)2) });
                var main = chips.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * BattlemageLook.H, 1.8f * BattlemageLook.H);
                main.startSize = new ParticleSystem.MinMaxCurve(0.025f * BattlemageLook.H * 2f, 0.07f * BattlemageLook.H * 2f);
                main.startRotation3D = true;
                main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var shape = chips.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Hemisphere; shape.radius = 0.5f;
                shape.rotation = new Vector3(-90f, 0f, 0f);    // hemisphere up (frame -z)
                chips.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // driven by the parent collision only
            }
            Mist = mistAtlas != null ? Billboard("AF3D_Mist", mistAtlas, CellMist0, 3, 48, true) : null;
            Wind = atlas != null ? Billboard("AF3D_Wind", atlas, CellWind, 1, 24, false) : null;
            Sparkle = atlas != null ? Billboard("AF3D_Sparkle", atlas, CellGlint, 1, 48, false) : null;
            if (Wind != null)
            {
                var rr = Wind.GetComponent<ParticleSystemRenderer>();
                rr.renderMode = ParticleSystemRenderMode.Stretch; rr.velocityScale = 0.06f; rr.lengthScale = 1.6f;
            }
            if (Mist != null)
            {
                var noise = Mist.noise;
                noise.enabled = true; noise.strength = 0.22f * BattlemageLook.H; noise.frequency = 0.8f / BattlemageLook.H * 6f; noise.octaveCount = 1;
                noise.scrollSpeed = 0.4f; noise.separateAxes = false;
            }
        }

        ParticleSystem MeshSystem(string name, int max, bool main3D, bool collide, float groundZ)
        {
            var go = new GameObject(name);
            go.transform.SetParent(frame, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 5f; main.loop = false; main.playOnAwake = false; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startSpeed = 0f;
            main.startRotation3D = true;
            var em = ps.emission; em.enabled = false;
            var force = ps.forceOverLifetime;                    // gravity: frame +z is down
            force.enabled = true; force.space = ParticleSystemSimulationSpace.Local;
            force.x = 0f; force.y = 0f; force.z = main3D ? 7.5f * BattlemageLook.H : 9f * BattlemageLook.H;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true; rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-9.4f, 9.4f); rot.y = new ParticleSystem.MinMaxCurve(-9.4f, 9.4f); rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            if (collide)
            {
                var plane = new GameObject("AF3D_GroundPlane").transform;     // plane normal = its up = frame -z (world up)
                plane.SetParent(frame, false);
                plane.localPosition = new Vector3(0f, 0f, groundZ);
                plane.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var c = ps.collision;
                c.enabled = true; c.type = ParticleSystemCollisionType.Planes; c.mode = ParticleSystemCollisionMode.Collision3D;
                c.SetPlane(0, plane);
                c.bounce = 0.22f; c.dampen = 0.45f; c.lifetimeLoss = 0.55f; c.radiusScale = 0.3f; c.minKillSpeed = 2f;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.SetMeshes(shardMeshes);
            r.sharedMaterial = shardMat;
            r.alignment = ParticleSystemRenderSpace.Local;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingOrder = FeelConfig.FxOrder - 17;
            ps.Play();
            return ps;
        }

        ParticleSystem Billboard(string name, Material atlas, int first, int count, int max, bool grow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(frame, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 5f; main.loop = false; main.playOnAwake = false; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Shape; // billboards keep their size under the flat frame's squash
            main.startSpeed = 0f;
            var em = ps.emission; em.enabled = false;
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true; tsa.mode = ParticleSystemAnimationMode.Grid; tsa.numTilesX = 4; tsa.numTilesY = 4;
            tsa.animation = ParticleSystemAnimationType.WholeSheet; tsa.cycleCount = 1;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve((first + 0.02f) / 16f, (first + count - 0.02f) / 16f); // one random cell kept for life
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = grow ? new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.25f))
                             : new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.6f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = atlas;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingOrder = grow ? UltimateFx.GroundFxOrder + 8 : FeelConfig.FxOrder - 16;
            ps.Play();
            return ps;
        }

        /// <summary>`n` (crowd-scaled) mesh shards from frame point `at` (z = -height), flying out from `centre` 35-75 deg up at 3-6 H/s.</summary>
        public void BurstShards(Vector3 at, Vector2 centre, int n, float sizeMin, float sizeMax, float speedMin, float speedMax, float lifeMin, float lifeMax)
        {
            if (!FeelConfig.FxOn) return;
            n = host.Count(n);
            float H = BattlemageLook.H;
            for (int i = 0; i < n; i++)
            {
                Vector2 out2 = new Vector2(at.x, at.y) - centre;
                out2 = out2.sqrMagnitude < 1f ? Random.insideUnitCircle.normalized : out2.normalized;
                float spread = Random.Range(-0.6f, 0.6f);
                out2 = new Vector2(out2.x * Mathf.Cos(spread) - out2.y * Mathf.Sin(spread), out2.x * Mathf.Sin(spread) + out2.y * Mathf.Cos(spread));
                float elev = Random.Range(35f, 75f) * Mathf.Deg2Rad, sp = Random.Range(speedMin, speedMax) * H;
                Vector3 vel = new Vector3(out2.x * Mathf.Cos(elev), out2.y * Mathf.Cos(elev), -Mathf.Sin(elev)) * sp;
                float len = Random.Range(sizeMin, sizeMax) * H * 2.2f;
                var p = new ParticleSystem.EmitParams
                {
                    position = at + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f),
                    velocity = vel,
                    startSize3D = new Vector3(len * Random.Range(0.6f, 1f), len, len * Random.Range(0.6f, 1f)),
                    rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                    startLifetime = Random.Range(lifeMin, lifeMax),
                    startColor = Color.Lerp(Color.white, new Color(0.8f, 0.93f, 1f), Random.value),
                };
                Shards.Emit(p, 1);
            }
        }

        /// <summary>`n` low cold-mist puffs on the ground ring (radius r), 0.08-0.3 H high, drifting out slowly.</summary>
        public void MistRing(float r, int n, float lifeMin, float lifeMax, float alpha)
        {
            if (Mist == null || !FeelConfig.FxOn) return;
            n = host.Count(n);
            float H = BattlemageLook.H;
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f, rr = r * Mathf.Sqrt(Random.Range(0.1f, 1f));
                Vector3 at = new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, -Random.Range(0.08f, 0.3f) * H);
                var p = new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.15f) * Random.Range(0.4f, 0.7f) * H,
                    startSize = Random.Range(0.45f, 0.75f) * H * 1.15f,   // review r2: 0.45-0.75 H (painted puffs fill their cell)
                    startLifetime = Random.Range(lifeMin, lifeMax),
                    startColor = new Color(1f, 1f, 1f, alpha),
                    rotation = Random.Range(-0.3f, 0.3f),
                };
                Mist.Emit(p, 1);
            }
        }

        /// <summary>`n` cold air streaks: inward to `centre` (inward = true, sucked to the spike points) or bursting outward.</summary>
        public void WindBurst(Vector2 centre, float r, int n, bool inward)
        {
            if (Wind == null || !FeelConfig.FxOn) return;
            n = host.Count(n);
            float H = BattlemageLook.H;
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f, rr = inward ? r * Random.Range(0.85f, 1.15f) : r * Random.Range(0.15f, 0.35f);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector3 at = new Vector3(centre.x + dir.x * rr, centre.y + dir.y * rr, -Random.Range(0.15f, 0.5f) * H);
                float sp = Random.Range(1.8f, 3f) * H * (inward ? -1f : 1f);
                var p = new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = new Vector3(dir.x * sp, dir.y * sp, inward ? 0f : -0.4f * H),
                    startSize = Random.Range(0.5f, 1.1f) * H,
                    startLifetime = Random.Range(0.25f, 0.45f),
                    startColor = new Color(1f, 1f, 1f, 0.85f),
                };
                Wind.Emit(p, 1);
            }
        }

        /// <summary>`n` glints / sparkles floating up round frame point `at` within `spread`.</summary>
        public void Sparkles(Vector3 at, float spread, int n, float lifeMin, float lifeMax)
        {
            if (Sparkle == null || !FeelConfig.FxOn) return;
            n = host.Count(n);
            float H = BattlemageLook.H;
            for (int i = 0; i < n; i++)
            {
                Vector2 o = Random.insideUnitCircle * spread;
                var p = new ParticleSystem.EmitParams
                {
                    position = at + new Vector3(o.x, o.y, -Random.Range(0.1f, 1.4f) * H),
                    velocity = new Vector3(0f, 0f, -Random.Range(0.3f, 0.9f) * H),
                    startSize = Random.Range(0.025f, 0.08f) * H * 6f,
                    startLifetime = Random.Range(lifeMin, lifeMax),
                    startColor = Color.white,
                };
                Sparkle.Emit(p, 1);
            }
        }
    }
}
