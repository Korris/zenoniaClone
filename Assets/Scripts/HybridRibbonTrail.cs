using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Ribbon trail of the hybrid FX kit: a TrailRenderer skinned with a PAINTED strip texture (HybridFxAssets.Sheet of a strip: brush-stroke
    /// frost wake, flame tongue, comet tail; uv x along the trail 0 head .. 1 tail, y across) instead of the plain soft light ribbon.
    /// Combination (1) of the 09/12 rule: the sprite is the skin of the trail. Faces the camera (LineAlignment.View) so it keeps its width on
    /// the 2.5D maps; the head is the brightest and widest (RO3 rule 9), the tail thins and fades. Another player's ribbon: thinner and fainter,
    /// none for strangers (rule 12). Many vertices (minVertexDistance 0.25) so a fast bolt still bends smoothly (Sổ lỗi 2026-11-21 Warrior trail).
    /// </summary>
    public static class HybridRibbonTrail
    {
        /// <summary>A trail under `parent` (follows it). `head` / `tail` tint the painted strip; `width` units at the head, `seconds` long.
        /// Returns null when the strip is missing or the crowd tier draws no ribbon.</summary>
        public static TrailRenderer Make(Transform parent, Material strip, float width, float seconds, Color head, Color tail, FxTier tier, int orderOffset = 0)
        {
            if (strip == null || tier == FxTier.Far) return null;
            var go = new GameObject("HybridRibbon");
            go.transform.SetParent(parent, false);
            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = strip;
            tr.time = seconds;
            tr.minVertexDistance = 0.25f;
            tr.numCapVertices = 2;
            tr.alignment = LineAlignment.View;
            tr.textureMode = LineTextureMode.Stretch;
            tr.sortingOrder = FeelConfig.FxOrder - 15 + orderOffset;
            float k = tier == FxTier.Own ? 1f : 0.65f;
            tr.widthMultiplier = width * (tier == FxTier.Own ? 1f : 0.75f);
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.3f, 0.85f), new Keyframe(1f, 0.25f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(head, 0f), new GradientColorKey(tail, 1f) },
                      new[] { new GradientAlphaKey(head.a * k, 0f), new GradientAlphaKey(0.85f * k, 0.4f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.Clear();
            return tr;
        }
    }
}
