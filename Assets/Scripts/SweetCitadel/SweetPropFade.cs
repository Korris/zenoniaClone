using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Keeps the hero readable behind tall Sweet Citadel props (ChatGPT in-game review P0-08, 14/12/2026): a cotton-candy tree, the Sugar Gate, a tea
    /// chair, the bakery... whose foot line is SOUTH of the local hero's feet and whose picture covers the hero is thinned to 0.55 (eased), like
    /// PaintedMapOccluders does for painted maps. Swaying props (strip meshes) take it through SunshoreSway's _Fade, plain sprites through their colour alpha.
    /// Only the local hero; client picture only.
    /// </summary>
    public sealed class SweetPropFade
    {
        const float MinHeight = 2.4f * 16f, Thin = 0.48f, Rate = 3.4f;   // props taller than 2.4 tiles; alpha when covering (ChatGPT P0-05: 40-55 %); ~150 ms ease

        sealed class Tall { public Renderer R; public SpriteRenderer Sr; public float X, Y, HalfW, H, A = 1f; public MaterialPropertyBlock Mpb; }

        readonly List<Tall> tall = new List<Tall>();
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        public SweetPropFade(Transform mapRoot)
        {
            foreach (Renderer r in mapRoot.GetComponentsInChildren<Renderer>(true))
            {
                bool sway = r is MeshRenderer && r.name.StartsWith("SC_Sway_scp", System.StringComparison.Ordinal);
                var sr = r as SpriteRenderer;
                bool sprite = sr != null && sr.enabled && sr.sprite != null && sr.name.StartsWith("scp", System.StringComparison.Ordinal);
                if (!sway && !sprite) continue;
                if (r.sortingOrder <= GameConfig.GroundOrder + 10) continue;   // flat pieces under every unit (rug, bridges, stairs, ground decor)
                Vector3 p = r.transform.position;
                Vector2 size = sprite ? (Vector2)sr.sprite.bounds.size : (Vector2)r.GetComponent<MeshFilter>().sharedMesh.bounds.size - new Vector2(24f, 4f);
                Vector3 sc = r.transform.lossyScale;
                float h = size.y * Mathf.Abs(sc.y);
                if (h < MinHeight) continue;
                tall.Add(new Tall { R = r, Sr = sprite ? sr : null, X = p.x, Y = p.y, HalfW = size.x * Mathf.Abs(sc.x) * 0.42f, H = h * 0.92f, Mpb = sway ? new MaterialPropertyBlock() : null });
            }
        }

        public void Tick(float dt, Vector2 cam, float halfW, float halfH)
        {
            HeroController hero = GameSession.Hero;
            if (hero == null || tall.Count == 0) return;
            Vector2 f = hero.Position;
            foreach (Tall t in tall)
            {
                if (Mathf.Abs(t.X - cam.x) > halfW + 120f || Mathf.Abs(t.Y - cam.y) > halfH + 160f) continue;
                bool covers = f.y > t.Y + 2f && f.y < t.Y + t.H && Mathf.Abs(f.x - t.X) < t.HalfW;   // hero's feet behind the foot line, inside the picture
                float want = covers ? Thin : 1f;
                if (Mathf.Approximately(t.A, want)) continue;
                t.A = Mathf.MoveTowards(t.A, want, Rate * dt);
                if (t.Sr != null) { Color c = t.Sr.color; c.a = t.A; t.Sr.color = c; }
                else { t.R.GetPropertyBlock(t.Mpb); t.Mpb.SetFloat(FadeId, t.A); t.R.SetPropertyBlock(t.Mpb); }
            }
        }
    }
}
