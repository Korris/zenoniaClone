using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Procedural ice-spike cluster meshes of Absolute Frost 3D (design docs/reference/vfx-hybrid-recipe/absolute-frost-3d-design-chatgpt.md B):
    /// GLACIAL spikes (shape pass 10/12, user "chưa nhọn lắm nhìn giống mấy khối pha lê quá", ChatGPT "Ice Spike Geometry V2" in
    /// docs/reference/vfx-hybrid-recipe/absolute-frost-3d-ice-material-chatgpt.md): 5-6 uneven sides, 4 height segments tapering CONTINUOUSLY from
    /// the foot (radius 1.00 / 0.72 / 0.43 / 0.18 / 0 at 0 / 25 / 50 / 75 / 100 %), no prism shoulder; the axis leans outward and bends a little
    /// more toward the tip (cumulative 0 / 2 / 5 / 9 / 12 deg x Bend), sections twist up to 8 deg, every vertex jittered (radius +-12 %, angle
    /// +-10 deg), 30 % jagged (one edge notch at 25-50 %); optional side branch (Branch). Flat normals, no bottom cap. ~42 triangles per spike.
    /// Mesh space = AbsoluteFrost3DSpace frame relative to the cluster foot (x right, y north, z down). Per vertex:
    ///  - uv0 = (across the face 0..1, height share 0..1)         -> white facet edges, interior veins, glint band, top-down dissolve;
    ///  - uv1 = (spike foot x, foot y, lead ms, height)            -> AbsoluteFrost3DCrystal grows every spike from ITS foot in the vertex shader;
    ///  - colour = (random tint, shatter group 0/1, noise seed, 1) -> 30 % of the spikes break early with the shard burst, the rest dissolve.
    /// Spikes are appended back (north) to front so, with back-face culling and no depth writes, a convex spike never needs sorting and the
    /// nearer ones draw over the farther ones (the default camera yaw).
    /// </summary>
    public static class AbsoluteFrost3DSpikeMesh
    {
        public struct Spike
        {
            public Vector2 Foot;        // frame ground offset from the cluster foot
            public float Height, Radius, LeanDeg, LeanDirRad, Twist, LeadMs;
            public int Sides;
            public bool ShatterEarly;
            public float Bend;          // 0 = straight, 1 = the full 12 deg bend toward the tip
            public bool Jagged;         // one notch on an edge
            public float ThinRad;       // ground angle of the blade's thin axis (0 = across the lean); V6 faces the plates to the camera
            public float Flat;          // cross-section thickness across the lean (1 = round, 0.4-0.55 = flat blade facing out); 0 reads as 1
            public Vector3 Base;        // geometry origin offset from the foot (frame space, z = -height): side branches start up the parent
        }

        /// <summary>A side branch of `parent` starting at `at` (share of its height), `len` of its height long, `angleDeg` off its axis.
        /// Its foot (growth origin in the shader) stays the parent's so it rises with it.</summary>
        public static Spike Branch(Spike parent, float at, float len, float angleDeg)
        {
            Vector3 dir = new Vector3(Mathf.Cos(parent.LeanDirRad), Mathf.Sin(parent.LeanDirRad), 0f);
            Quaternion lean = Quaternion.AngleAxis(parent.LeanDeg, Vector3.Cross(Vector3.back, dir));
            float side = parent.LeanDirRad + (Random.value < 0.5f ? 1.4f : -1.4f);
            Spike b = parent;
            b.Base = lean * new Vector3(0f, 0f, -at * parent.Height);
            b.Height = parent.Height * len;
            b.Radius = Mathf.Max(0.5f, parent.Radius * 0.42f);
            b.LeanDirRad = side;
            b.LeanDeg = Mathf.Min(70f, parent.LeanDeg + angleDeg);
            b.Bend = 0.6f; b.Jagged = false;
            return b;
        }

        static readonly List<Vector3> V = new List<Vector3>(512), N = new List<Vector3>(512);
        static readonly List<Vector2> Uv = new List<Vector2>(512);
        static readonly List<Vector4> Uv1 = new List<Vector4>(512);
        static readonly List<Color> C = new List<Color>(512);
        static readonly List<int> T = new List<int>(1024);
        static Vector3 axis;

        public static Mesh Build(List<Spike> spikes)
        {
            V.Clear(); N.Clear(); Uv.Clear(); Uv1.Clear(); C.Clear(); T.Clear();
            spikes.Sort((a, b) => b.Foot.y.CompareTo(a.Foot.y)); // back (north) first
            foreach (Spike s in spikes) Add(s);
            var m = new Mesh { name = "AF3D_Cluster" };
            m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, Uv); m.SetUVs(1, Uv1); m.SetColors(C); m.SetTriangles(T, 0);
            m.RecalculateBounds();
            Bounds b = m.bounds; b.Expand(new Vector3(4f, 4f, 8f)); m.bounds = b; // overshoot 1.11 + lean: never culled early
            return m;
        }

        // V6 glass shards (user: "nhọn quá"): profile [1; 0.92; 0.72; 0.38; 0] at 0 / 25 / 50 / 78 / 100 %: full body to the middle, a short wide tip (last 22 %)
        static readonly float[] RingH = { -0.06f, 0.25f, 0.5f, 0.78f }, RingR = { 1.03f, 0.92f, 0.72f, 0.38f }, BendAt = { 0f, 2f, 5f, 9f, 12f };
        public const float TipStart = 0.78f;   // AbsoluteFrost3DCrystal.shader kShoulder

        static void Add(Spike s)
        {
            int n = Mathf.Clamp(s.Sides, 3, 8);
            float H = s.Height;
            Color col = new Color(Random.value, s.ShatterEarly ? 1f : 0f, Random.value, 1f);
            Vector4 u1 = new Vector4(s.Foot.x, s.Foot.y, s.LeadMs, s.Height);
            Vector3 dir = new Vector3(Mathf.Cos(s.LeanDirRad), Mathf.Sin(s.LeanDirRad), 0f), tilt = Vector3.Cross(Vector3.back, dir);
            Vector3 origin = new Vector3(s.Foot.x, s.Foot.y, 0f) + s.Base;
            float twist = Random.Range(0f, 6f) * Mathf.Deg2Rad, flat = s.Flat > 0.01f ? s.Flat : 1f;
            Vector3 thin = s.ThinRad != 0f ? new Vector3(Mathf.Cos(s.ThinRad), Mathf.Sin(s.ThinRad), 0f) : tilt;   // blade thickness axis
            var ang = new float[n];
            for (int i = 0; i < n; i++) ang[i] = s.Twist + (i + Random.Range(-0.28f, 0.28f)) * Mathf.PI * 2f / n;   // uneven sides (+-10 deg)
            int notchRing = s.Jagged ? Random.Range(1, 3) : -1, notchVert = Random.Range(0, n);
            var rings = new Vector3[4, n]; var centres = new Vector3[5];
            Vector3 c = origin;
            for (int k = 0; k <= 4; k++)
            {
                float hk = k < 4 ? RingH[k] : 1f;
                Quaternion q = Quaternion.AngleAxis(s.LeanDeg + BendAt[k] * s.Bend, tilt);   // the axis keeps bending outward toward the tip
                if (k == 0) c = origin + q * new Vector3(0f, 0f, -hk * H);
                else c += q * new Vector3(0f, 0f, -(hk - (k - 1 < 4 ? RingH[k - 1] : 1f)) * H);
                centres[k] = c;
                if (k == 4) break;
                float tw = twist * hk;
                for (int i = 0; i < n; i++)
                {
                    float a = ang[i] + tw, rr = s.Radius * RingR[k] * Random.Range(0.92f, 1.08f);   // V6 jitter +-8 %
                    if (k == notchRing && i == notchVert) rr *= Random.Range(1.08f, 1.15f) + 0.12f;          // edge notch
                    Vector3 v = new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, 0f);
                    v -= thin * (Vector3.Dot(v, thin) * (1f - flat));              // blade / glass plate: thin along `thin`
                    rings[k, i] = c + q * v;
                }
            }
            for (int k = 0; k < 3; k++)
            {
                axis = (centres[k] + centres[k + 1]) * 0.5f;                  // normals point away from this segment's axis
                float v0 = Mathf.Max(0f, RingH[k]), v1 = RingH[k + 1];
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;                                       // FACE-local u (0 / 1 = the face edges): white facet edges in the shader
                    Quad(rings[k, i], rings[k, j], rings[k + 1, j], rings[k + 1, i], new Vector2(0f, v0), new Vector2(1f, v0), new Vector2(1f, v1), new Vector2(0f, v1), u1, col);
                }
            }
            axis = (centres[3] * 2f + centres[4]) / 3f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Tri(rings[3, i], rings[3, j], centres[4], new Vector2(0f, TipStart), new Vector2(1f, TipStart), new Vector2(0.5f, 1f), u1, col);
            }
        }

        // normals forced outward (from the spike axis); the shader draws both windings and drops faces turned away from the camera itself
        static void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector4 u1, Color col)
        {
            Vector3 nrm = Outward(Vector3.Cross(b - a, d - a).normalized, (a + b + c + d) * 0.25f);
            int k = V.Count;
            V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            Uv.Add(ua); Uv.Add(ub); Uv.Add(uc); Uv.Add(ud);
            for (int i = 0; i < 4; i++) { N.Add(nrm); Uv1.Add(u1); C.Add(col); }
            T.Add(k); T.Add(k + 2); T.Add(k + 1); T.Add(k); T.Add(k + 3); T.Add(k + 2);
        }

        static Vector3 Outward(Vector3 nrm, Vector3 centre) { return Vector3.Dot(nrm, centre - axis) < 0f ? -nrm : nrm; }

        static void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Vector4 u1, Color col)
        {
            Vector3 nrm = Outward(Vector3.Cross(b - a, c - a).normalized, (a + b + c) / 3f);
            int k = V.Count;
            V.Add(a); V.Add(b); V.Add(c);
            Uv.Add(ua); Uv.Add(ub); Uv.Add(uc);
            for (int i = 0; i < 3; i++) { N.Add(nrm); Uv1.Add(u1); C.Add(col); }
            T.Add(k); T.Add(k + 2); T.Add(k + 1);
        }
    }
}
