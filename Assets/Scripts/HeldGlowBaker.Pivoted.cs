using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Bakes for the layered hero's weapons (HeroLayeredSet: whole-texture sprites pivoted at the grip, at the set's ppu): same layers as
    /// Get(Sprite, glow), but the grip comes from the sprite's own pivot instead of the texture centre. The bakes stay at GearOverlays.Ppu;
    /// HeldEnhanceFx draws them in a child scaled to the sprite's ppu.
    /// </summary>
    public static partial class HeldGlowBaker
    {
        static readonly Dictionary<Sprite, Baked> PivotCache = new Dictionary<Sprite, Baked>();

        public static Baked GetPivoted(Sprite art, string glow)
        {
            Baked b;
            if (PivotCache.TryGetValue(art, out b)) return b;
            Texture2D tex = art.texture;
            Vector2 pivot = art.pivot; // texture px from the bottom-left (the sprite covers the whole texture)
            b = Bake(tex, new GripInfo { w = tex.width, h = tex.height, gripX = Mathf.RoundToInt(pivot.x), gripY = Mathf.RoundToInt(tex.height - pivot.y) }, glow);
            PivotCache[art] = b;
            return b;
        }
    }
}
