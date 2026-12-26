using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// A value bar of the Astral HUD (HP / MP / EXP): the painted track (9-slice capsule) and a painted capsule fill narrowed to the
    /// value from the left. Both rounded ends always show (the fill never goes under its own height), hidden at 0.
    /// </summary>
    public sealed class AstralHudBar
    {
        const float Rim = 1.5f; // the track's cream rim eats this much on each side

        public readonly RectTransform Root;
        readonly RectTransform fill;
        readonly Image fillImage;
        readonly float fullW, minW;
        float shown = -1f;

        /// <summary>Top-left of the bar at (x, y) of `parent` (y grows downwards), size w x h.</summary>
        public AstralHudBar(RectTransform parent, string name, float x, float y, float w, float h, string track, string fillPiece)
        {
            Root = RoHud.TopLeftBox(parent, name, x, y, w, h);
            AstralHud.Slice(Root, track, 0.45f, h * 0.5f);
            float fh = h - Rim * 2f;
            fullW = w - Rim * 2f;
            minW = fh;
            fill = UiKit.Rect(Root, "Fill", Rim, Rim, fullW, fh);
            fillImage = fill.gameObject.AddComponent<Image>();
            AstralHud.Slice(fill, fillPiece, 0.45f, fh * 0.5f);
            fillImage.raycastTarget = false;
            Set(1f);
        }

        /// <summary>0..1.</summary>
        public void Set(float v)
        {
            v = Mathf.Clamp01(v);
            if (Mathf.Abs(v - shown) < 0.002f) return;
            shown = v;
            bool any = v > 0.001f;
            if (fillImage.enabled != any) fillImage.enabled = any && fillImage.sprite != null;
            fill.sizeDelta = new Vector2(Mathf.Max(minW, fullW * v), fill.sizeDelta.y);
        }
    }
}
