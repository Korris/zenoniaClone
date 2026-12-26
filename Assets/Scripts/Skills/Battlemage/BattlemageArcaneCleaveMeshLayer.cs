using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One layer of the BM01 "cách 3" slash (BattlemageArcaneCleaveMeshFx): a procedural crescent mesh round the caster's chest, built once in
    /// C# (UnityEngine.Mesh, Segments quads, uv.x along the arc 0 tail -> 1 head, uv.y across 0 inner -> 1 outer edge), the thickness following a
    /// width curve with pointed ends, drawn with Shaders/ArcaneCleaveMeshSlash. Per frame only the shader values change (MaterialPropertyBlock,
    /// no new mesh / material): _Reveal 0 -> 1 over revealMs from t0 (smoothstep, the slash grows along the swing), _Dissolve 0 -> 1 over
    /// dissolveMs from dissolveAt. Projection: the arc is flattened by Tilt in y (a swing plane seen from the 3/4 camera, rounder than a ground
    /// ellipse); 2.5D maps: real plane + lift along the billboard up axis. A child of a ClericLightFx host (its clock / anchor / LOD).
    /// </summary>
    public sealed class BattlemageArcaneCleaveMeshLayer : MonoBehaviour
    {
        const int Segments = 44;
        /// <summary>y squash of the swing plane on the flat view (ground ellipses use ClericLightFx.Squash).</summary>
        public static float Tilt { get { return Mathf.Min(1f, Mathf.Lerp(ClericLightFx.Squash, 1f, 0.4f) * 1.18f); } } // R2: arc 18 % taller on screen

        static readonly int RevealId = Shader.PropertyToID("_Reveal"), DissolveId = Shader.PropertyToID("_Dissolve"), OpacityId = Shader.PropertyToID("_Opacity"),
            FlowId = Shader.PropertyToID("_FlowTex"), EdgeId = Shader.PropertyToID("_EdgeTex"), RepeatId = Shader.PropertyToID("_FlowRepeat");

        ClericLightFx host;
        MeshRenderer mr;
        Mesh mesh;
        MaterialPropertyBlock block;
        float t0, revealMs, dissolveAt, dissolveMs, opacity, lift, deg0, deg1, rOut, thick, squash = -1f;
        int order;

        SpriteRenderer follow;

        /// <summary>
        /// C3 (bm01-c3-offset-pham-tan.txt): the layer rides on the painted body's own transform (`blade` = the sprite's transform: same pivot,
        /// rotation, grow and squash every frame), so it can never drift from the blade. Build the layer with squash 1 and radii / angles in
        /// the sprite's local units (painted circle centre = origin, convex side = +x). Sorted just under the sprite.
        /// </summary>
        public BattlemageArcaneCleaveMeshLayer AttachTo(SpriteRenderer blade, Color tint)
        {
            if (blade == null) return this;
            follow = blade;
            transform.SetParent(blade.transform, false);
            transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity; transform.localScale = Vector3.one;
            block.SetColor("_BodyTint", tint);
            return this;
        }

        /// <summary>Ground angle (deg) of arc parameter `u` (0 tail -> 1 head).</summary>
        public float DegAt(float u) { return Mathf.Lerp(deg0, deg1, u); }
        /// <summary>Head position along the arc now (0..1).</summary>
        public float Head { get; private set; }

        public static BattlemageArcaneCleaveMeshLayer Add(ClericLightFx host, Material mat, Texture flow, Texture edge, float flowRepeat,
            float t0, float revealMs, float dissolveAt, float dissolveMs, float deg0, float deg1, float rOut, float thick, float lift, float opacity, int order,
            float squash = -1f)
        {
            if (host == null || mat == null) return null;
            var go = new GameObject("BmCleaveMeshLayer");
            go.transform.SetParent(host.transform, false);
            var l = go.AddComponent<BattlemageArcaneCleaveMeshLayer>();
            l.squash = squash; // < 0: Tilt (swing plane); plan C passes ClericLightFx.Squash so the layers sit on the painted sprite's ellipse
            l.host = host; l.t0 = t0; l.revealMs = Mathf.Max(1f, revealMs); l.dissolveAt = dissolveAt; l.dissolveMs = Mathf.Max(1f, dissolveMs);
            l.deg0 = deg0; l.deg1 = deg1; l.rOut = rOut; l.thick = thick; l.lift = lift; l.opacity = opacity; l.order = order;
            l.mesh = new Mesh { name = "BmCleaveCrescent" };
            l.Build();
            go.AddComponent<MeshFilter>().sharedMesh = l.mesh;
            l.mr = go.AddComponent<MeshRenderer>();
            l.mr.sharedMaterial = mat;
            l.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.mr.receiveShadows = false;
            l.mr.enabled = false;
            l.block = new MaterialPropertyBlock();
            l.block.SetTexture(FlowId, flow != null ? flow : Texture2D.blackTexture);
            l.block.SetTexture(EdgeId, edge != null ? edge : Texture2D.blackTexture);
            l.block.SetFloat(RepeatId, flowRepeat);
            if (edge == null) l.block.SetVector("_LumCut", new Vector4(0.15f, 0.6f, 1f, 0f)); // wisp layers: bright strands only, added as light
            return l;
        }

        /// <summary>Width curve: pointed ends, fattest a little past the middle (the head end is heavier).</summary>
        // R2 width curve (ChatGPT pham tan, bm01-ab-score-r1-pham-tan.txt P0.2): relative thickness at u = 0, 0.1 .. 1, sharp pointed ends.
        // (R1 used Pow(Sin(..)): sin(pi) = -8.7e-8 gave Pow(negative) = NaN -> NaN bounds, the whole mesh culled.)
        static readonly float[] WidthKeys = { 0f, 0.12f, 0.38f, 0.65f, 0.87f, 1f, 0.95f, 0.75f, 0.48f, 0.18f, 0f };
        static float Width(float u)
        {
            float x = Mathf.Clamp01(u) * 10f;
            int i = Mathf.Min(9, (int)x);
            return Mathf.Lerp(WidthKeys[i], WidthKeys[i + 1], x - i);
        }

        /// <summary>Point of the arc (u along, w across 0 inner .. 1 outer) in the anchor frame.</summary>
        public Vector3 Local(float u, float w)
        {
            float a = DegAt(u) * Mathf.Deg2Rad, r = rOut - thick * Width(Mathf.Clamp01(u)) * (1f - w);
            float sq = ClericLightFx.Deep ? 1f : squash > 0f ? squash : Tilt;
            return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * sq, 0f);
        }

        public Vector3 World(float u, float w) { return transform.TransformPoint(Local(u, w)); }

        void Build()
        {
            var v = new Vector3[(Segments + 1) * 2];
            var uv = new Vector2[v.Length];
            var tri = new int[Segments * 6];
            for (int i = 0; i <= Segments; i++)
            {
                float u = (float)i / Segments;
                v[i * 2] = Local(u, 0f); v[i * 2 + 1] = Local(u, 1f);
                uv[i * 2] = new Vector2(u, 0f); uv[i * 2 + 1] = new Vector2(u, 1f);
                if (i == Segments) continue;
                int k = i * 6, a = i * 2;
                tri[k] = a; tri[k + 1] = a + 1; tri[k + 2] = a + 2; tri[k + 3] = a + 1; tri[k + 4] = a + 3; tri[k + 5] = a + 2;
            }
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri;
            mesh.RecalculateBounds();
        }

        void LateUpdate()
        {
            if (host == null) { Destroy(gameObject); return; }
            float age = host.AgeMs;
            if (age > dissolveAt + dissolveMs + 20f) { Destroy(gameObject); return; }
            Vector2 at = host.Anchor;
            bool deep = ClericLightFx.Deep;
            if (follow == null)
            {
                transform.rotation = Quaternion.identity;
                transform.position = deep ? new Vector3(at.x, at.y, 0f) + View25D.Tilt * new Vector3(0f, lift * ClericLightFx.PictureRise, 0f)
                                          : new Vector3(at.x, at.y + lift, 0f);
            }
            float p = Mathf.Clamp01((age - t0) / revealMs);
            Head = p * p * (3f - 2f * p); // R2 timing: ~30 % at 0.20 s, ~75 % at 0.25 s, 100 % at the hit
            bool on = FeelConfig.FxOn && age >= t0 && opacity > 0f; // opacity 0 = invisible guide arc (plan C: particles follow the sprite's arc)
            mr.enabled = on;
            if (!on) return;
            float am = (deg0 + deg1) * 0.5f * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(am), Mathf.Sin(am)), upScreen = deep ? View25D.GroundForward : Vector2.up;
            mr.sortingOrder = follow != null ? follow.sortingOrder - 1
                : Vector2.Dot(dir, upScreen) > 0.35f ? GameConfig.OrderBase(at.y) - 3 + Mathf.Min(order, 2) : FeelConfig.FxOrder - 20 + order;
            block.SetFloat(RevealId, Head);
            block.SetFloat(DissolveId, Mathf.Clamp01((age - dissolveAt) / dissolveMs));
            block.SetFloat(OpacityId, opacity * (host.Lod == FxTier.Far ? 0.6f : 1f));
            mr.SetPropertyBlock(block);
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
