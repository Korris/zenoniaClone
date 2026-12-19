using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Painted pieces of a Cleric skill (19/12/2026: user "chỉ có ánh sáng chứ chưa có hình ảnh đẹp"): ChatGPT-painted objects (phoenix, lotus...,
    /// cut by Tools/cut-cleric-painted-fx-sheet.py into Resources/Sprites/classes/cleric/fx/&lt;skill&gt;/) drawn as sprites that grow, travel,
    /// sway and fade over the skill's time line, on top of the light layers of ClericLightFx. One component per cast; pieces are placed from
    /// an anchor (a hero's feet when following one). Picture only (NetMode.RendersFx), crowd: `dim` scales the alpha.
    /// </summary>
    public sealed class ClericPaintedFx : MonoBehaviour
    {
        public enum Layer { Behind, Over, Ground }

        sealed class Piece
        {
            public SpriteRenderer Sr;
            public Layer Layer;
            public float T0, T1, InMs, OutMs, Peak, H0, H1, Sway, Spin;
            public Vector2 From, To;
            public bool EaseOut;
        }

        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        readonly List<Piece> pieces = new List<Piece>();
        HeroController follow;
        Vector2 anchor;
        float age, endMs, dim = 1f;

        public static ClericPaintedFx Create(string name, Vector2 at, HeroController followHero, float endMs, float dim)
        {
            if (!NetMode.RendersFx) return null;
            var go = new GameObject("Painted_" + name);
            Transform root = Zone.Main != null ? Zone.Main.Root : null;
            if (root != null) go.transform.SetParent(root, false);
            var fx = go.AddComponent<ClericPaintedFx>();
            fx.anchor = at; fx.follow = followHero; fx.endMs = endMs; fx.dim = Mathf.Clamp01(dim);
            return fx;
        }

        /// <summary>Resources path of a cut piece, e.g. "divine-ascension/phoenix-spread" (null when missing: that piece is skipped).</summary>
        public static Sprite Art(string path, bool centre = false)
        {
            Sprite s;
            string key = centre ? path + "#c" : path;
            if (Sprites.TryGetValue(key, out s)) return s;
            Texture2D tex = Resources.Load<Texture2D>("Sprites/classes/cleric/fx/" + path);
            s = tex == null ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, centre ? 0.5f : 0f), 100f, 0, SpriteMeshType.FullRect);
            if (tex == null) Debug.LogWarning("[ZenoniaProto] Missing painted FX Resources/Sprites/classes/cleric/fx/" + path);
            Sprites[key] = s;
            return s;
        }

        /// <summary>
        /// One piece from t0 to t1 ms: its FOOT moves from `from` to `to` (world units from the anchor), its height goes h0 -> h1 units (width by
        /// the art's aspect), alpha rises over inMs and falls over the last outMs to `peak`; `sway` = degrees of a slow rock; easeOut = fast start;
        /// `spin` = degrees / s turning; `centre` = the position is the piece's CENTRE (turning in place) instead of its foot.
        /// </summary>
        public ClericPaintedFx Add(string art, Layer layer, float t0, float t1, Vector2 from, Vector2 to, float h0, float h1, float inMs, float outMs, float peak,
            float sway = 0f, bool easeOut = true, bool flipX = false, float spin = 0f, bool centre = false)
        {
            Sprite s = Art(art, centre);
            if (s == null) return this;
            var go = new GameObject(art);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.flipX = flipX; sr.enabled = false;
            pieces.Add(new Piece { Sr = sr, Layer = layer, T0 = t0, T1 = t1, From = from, To = to, H0 = h0, H1 = h1, InMs = inMs, OutMs = outMs, Peak = peak, Sway = sway, Spin = spin, EaseOut = easeOut });
            return this;
        }

        public Vector2 Anchor { get { return follow != null && !follow.IsDead ? follow.Position : anchor; } }

        void LateUpdate()
        {
            age += GameClock.Dt * 1000f;
            if (age >= endMs) { Destroy(gameObject); return; }
            if (follow != null) anchor = Anchor;
            bool on = FeelConfig.FxOn;
            int baseOrder = GameConfig.OrderBase(anchor.y);
            foreach (Piece p in pieces)
            {
                bool live = on && age >= p.T0 && age <= p.T1;
                p.Sr.enabled = live;
                if (!live) continue;
                float u = Mathf.Clamp01((age - p.T0) / Mathf.Max(1f, p.T1 - p.T0));
                float e = p.EaseOut ? 1f - (1f - u) * (1f - u) * (1f - u) : u * u * (3f - 2f * u);
                float a = p.Peak * dim * Mathf.Clamp01((age - p.T0) / Mathf.Max(1f, p.InMs)) * Mathf.Clamp01((p.T1 - age) / Mathf.Max(1f, p.OutMs));
                float h = Mathf.Lerp(p.H0, p.H1, e);
                Vector2 pos = anchor + Vector2.Lerp(p.From, p.To, e);
                float scale = h / Mathf.Max(0.01f, p.Sr.sprite.bounds.size.y);
                p.Sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                p.Sr.transform.localScale = new Vector3(scale, scale, 1f);
                p.Sr.transform.rotation = Quaternion.Euler(0f, 0f, p.Sway * Mathf.Sin(age * 0.004f) + p.Spin * (age - p.T0) * 0.001f);
                p.Sr.color = new Color(1f, 1f, 1f, a);
                p.Sr.sortingOrder = p.Layer == Layer.Behind ? baseOrder - 6 : p.Layer == Layer.Ground ? UltimateFx.GroundFxOrder + 6 : FeelConfig.FxOrder - 22;
            }
        }
    }
}
