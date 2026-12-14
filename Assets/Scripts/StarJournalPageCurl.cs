using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Asteria Star Journal page turn: bends the painted page (paper sprite + everything drawn on it) as a sheet that swings round the
    /// spine (ChatGPT spec 4.4: the spine stays put, the part near it bends little, the outer edge more, the top corner a little ahead).
    /// Added to every Graphic of the two page roots that make the turning sheet while a flip runs; StarJournalFlip moves State.
    /// Model, in book space (x from the spine, y up): a sheet point at arc length u from the spine leans at angle a(u) = Phi - Bend (u/W)^2
    /// (the outer part lags behind the swing), so its place is X(u) = integral cos a, Z(u) = integral sin a (tables per frame for the
    /// top, middle and bottom of the page, the top Tilt degrees ahead). Front = the leaving page (shown while a &lt; 90 deg), Back = the page
    /// printed on its back, the destination's facing page (shown past 90 deg, reading the right way). Height Z lifts the sheet toward the
    /// viewer (Persp). Every triangle is split until its edges are short, so a plain 4-vertex image bends smoothly. Nothing is drawn by
    /// code: only the vertices of the painted art move, and the far side of the bend is shaded a little darker.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StarJournalPageCurl : BaseMeshEffect
    {
        /// <summary>The sheet's pose, shared by every bent graphic (book-local units, the spine at SpineX).</summary>
        public static class State
        {
            public const int Steps = 48;
            public static RectTransform Book;      // the frame the numbers below are measured in
            public static float SpineX, PageW, MidY, HalfH;
            public static int Dir = 1;             // +1: the right page turns to the left (a tab further down), -1: the left page turns right
            public static float Phi, Bend, Bow, Tilt; // swing of the spine edge, lag of the outer edge, extra lag of the middle row, lead of the top (degrees)
            public static float Persp;             // y grows by Persp x height toward the viewer
            public static float Curl;              // 0..1 strength of the corner shaping (bottom corner rolls up, top corner rounds)
            public static float BackDrop;          // landing bounce of the back page (units, down)
            public static readonly float[,] X = new float[3, Steps + 1], Z = new float[3, Steps + 1], A = new float[3, Steps + 1];

            /// <summary>Projected distance from the spine of the sheet point at `uFrac` of the page width, at height fy (-1 bottom .. +1 top).</summary>
            public static float EdgeX(float fy, float uFrac)
            {
                float fi = Mathf.Clamp(uFrac / 1.06f * Steps, 0f, Steps - 0.001f);
                int i = (int)fi;
                return Sample(X, i, fi - i, fy);
            }

            /// <summary>Integrates the sheet's shape for the bottom (0), middle (1) and top (2) of the page.</summary>
            public static void Prepare()
            {
                float du = PageW * 1.06f / Steps; // a little past the page width: content that pokes out still bends
                for (int r = 0; r < 3; r++)
                {
                    float phi = Phi + Tilt * (r - 1), lag = r == 1 ? Bow : 0f; // rows: bottom, middle (hollow), top (ahead)
                    float x = 0f, z = 0f;
                    for (int i = 0; i <= Steps; i++)
                    {
                        float u = i * du / PageW;
                        float ang = Mathf.Clamp(phi - Bend * u * u - lag * u, 0f, 180f);
                        A[r, i] = ang; X[r, i] = x; Z[r, i] = z;
                        float rad = ang * Mathf.Deg2Rad;
                        x += Mathf.Cos(rad) * du; z += Mathf.Sin(rad) * du;
                    }
                }
            }
        }

        public bool Back; // this graphic is printed on the back of the turning sheet
        const float MaxEdge = 24f; // ~8 strips across a 60-unit cell: smooth enough, keeps the turn near 60 fps
        static readonly List<UIVertex> src = new List<UIVertex>(), dst = new List<UIVertex>();

        public void Touch() { if (graphic != null) graphic.SetVerticesDirty(); }

        // The split mesh in book space, kept while the graphic's own mesh and place stay the same (a turn only moves the bend): the
        // subdivision then runs once per graphic per turn, not every frame (review R3: 36 fps while turning).
        readonly List<UIVertex> split = new List<UIVertex>();
        readonly List<UIVertex> bent = new List<UIVertex>();
        int splitKey;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || State.Book == null) return;
            src.Clear();
            vh.GetUIVertexStream(src);
            Matrix4x4 toBook = State.Book.worldToLocalMatrix * transform.localToWorldMatrix, fromBook = toBook.inverse;
            int key = Key(src, toBook);
            if (key != splitKey || split.Count == 0)
            {
                splitKey = key;
                for (int i = 0; i < src.Count; i++) { UIVertex v = src[i]; v.position = toBook.MultiplyPoint3x4(v.position); src[i] = v; }
                dst.Clear();
                for (int i = 0; i + 2 < src.Count; i += 3) Split(src[i], src[i + 1], src[i + 2], 0);
                split.Clear(); split.AddRange(dst);
            }
            bent.Clear();
            for (int i = 0; i < split.Count; i++) { UIVertex v = Bend(split[i]); v.position = fromBook.MultiplyPoint3x4(v.position); bent.Add(v); }
            vh.Clear();
            vh.AddUIVertexTriangleStream(bent);
        }

        /// <summary>Cheap fingerprint of the incoming mesh + its place in the book (vertex count, a few positions, colours, the matrix).</summary>
        static int Key(List<UIVertex> m, Matrix4x4 toBook)
        {
            int h = m.Count;
            for (int i = 0; i < m.Count; i += Mathf.Max(1, m.Count / 6))
                h = h * 31 + m[i].position.GetHashCode() * 7 + m[i].color.GetHashCode() + m[i].uv0.GetHashCode();
            return h * 17 + toBook.GetHashCode();
        }

        /// <summary>Splits a triangle into four until every edge is shorter than MaxEdge (in book units), so the bend is smooth.</summary>
        static void Split(UIVertex a, UIVertex b, UIVertex c, int depth)
        {
            float ab = (a.position - b.position).sqrMagnitude, bc = (b.position - c.position).sqrMagnitude, ca = (c.position - a.position).sqrMagnitude;
            if (depth >= 6 || Mathf.Max(ab, Mathf.Max(bc, ca)) <= MaxEdge * MaxEdge) { dst.Add(a); dst.Add(b); dst.Add(c); return; }
            UIVertex m1 = Mid(a, b), m2 = Mid(b, c), m3 = Mid(c, a);
            Split(a, m1, m3, depth + 1); Split(m1, b, m2, depth + 1); Split(m3, m2, c, depth + 1); Split(m1, m2, m3, depth + 1);
        }

        static UIVertex Mid(UIVertex a, UIVertex b)
        {
            UIVertex m = a;
            m.position = (a.position + b.position) * 0.5f;
            m.color = Color32.Lerp(a.color, b.color, 0.5f);
            m.uv0 = (a.uv0 + b.uv0) * 0.5f; m.uv1 = (a.uv1 + b.uv1) * 0.5f; m.uv2 = (a.uv2 + b.uv2) * 0.5f; m.uv3 = (a.uv3 + b.uv3) * 0.5f;
            m.normal = a.normal; m.tangent = a.tangent;
            return m;
        }

        UIVertex Bend(UIVertex v)
        {
            float dir = State.Dir, x = v.position.x - State.SpineX, y = v.position.y;
            float u = Mathf.Max(0f, Back ? -dir * x : dir * x);                // arc length from the spine along the turning sheet
            float fy = Mathf.Clamp((y - State.MidY) / Mathf.Max(1f, State.HalfH), -1f, 1f); // -1 bottom .. +1 top
            float fi = Mathf.Clamp(u / (State.PageW * 1.06f) * State.Steps, 0f, State.Steps - 0.001f);
            int i = (int)fi; float t = fi - i;
            float X = Sample(State.X, i, t, fy), Z = Sample(State.Z, i, t, fy), ang = Sample(State.A, i, t, fy);
            // R3 (review R2 F02/F03): the bottom outer corner rolls up off the page, the top outer corner rounds instead of a sharp point
            float outer = Mathf.Clamp01((u / State.PageW - 0.55f) / 0.45f); outer *= outer;
            float bottom = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((-0.6f - fy) / 0.4f)), top = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((fy - 0.82f) / 0.18f));
            float roll = 36f * State.Curl * outer * bottom; // ~36 units at 180 ms over the last 20 % of the page (review R3 F02)
            X *= 1f - 0.07f * State.Curl * outer * top;
            bool visible = Back ? ang > 90f : ang <= 90f;
            float shade = (1f - 0.28f * State.Curl * outer * bottom) * (Back ? 0.84f + 0.16f * Mathf.Abs(Mathf.Cos(ang * Mathf.Deg2Rad)) : 1f - 0.22f * Mathf.Sin(ang * Mathf.Deg2Rad));
            v.position.x = State.SpineX + dir * X;
            v.position.y = State.MidY + (y - State.MidY) * (1f + Z * State.Persp) + Z * State.Persp * 30f + roll - (Back ? State.BackDrop : 0f);
            Color32 c = v.color;
            if (!visible) c.a = 0;
            else
            {
                float warm = 0.18f * State.Curl * outer * bottom; // the rolled under-side turns warm brown-gold
                c.r = (byte)(c.r * shade); c.g = (byte)(c.g * shade * (1f - warm * 0.4f)); c.b = (byte)(c.b * shade * (1f - warm));
            }
            v.color = c;
            return v;
        }

        /// <summary>Table value at step i + t, between the bottom / middle / top rows by fy.</summary>
        internal static float Sample(float[,] tab, int i, float t, float fy)
        {
            // quadratic through bottom / middle / top: the free edge is one smooth curve, no kink at the middle (review R3 F03)
            float lo = Mathf.Lerp(tab[0, i], tab[0, i + 1], t), mid = Mathf.Lerp(tab[1, i], tab[1, i + 1], t), hi = Mathf.Lerp(tab[2, i], tab[2, i + 1], t);
            return mid + (hi - lo) * 0.5f * fy + (hi + lo - 2f * mid) * 0.5f * fy * fy;
        }
    }
}
