using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Keeps the local hero readable inside a crowd of Sweet Citadel monsters (ChatGPT in-game review P0-05, 14/12/2026): when a monster standing in
    /// FRONT of the hero (feet further south) covers a good part of the hero's picture, the hero's current sprite layers are drawn once more above the
    /// units at 62 % opacity with a 1.5 px warm cream outline (4 offset copies, never black). Monsters stay fully opaque; the copies only exist while
    /// covered. Covering props are handled by SweetPropFade. Client picture only.
    /// </summary>
    public sealed class SweetHeroSilhouette
    {
        const int Max = 24;                                    // hero layers mirrored (body, head, hair, gear, weapon...)
        const float Body = 0.62f, OutlinePx = 1.5f, MinCover = 0.18f;
        static readonly Color Rim = new Color(1f, 0.93f, 0.80f, 0.75f);
        static readonly Vector2[] Offsets = { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) };

        readonly Transform root;
        readonly List<SpriteRenderer> copies = new List<SpriteRenderer>();
        Material rimMat;
        SpriteRenderer[] layers = new SpriteRenderer[0];
        float refreshAt;
        bool shown;

        public SweetHeroSilhouette(Transform owner)
        {
            root = new GameObject("SC_HeroSilhouette").transform;
            root.SetParent(owner, false);
            Shader s = Shader.Find("GUI/Text Shader");   // flat colour x sprite alpha: a solid cream rim from any sprite
            if (s != null) rimMat = new Material(s) { name = "SC_HeroRim", hideFlags = HideFlags.DontSave };
        }

        public void Tick(float t, Camera cam)
        {
            HeroController hero = GameSession.Hero;
            bool covered = hero != null && !hero.IsDead && Covered(hero);
            if (!covered) { if (shown) Hide(); return; }
            if (t >= refreshAt || layers.Length == 0) { layers = hero.GetComponentsInChildren<SpriteRenderer>(false); refreshAt = t + 0.5f; }
            float px = cam != null && cam.orthographic ? cam.orthographicSize * 2f / Mathf.Max(1, cam.pixelHeight) : 0.3f;   // world units per screen pixel
            int n = 0, order = FeelConfig.FxOrder - 90;   // over units and props, under combat FX / HP bars
            foreach (SpriteRenderer l in layers)
            {
                if (l == null || !l.enabled || l.sprite == null || l.color.a < 0.05f || n + 5 > Max * 5) continue;
                for (int k = 0; k < 5; k++)
                {
                    SpriteRenderer c = Copy(n++);
                    c.sprite = l.sprite; c.flipX = l.flipX; c.flipY = l.flipY;
                    c.transform.SetPositionAndRotation(l.transform.position + (Vector3)(k < 4 ? Offsets[k] * (OutlinePx * px) : Vector2.zero), l.transform.rotation);
                    c.transform.localScale = l.transform.lossyScale;
                    bool rim = k < 4;
                    c.sharedMaterial = rim && rimMat != null ? rimMat : l.sharedMaterial;
                    Color col = rim ? Rim : l.color; if (!rim) col.a *= Body;
                    c.color = col;
                    c.sortingOrder = order + (rim ? 0 : 1 + (l.sortingOrder & 15));   // rims under the body copies, body layers keep their own stacking
                    c.enabled = rim ? rimMat != null : true;
                }
            }
            for (int i = n; i < copies.Count; i++) copies[i].enabled = false;
            shown = true;
        }

        /// <summary>A live monster whose feet are south of the hero's (drawn in front) and whose picture covers at least MinCover of the hero's.</summary>
        static bool Covered(HeroController hero)
        {
            Vector2 f = hero.Position;
            float hh = SweetCitadelAmbience.HeroH * MapUnitScale.Current, hw = hh * 0.45f;
            foreach (Monster m in Monster.All)
            {
                if (m == null || m.IsDying) continue;
                Vector2 g = m.Feet;
                if (g.y >= f.y || f.y - g.y > 3f * 16f || Mathf.Abs(g.x - f.x) > 3f * 16f) continue;
                float mh = m.DrawnHeight, mw = mh * 0.8f;
                float ox = Mathf.Min(f.x + hw * 0.5f, g.x + mw * 0.5f) - Mathf.Max(f.x - hw * 0.5f, g.x - mw * 0.5f);
                float oy = Mathf.Min(f.y + hh, g.y + mh) - Mathf.Max(f.y, g.y);
                if (ox > 0f && oy > 0f && ox * oy >= MinCover * hw * hh) return true;
            }
            return false;
        }

        SpriteRenderer Copy(int i)
        {
            while (copies.Count <= i) copies.Add(ProceduralSprites.Child(root, "SC_HeroCopy", null));
            return copies[i];
        }

        void Hide()
        {
            foreach (SpriteRenderer c in copies) c.enabled = false;
            shown = false;
        }
    }
}
