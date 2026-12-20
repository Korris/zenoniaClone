using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    // Beach-only presentation. The simulation, prop pivots and F7 mesh data are immutable.
    internal sealed class SunshoreFoliage
    {
        internal static readonly Color ShadowTint = new Color(.78f, .81f, .88f);
        static readonly int Tint = Shader.PropertyToID("_Tint");
        readonly List<Clump> clumps = new List<Clump>();
        readonly List<Block> blocks = new List<Block>();
        readonly List<Crown> crowns = new List<Crown>();
        readonly List<Plant> plants = new List<Plant>();
        bool showing, logTouch, logShade, logWind;
        Vector2 feet, previous;
        bool hasHero, tracked;
        float moveX;

        sealed class Clump
        {
            public Transform Root;
            public Quaternion Rest;
            public Vector2 Foot;
            public float Bend;
            public bool Visible;
        }

        sealed class Block
        {
            public MeshFilter Filter;
            public Mesh Original, Soft;
            public Vector3[] Rest, Live;
            public int[] Blades;
            public float[] Bends;
            public Bounds Area;
        }

        sealed class Plant
        {
            public MeshRenderer Renderer;
            public MaterialPropertyBlock Original, Soft;
            public Vector2 Foot;
            public bool Palm;
            public float Next;
        }

        struct Crown
        {
            public Vector2 Center, InverseRadius;
        }

        public void Register(MeshFilter filter, List<int> blades)
        {
            blocks.Add(new Block { Filter = filter, Original = filter.sharedMesh, Area = filter.sharedMesh.bounds,
                Blades = blades.ToArray(), Bends = new float[blades.Count] });
        }

        public void Register(Transform root)
        {
            clumps.Add(new Clump { Root = root, Rest = root.localRotation, Foot = root.position });
        }

        public void FindPlants(Transform root)
        {
            logTouch = logShade = logWind = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--offscreen-capture") >= 0;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!mr.name.StartsWith("SS_Sway_ssb", System.StringComparison.Ordinal)) continue;
                var p = new Plant { Renderer = mr, Foot = mr.transform.position, Palm = mr.name.Contains("Palm"),
                    Original = new MaterialPropertyBlock(), Soft = new MaterialPropertyBlock() };
                mr.GetPropertyBlock(p.Original);
                mr.GetPropertyBlock(p.Soft);
                plants.Add(p);
                if (mr.name.Contains("Grass") || mr.name.Contains("Flowers")) Register(mr.transform);
                if (!p.Palm || !SunshoreShadowProfile.TryGet(mr.name.Substring("SS_Sway_".Length), out var spec)) continue;
                // Same base, source scale and sun projection as PropShadowSilhouettes.
                var tex = mr.sharedMaterial.mainTexture;
                float height = tex.height / 4f;
                var center = p.Foot + FakeSun.Along(height * spec.Length * .72f);
                crowns.Add(new Crown { Center = center,
                    InverseRadius = new Vector2(1f / (tex.width * .115f), 1f / (6 + height * .075f)) });
            }
            Debug.Log($"[Sunshore] foliage: {crowns.Count} crowns, {blocks.Count} grass blocks, {clumps.Count} clumps");
        }

        internal int CrownCount => crowns.Count;
        internal Vector2 CrownCenter(int i) => crowns[i].Center;

        public float ShadeAt(Vector2 foot)
        {
            if (!FakeSun.Enabled || !FakeSun.Sunshore || PerfToggles.Off("shadowcasts")) return 0;
            float shade = 0;
            for (int i = 0; i < crowns.Count; i++)
            {
                Crown crown = crowns[i];
                Vector2 d = foot - crown.Center;
                if (Mathf.Abs(d.y) > 12 || Mathf.Abs(d.x) > 25) continue;
                d.x -= VisualPresetManager.Wind * 1.2f;
                float r2 = Vector2.Scale(d, crown.InverseRadius).sqrMagnitude;
                shade = Mathf.Max(shade, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, .15f, r2)));
            }
            return shade;
        }

        // Move the tips away from the feet. A short attack and a slower release keep
        // the blades displaced briefly after the player has passed through them.
        float Bend(Vector2 anchor, float last)
        {
            float push = 0;
            if (hasHero)
            {
                Vector2 d = anchor - feet;
                float r2 = d.x * d.x / 169f + d.y * d.y / 100f;
                if (r2 < 1)
                {
                    float side = Mathf.Abs(moveX) > .25f ? Mathf.Sign(moveX) : Mathf.Sign(d.x);
                    push = side * Mathf.SmoothStep(0, 1, 1 - r2);
                    if (logTouch && Mathf.Abs(push) > .3f)
                    {
                        Debug.Log("[Sunshore] grass contact at " + feet);
                        logTouch = false;
                    }
                }
            }
            float rate = push == 0 ? 5.5f : 18f;
            return Mathf.Lerp(last, push, 1 - Mathf.Exp(-Time.deltaTime * rate));
        }

        public void Tick(Camera camera)
        {
            if (!camera || !FeelConfig.FxOn) { Restore(); return; }
            showing = true;
            var hero = GameSession.Hero;
            hasHero = hero != null && !hero.IsDead;
            if (hasHero)
            {
                feet = hero.Position;
                moveX = tracked ? Mathf.Clamp((feet.x - previous.x) / Mathf.Max(.01f, Time.deltaTime * 48), -1, 1) : 0;
                previous = feet;
                if (VisualPresetManager.SoftWorld && logShade && ShadeAt(feet) > .35f)
                {
                    Debug.Log("[Sunshore] F8 hero in palm shade at " + feet);
                    logShade = false;
                }
            }
            tracked = hasHero;
            Vector2 cam = camera.transform.position;
            float halfH = camera.orthographicSize, halfW = halfH * camera.aspect;
            float wind = VisualPresetManager.Wind;
            if (logWind && wind > .5f) { Debug.Log("[Sunshore] shared east gust"); logWind = false; }
            if (VisualPresetManager.SoftWorld) TintPlants(cam, halfW, halfH);
            foreach (var c in clumps)
            {
                if (!c.Root) continue;
                if (Mathf.Abs(c.Foot.x - cam.x) > halfW + 24 || Mathf.Abs(c.Foot.y - cam.y) > halfH + 24)
                {
                    if (c.Visible) { c.Root.localRotation = c.Rest; c.Bend = 0; c.Visible = false; }
                    continue;
                }
                c.Visible = true;
                c.Bend = Bend(c.Foot, c.Bend);
                c.Root.localRotation = c.Rest * Quaternion.Euler(0, 0, -26 * c.Bend - 6 * wind);
            }
            foreach (var b in blocks)
            {
                if (!b.Filter || Mathf.Abs(b.Area.center.x - cam.x) > halfW + b.Area.extents.x + 16 ||
                    Mathf.Abs(b.Area.center.y - cam.y) > halfH + b.Area.extents.y + 16) continue;
                if (!b.Soft)
                {
                    b.Soft = Object.Instantiate(b.Original);
                    b.Soft.hideFlags = HideFlags.DontSave;
                    b.Soft.MarkDynamic();
                    b.Rest = b.Original.vertices;
                    b.Live = (Vector3[])b.Rest.Clone();
                }
                if (b.Filter.sharedMesh != b.Soft) b.Filter.sharedMesh = b.Soft;
                for (int j = 0; j < b.Blades.Length; j++)
                {
                    // AddQuad orders vertices bottom-left, top-left, top-right, bottom-right.
                    int i = b.Blades[j];
                    Vector2 foot = (b.Rest[i] + b.Rest[i + 3]) * .5f;
                    float bend = b.Bends[j] = Bend(foot, b.Bends[j]);
                    float h = b.Rest[i + 1].y - b.Rest[i].y;
                    float lean = .37f * bend + .115f * wind + .025f * Mathf.Sin(Time.time * 2 - foot.x * .04f);
                    Vector3 offset = new Vector3(lean * h, -.6f * lean * lean * h, 0);
                    b.Live[i + 1] = b.Rest[i + 1] + offset;
                    b.Live[i + 2] = b.Rest[i + 2] + offset;
                }
                b.Soft.SetVertices(b.Live);
            }
        }

        void TintPlants(Vector2 cam, float halfW, float halfH)
        {
            foreach (var p in plants)
            {
                if (!p.Renderer || Time.time < p.Next || Mathf.Abs(p.Foot.x - cam.x) > halfW + 60 ||
                    Mathf.Abs(p.Foot.y - cam.y) > halfH + 65) continue;
                p.Next = Time.time + .1f;
                float sun = VisualPresetManager.Sunlight(p.Foot, Time.time);
                var tint = Color.Lerp(new Color(.91f, .92f, .98f), new Color(1.04f, 1.01f, .955f), sun);
                if (!p.Palm) tint *= Color.Lerp(Color.white, ShadowTint, ShadeAt(p.Foot));
                // Keep the original scenery order and fully opaque canopy in both presets.
                p.Soft.SetColor(Tint, tint);
                p.Renderer.SetPropertyBlock(p.Soft);
            }
        }

        public void Restore()
        {
            if (!showing) return;
            tracked = showing = false;
            foreach (var p in plants)
            {
                if (p.Renderer) p.Renderer.SetPropertyBlock(p.Original);
                p.Next = 0;
            }
            foreach (var c in clumps)
            {
                if (c.Root) c.Root.localRotation = c.Rest;
                c.Bend = 0;
            }
            foreach (var b in blocks)
            {
                if (b.Filter)
                {
                    b.Filter.sharedMesh = b.Original;
                    Debug.Assert(b.Filter.sharedMesh == b.Original);
                }
                System.Array.Clear(b.Bends, 0, b.Bends.Length);
            }
            Debug.Log("[Sunshore] foliage restored");
        }

        public void Dispose()
        {
            Restore();
            foreach (var b in blocks) if (b.Soft) Object.Destroy(b.Soft);
        }
    }
}
