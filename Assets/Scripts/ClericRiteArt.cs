using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared pieces of the painted Cleric rites (PhoenixRebirth = Divine Ascension, HolyBellRite = Purification): the per-cast material on
    /// Resources/Shaders/ClericRite.shader with the skill's atlas (Tools/build-cleric-rite-atlas.py) and tints, and the deformable creature
    /// (phoenix, bell): a fine grid mesh over one painted piece whose vertices the shader moves (_Pose), like ForestSpirit's stag.
    /// </summary>
    internal static class ClericRiteArt
    {
        /// <summary>Kinds read by ClericRite.shader (uv0.z).</summary>
        public const float Pool = 0, Painted = 1, Phoenix = 2, Mote = 3, Sparkle = 4, Burst = 5, Feather = 6, Droplet = 7, Ring = 8, Bell = 9;

        /// <summary>A new material for one cast (its _Clock / _Pose belong to that cast), or null when the shader or atlas is missing.</summary>
        public static Material Make(string atlas, Color main, Color second, Color third, Color edge)
        {
            var shader = Resources.Load<Shader>("Shaders/ClericRite");
            var art = Resources.Load<Texture2D>("Sprites/classes/cleric/fx/" + atlas);
            if (!shader || !shader.isSupported || !art) return null;
            var mat = new Material(shader) { mainTexture = art };
            mat.SetColor("_Main", main);
            mat.SetColor("_Second", second);
            mat.SetColor("_Third", third);
            mat.SetColor("_Edge", edge);
            return mat;
        }

        /// <summary>
        /// A creature: grid mesh in the piece's own pixel space (0..wPx, 0..hPx, y up) under a pivot object placed at `originPx` of the
        /// piece. Move / turn / scale the returned pivot (scale = world units per piece pixel); the shader bends the skin.
        /// </summary>
        public static Transform Creature(Transform parent, Material mat, Vector4 rect, float kind, float wPx, float hPx, Vector2 originPx,
            int order, out Mesh mesh, out MeshRenderer renderer)
        {
            var pivot = new GameObject("Rite creature").transform;
            pivot.SetParent(parent, false);
            var go = new GameObject("Skin", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(pivot, false);
            go.transform.localPosition = -originPx;
            renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = order;
            const int cols = 44, rows = 44, stride = cols + 1;
            var points = new Vector3[stride * (rows + 1)];
            var uv = new Vector3[points.Length];
            var local = new Vector2[points.Length];
            var indices = new int[6 * cols * rows];
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= cols; x++)
                {
                    int v = y * stride + x;
                    float u = x / (float)cols, w = y / (float)rows;
                    points[v] = new Vector3(u * wPx, w * hPx, 0);
                    uv[v] = new Vector3(Mathf.Lerp(rect.x, rect.z, u), Mathf.Lerp(rect.y, rect.w, w), kind);
                    local[v] = new Vector2(u, w);
                    if (x == cols || y == rows) continue;
                    int n = 6 * (y * cols + x);
                    indices[n] = v; indices[n + 1] = v + stride; indices[n + 2] = v + 1;
                    indices[n + 3] = v + 1; indices[n + 4] = v + stride; indices[n + 5] = v + stride + 1;
                }
            mesh = new Mesh { name = "Rite creature", vertices = points, triangles = indices };
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, local);
            float big = Mathf.Max(wPx, hPx) * 2.2f; // the wings and swing reach outside the art: keep it from being culled
            mesh.bounds = new Bounds(new Vector3(wPx * .5f, hPx * .5f, 0), new Vector3(big, big, 50));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            return pivot;
        }

        public static float Ease(float x) { return Mathf.SmoothStep(0, 1, x); }

        /// <summary>Fast start, soft landing (1 - (1-x)^3).</summary>
        public static float Out(float x) { x = Mathf.Clamp01(x); return 1 - (1 - x) * (1 - x) * (1 - x); }

        public static float Hash(int i) { return Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.5453f, 1f); }
    }
}
