using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Portrait notebook page turn (23/12/2026, the player: "tao muốn hiệu ứng là tờ giấy nó lật lên mượt mà"; the first version only squashed the
    /// page in Y and looked cheap): the sheet ROLLS UP from its bottom edge round a cylinder, like a real page lifted over a clipboard.
    /// Model in pages-host space (y up): the fold line sits at height Yc; paper above it lies flat; a point d below it wraps round a cylinder of
    /// radius R resting on the page (y = Yc - R sin t, z = R (1 - cos t), t = d / R), then past half a turn lies flat on top again going UP
    /// (y = Yc + d - pi R, z = 2R) showing its back. Front graphics (the page's content + its paper) vanish where the sheet faces away;
    /// the Back copy of the paper (drawn above everything) shows only there, a little darker, so the folded flap covers the page under it.
    /// Rolled paper that passes the hinge goes behind the board (fades out). Height z widens the sheet a little toward the viewer.
    /// Nothing is drawn by code: only the vertices of the painted art move (the same subdivision as StarJournalPageCurl).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StarJournalPaperRoll : BaseMeshEffect
    {
        public static class State
        {
            public static RectTransform Book;           // the space the numbers below are measured in (pages host)
            public static float YTop, YBot, Cx, Yc, R;  // sheet top / bottom, centre x, fold line, cylinder radius
            public static float Height { get { return YTop - YBot; } }
            /// <summary>Fold line for a turn progress 0 (flat) .. 1 (the whole sheet rolled past the hinge).</summary>
            public static void SetProgress(float e) { Yc = YBot + (Height + R * 2.2f + HideFade) * Mathf.Clamp01(e); }
        }

        public const float HideFade = 46f;
        public bool Back; // the flap copy: shows only the sheet's back
        const float MaxEdge = 18f;
        static readonly List<UIVertex> src = new List<UIVertex>(), dst = new List<UIVertex>();
        readonly List<UIVertex> split = new List<UIVertex>(), bent = new List<UIVertex>();
        int splitKey;

        public void Touch() { if (graphic != null) graphic.SetVerticesDirty(); }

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
            for (int i = 0; i < split.Count; i++) { UIVertex v = Roll(split[i]); v.position = fromBook.MultiplyPoint3x4(v.position); bent.Add(v); }
            vh.Clear();
            vh.AddUIVertexTriangleStream(bent);
        }

        UIVertex Roll(UIVertex v)
        {
            float x = v.position.x, y = v.position.y, d = State.Yc - y, R = Mathf.Max(1f, State.R);
            Color32 c = v.color;
            if (d <= 0f)
            {
                if (Back) c.a = 0; // flat, unrolled part: the front copy draws it
                v.color = c;
                return v;
            }
            float t = d / R, ny, z, shade;
            bool facingAway;
            if (t < Mathf.PI)
            {
                ny = State.Yc - R * Mathf.Sin(t);
                z = R * (1f - Mathf.Cos(t));
                facingAway = t > Mathf.PI * 0.5f;
                // front side darkens as it turns away from the light; the inside of the roll (back) is darkest at the bend
                shade = facingAway ? 0.62f + 0.3f * Mathf.Abs(Mathf.Cos(t)) : 1f - 0.38f * Mathf.Sin(t);
            }
            else
            {
                ny = State.Yc + (d - Mathf.PI * R);
                z = 2f * R;
                facingAway = true;
                shade = 0.9f - 0.12f * Mathf.Clamp01(1f - (d - Mathf.PI * R) / (R * 3f)); // the flap next to the roll a little darker
            }
            if (Back != facingAway) c.a = 0;
            else
            {
                float k = Back ? 1f : 1f;
                c.r = (byte)(c.r * shade * k);
                c.g = (byte)(c.g * shade * (Back ? 0.97f : 1f));
                c.b = (byte)(c.b * shade * (Back ? 0.9f : 1f)); // the back of the paper reads warmer (seen through)
                float behind = Mathf.Clamp01((ny - State.YTop) / HideFade); // rolled past the hinge: goes behind the board
                c.a = (byte)(c.a * (1f - behind));
            }
            v.position.x = State.Cx + (x - State.Cx) * (1f + z * 0.0016f);
            v.position.y = ny + z * 0.18f;
            v.color = c;
            return v;
        }

        static int Key(List<UIVertex> m, Matrix4x4 toBook)
        {
            int h = m.Count;
            for (int i = 0; i < m.Count; i += Mathf.Max(1, m.Count / 6))
                h = h * 31 + m[i].position.GetHashCode() * 7 + m[i].color.GetHashCode() + m[i].uv0.GetHashCode();
            return h * 17 + toBook.GetHashCode();
        }

        static void Split(UIVertex a, UIVertex b, UIVertex c, int depth)
        {
            float ab = (a.position - b.position).sqrMagnitude, bc = (b.position - c.position).sqrMagnitude, ca = (c.position - a.position).sqrMagnitude;
            if (depth >= 7 || Mathf.Max(ab, Mathf.Max(bc, ca)) <= MaxEdge * MaxEdge) { dst.Add(a); dst.Add(b); dst.Add(c); return; }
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

        /// <summary>Adds (or re-enables) the effect on every graphic under `root`; returns them so the turn can touch them each frame.</summary>
        public static void Attach(Transform root, List<StarJournalPaperRoll> into)
        {
            foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true))
            {
                var r = g.GetComponent<StarJournalPaperRoll>() ?? g.gameObject.AddComponent<StarJournalPaperRoll>();
                r.Back = false;
                r.enabled = true;
                into.Add(r);
            }
        }
    }
}
