using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One batched mesh of many textured quads for the painted Cleric rites (PhoenixRebirth, HolyBellRite; the SanctuaryBatch family of
    /// ForestSpirit). Per quad: atlas rect + kind (uv0.xyz), its own 0..1 corner coordinates (uv1, for the procedural shapes and the
    /// dissolve front) and four parameters in the vertex colour: r = dissolve (0 whole .. 1 gone), g = glow wash, b = variant (tint /
    /// dissolve mode), a = opacity. Draw every frame, then Upload once. Shader: Resources/Shaders/ClericRite.shader.
    /// </summary>
    internal sealed class ClericRiteQuads
    {
        public readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Vector3[] points;
        readonly Color32[] colors;
        readonly Vector3[] uv;

        public ClericRiteQuads(Transform parent, Material mat, int count, int order)
        {
            var go = new GameObject("Rite layer", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = order;
            mesh = new Mesh { name = "Rite quads" };
            mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            points = new Vector3[count * 4];
            colors = new Color32[count * 4];
            uv = new Vector3[count * 4];
            var local = new Vector2[count * 4];
            var indices = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int n = i * 6, v = i * 4;
                indices[n] = v; indices[n + 1] = v + 2; indices[n + 2] = v + 1;
                indices[n + 3] = v; indices[n + 4] = v + 3; indices[n + 5] = v + 2;
                local[v] = new Vector2(0, 0); local[v + 1] = new Vector2(1, 0);
                local[v + 2] = new Vector2(1, 1); local[v + 3] = new Vector2(0, 1);
            }
            mesh.vertices = points;
            mesh.triangles = indices;
            mesh.SetUVs(1, local);
        }

        public int Order { set { renderer.sortingOrder = value; } }

        /// <summary>Quad i shows `kind` (procedural) or an atlas rect (left, bottom, right, top) of the painted art.</summary>
        public void Tile(int i, float kind, Vector4 rect)
        {
            int n = i * 4;
            uv[n] = new Vector3(rect.x, rect.y, kind);
            uv[n + 1] = new Vector3(rect.z, rect.y, kind);
            uv[n + 2] = new Vector3(rect.z, rect.w, kind);
            uv[n + 3] = new Vector3(rect.x, rect.w, kind);
        }

        public void Tile(int i, float kind) { Tile(i, kind, new Vector4(0, 0, 1, 1)); }

        public void Seal() { mesh.SetUVs(0, uv); }

        /// <summary>Quad i centred on p, w x h world units, turned `angle` radians.</summary>
        public void Draw(int i, Vector2 p, float w, float h, float angle, float opacity, float dissolve = 0f, float glow = 0f, float variant = 0f)
        {
            var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var dx = axis * (w * .5f);
            var dy = new Vector2(-axis.y, axis.x) * (h * .5f);
            int n = i * 4;
            points[n] = p - dx - dy; points[n + 1] = p + dx - dy;
            points[n + 2] = p + dx + dy; points[n + 3] = p - dx + dy;
            var c = new Color(Mathf.Clamp01(dissolve), Mathf.Clamp01(glow), Mathf.Clamp01(variant), Mathf.Clamp01(opacity));
            colors[n] = colors[n + 1] = colors[n + 2] = colors[n + 3] = c;
        }

        /// <summary>Quad i drawn from its bottom-centre (a plant standing on the ground, a hanging piece...).</summary>
        public void DrawFoot(int i, Vector2 foot, float w, float h, float angle, float opacity, float dissolve = 0f, float glow = 0f, float variant = 0f)
        {
            var up = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle));
            Draw(i, foot + up * (h * .5f), w, h, angle, opacity, dissolve, glow, variant);
        }

        public void Hide(int i) { Draw(i, Vector2.zero, 0f, 0f, 0f, 0f); }

        public void Upload()
        {
            mesh.vertices = points;
            mesh.colors32 = colors;
            mesh.RecalculateBounds();
        }
    }
}
