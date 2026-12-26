using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Six-axis radar of the Profile chapter (Attribute tray): data visualisation drawn as a UI mesh, not painted art. Thin grid hexagons + spokes in the paper-rule
    /// brown (#C5A477), the data polygon translucent teal (#279F9C, 45 %) with a darker teal edge. Axis 0 points up, the others follow clockwise
    /// (STR, AGI, DEX, VIT, INT, LUK). Values are fractions 0..1 of the outer ring. The graphic is centred on its rect; `Radius` is the outer ring in rect units.
    /// </summary>
    public sealed class StarJournalRadarGraphic : MaskableGraphic
    {
        public const int Axes = 6;
        public float Radius = 50f, LineWidth = 1.6f;
        /// <summary>false = no grid (a painted chart background e07-08 sits under the polygon, Profile V4.3).</summary>
        public bool DrawGrid = true;
        static readonly Color Grid = new Color(0.773f, 0.643f, 0.467f, 1f);
        public Color Fill = new Color(0.153f, 0.624f, 0.612f, 0.45f), Edge = new Color(0.094f, 0.478f, 0.486f, 0.95f);
        readonly float[] values = new float[Axes];

        public void SetValues(float[] v)
        {
            for (int i = 0; i < Axes; i++) values[i] = v != null && i < v.Length ? Mathf.Clamp01(v[i]) : 0f;
            SetVerticesDirty();
        }

        /// <summary>Vertex of axis i at fraction f of the radius (rect centre = origin, y up).</summary>
        Vector2 Vertex(Vector2 c, int i, float f)
        {
            float a = (90f - 60f * i) * Mathf.Deg2Rad;
            return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Radius * f);
        }

        float V(int i) { return Mathf.Max(0.08f, values[i % Axes]); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 c = rectTransform.rect.center;
            // data polygon: a fan from the centre
            Color32 fill = Fill;
            vh.AddVert(c, fill, Vector2.zero);
            for (int i = 0; i < Axes; i++) vh.AddVert(Vertex(c, i, V(i)), fill, Vector2.zero);
            for (int i = 0; i < Axes; i++) vh.AddTriangle(0, 1 + i, 1 + (i + 1) % Axes);
            // grid: three hexagon rings + six spokes, then the polygon edge on top
            if (DrawGrid)
            {
                for (int ring = 1; ring <= 3; ring++)
                    for (int i = 0; i < Axes; i++) Line(vh, Vertex(c, i, ring / 3f), Vertex(c, (i + 1) % Axes, ring / 3f), LineWidth, Grid);
                for (int i = 0; i < Axes; i++) Line(vh, c, Vertex(c, i, 1f), LineWidth * 0.8f, Grid);
            }
            for (int i = 0; i < Axes; i++) Line(vh, Vertex(c, i, V(i)), Vertex(c, i + 1, V(i + 1)), LineWidth * 1.3f, Edge);
        }

        static void Line(VertexHelper vh, Vector2 a, Vector2 b, float w, Color col)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 0.0001f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * (w * 0.5f);
            int s = vh.currentVertCount;
            Color32 c = col;
            vh.AddVert(a - n, c, Vector2.zero); vh.AddVert(a + n, c, Vector2.zero);
            vh.AddVert(b + n, c, Vector2.zero); vh.AddVert(b - n, c, Vector2.zero);
            vh.AddTriangle(s, s + 1, s + 2); vh.AddTriangle(s, s + 2, s + 3);
        }
    }
}
