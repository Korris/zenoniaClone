using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// One piece of a camp puppet (Hybrid 2D Puppet, ChatGPT plan docs/reference/character-camp/camp-smooth-motion-plan-chatgpt.txt): a UI quad
    /// grid showing a sprite that can BEND. Rigid parts use a 1 x 1 grid; soft parts (hair, tail, ears, cape) use a finer grid and the rig sets
    /// Bend / Curl / Shift every frame: a vertex at share t (0 at the pivot = root, 1 at the tip) of the root -> tip axis is rotated around the
    /// pivot by Bend * t^2 + Curl * t^3 degrees and moved by Shift * t^2. The root never moves, so the joint with the parent stays closed.
    /// Pull moves the ROOT end instead (weight (1 - t)^2: a cape whose shoulders follow the chest while the hem stays on the log), and inside
    /// Pin (local px rect, soft 24 px edge) nothing moves (the cape cut around the sword hilt, ChatGPT).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampMeshImage : MaskableGraphic
    {
        public Sprite Sprite;
        public int Cols = 1, Rows = 1;
        /// <summary>Tip direction from the pivot (local px); its length = the distance at which t reaches 1.</summary>
        public Vector2 TipAxis = Vector2.up;
        public float Bend, Curl;
        public Vector2 Shift, Pull;
        public Rect Pin;
        const float PinSoft = 24f;

        public override Texture mainTexture { get { return Sprite != null ? Sprite.texture : s_WhiteTexture; } }

        /// <summary>Swap the shown sprite (eyes / mouth states): no cross-fade, the plan wants an instant swap.</summary>
        public void Show(Sprite s)
        {
            if (s == Sprite) return;
            Sprite = s;
            SetMaterialDirty();
            SetVerticesDirty();
        }

        /// <summary>Set the soft-body values; the mesh is rebuilt only when they changed (no GC, ChatGPT budget 0 B/frame).</summary>
        public void Deform(float bend, float curl, Vector2 shift) { Deform(bend, curl, shift, Pull); }

        public void Deform(float bend, float curl, Vector2 shift, Vector2 pull)
        {
            if (Mathf.Approximately(bend, Bend) && Mathf.Approximately(curl, Curl) && (shift - Shift).sqrMagnitude < 1e-6f && (pull - Pull).sqrMagnitude < 1e-6f) return;
            Bend = bend; Curl = curl; Shift = shift; Pull = pull;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Sprite == null) return;
            Rect r = rectTransform.rect; // pivot-relative: (0, 0) is the joint
            Texture tex = Sprite.texture;
            Rect tr = Sprite.textureRect;
            Vector2 uv0 = new Vector2(tr.xMin / tex.width, tr.yMin / tex.height), uv1 = new Vector2(tr.xMax / tex.width, tr.yMax / tex.height);
            int cols = Mathf.Max(1, Cols), rows = Mathf.Max(1, Rows);
            float axisLen = Mathf.Max(1f, TipAxis.magnitude);
            Vector2 axis = TipAxis / axisLen;
            bool soft = Bend != 0f || Curl != 0f || Shift != Vector2.zero || Pull != Vector2.zero;
            Color32 c = color;
            for (int y = 0; y <= rows; y++)
            {
                float v = (float)y / rows;
                for (int x = 0; x <= cols; x++)
                {
                    float u = (float)x / cols;
                    Vector2 p = new Vector2(Mathf.Lerp(r.xMin, r.xMax, u), Mathf.Lerp(r.yMin, r.yMax, v));
                    if (soft) p = Bent(p, axis, axisLen);
                    vh.AddVert(p, c, new Vector2(Mathf.Lerp(uv0.x, uv1.x, u), Mathf.Lerp(uv0.y, uv1.y, v)));
                }
            }
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    int i = y * (cols + 1) + x;
                    vh.AddTriangle(i, i + cols + 1, i + cols + 2);
                    vh.AddTriangle(i, i + cols + 2, i + 1);
                }
        }

        Vector2 Bent(Vector2 p, Vector2 axis, float axisLen)
        {
            float t = Mathf.Clamp01(Vector2.Dot(p, axis) / axisLen);
            float t2 = t * t;
            float deg = Bend * t2 + Curl * t2 * t;
            float rad = deg * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            Vector2 q = new Vector2(p.x * cs - p.y * sn, p.x * sn + p.y * cs) + Shift * t2 + Pull * ((1f - t) * (1f - t));
            if (Pin.width <= 0f) return q;
            float dx = Mathf.Max(0f, Mathf.Max(Pin.xMin - p.x, p.x - Pin.xMax)), dy = Mathf.Max(0f, Mathf.Max(Pin.yMin - p.y, p.y - Pin.yMax));
            float free = Mathf.SmoothStep(0f, 1f, Mathf.Sqrt(dx * dx + dy * dy) / PinSoft);
            return p + (q - p) * free;
        }
    }
}
