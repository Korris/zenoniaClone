using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Minimap, flat PC kit (mockup docs/reference/ui/hud-redesign-261223/hud-mech/hud-flat-pc-r3-chatgpt.png): the same baked ground and dots as the
    /// round look, but in a RECTANGLE (AstralHudFlat.MapW x MapH) clipped by a RectMask2D inside the hollow rectangular frame e09-20 (9-slice).
    /// Everything else (zoom steps, hero arrow, painted icons, edge clamp) is Minimap.RoRound.cs; its edge clamp reads FlatHalfW / FlatHalfH here.
    /// </summary>
    public sealed partial class Minimap
    {
        /// <summary>Half the visible rectangle (the frame's hole): the ground always covers it (the view stops at the map's edge).</summary>
        const float FlatHalfW = (AstralHudFlat.MapW - AstralHudFlat.MapInset * 2f) * 0.5f, FlatHalfH = (AstralHudFlat.MapH - AstralHudFlat.MapInset * 2f) * 0.5f;

        /// <summary>Builds the clip (RectMask2D over a soft meadow plate) and the frame art on top. `ring` is the empty frame rect already created.</summary>
        void BuildFlatRect(RectTransform ring)
        {
            roundMask.offsetMin = new Vector2(AstralHudFlat.MapInset, AstralHudFlat.MapInset);
            roundMask.offsetMax = new Vector2(-AstralHudFlat.MapInset, -AstralHudFlat.MapInset);
            Image back = roundMask.gameObject.AddComponent<Image>();
            back.color = RoundBack; back.raycastTarget = false; // a plain plate under the ground (null sprite = solid)
            roundMask.gameObject.AddComponent<RectMask2D>();
            // frame: 9-slice, border 0.1 x the art's short side drawn 7 units wide (the hole starts there)
            AstralHud.Slice(ring, AstralHudArt.FlatMinimapFrame, 0.1f, AstralHudFlat.MapInset, true); // raycast: a click on the map never attacks
            NameTags.Occlude(root);
        }

        /// <summary>Size and place of the flat minimap box: top-right column, under the currency row.</summary>
        void PlaceFlatRect()
        {
            root.sizeDelta = new Vector2(AstralHudFlat.MapW, AstralHudFlat.MapH);
            root.anchoredPosition = new Vector2(-(AstralHudFlat.RightGap + AstralHudFlat.MapW * 0.5f), -(AstralHudFlat.MapTop + AstralHudFlat.MapH * 0.5f));
        }
    }
}
