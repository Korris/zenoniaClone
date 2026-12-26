using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// The stiff leather cover of the portrait notebook swinging UP round its top edge in 3D (23/12/2026: it used to be a flat scale-Y squash, the
    /// player: "hiệu ứng như cứt"). A point d below the hinge goes to y = top - d cos(a), lifted toward the viewer by z = d sin(a), which widens it
    /// (perspective) so the bottom edge comes forward and up; past ~80 degrees the cover is edge-on and fades as it goes behind the board.
    /// The painted sprite is only re-meshed (split into small triangles so the perspective does not tear along the quad diagonal).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StarJournalHingeTilt : BaseMeshEffect
    {
        /// <summary>Swing in degrees: 0 = lying flat (closed), 90 = edge-on.</summary>
        public float Angle;
        /// <summary>Hinge height as a fraction of the rect from its top (the clip sits above it and does not swing).</summary>
        public float HingeFromTop = 0.08f;
        const float MaxEdge = 26f, Persp = 0.0012f;
        static readonly List<UIVertex> src = new List<UIVertex>(), dst = new List<UIVertex>();

        public void Set(float degrees) { Angle = degrees; if (graphic != null) graphic.SetVerticesDirty(); }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Angle <= 0.01f) return;
            Rect r = ((RectTransform)transform).rect;
            float hinge = r.yMax - r.height * HingeFromTop, cx = r.center.x, a = Angle * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float fade = Mathf.Clamp01((Angle - 70f) / 25f);
            src.Clear();
            vh.GetUIVertexStream(src);
            dst.Clear();
            for (int i = 0; i + 2 < src.Count; i += 3) Split(src[i], src[i + 1], src[i + 2], 0);
            for (int i = 0; i < dst.Count; i++)
            {
                UIVertex v = dst[i];
                float d = hinge - v.position.y;
                if (d > 0f)
                {
                    float z = d * sa;
                    v.position.y = hinge - d * ca + z * 0.06f;
                    v.position.x = cx + (v.position.x - cx) * (1f + z * Persp);
                    // the far part tilts away from the light a little; then the whole cover fades as it goes behind the board
                    float shade = 1f - 0.3f * sa * Mathf.Clamp01(d / r.height);
                    Color32 c = v.color;
                    c.r = (byte)(c.r * shade); c.g = (byte)(c.g * shade); c.b = (byte)(c.b * shade);
                    c.a = (byte)(c.a * (1f - fade));
                    v.color = c;
                }
                else
                {
                    Color32 c = v.color; c.a = (byte)(c.a * (1f - fade * 0.0f)); v.color = c; // the clip above the hinge stays
                }
                dst[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(dst);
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
            m.uv0 = (a.uv0 + b.uv0) * 0.5f;
            return m;
        }
    }
}
