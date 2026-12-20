using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    public sealed partial class AstralKinWalkFigure
    {
        // Heads and tails can have identical names. Retain the original resource path.
        readonly Dictionary<Texture2D, string> artPaths = new Dictionary<Texture2D, string>();
        readonly Dictionary<Sprite, Sprite> beachArt = new Dictionary<Sprite, Sprite>();
        bool softLastFrame;

        Texture2D LoadArt(string path)
        {
            var tex = Resources.Load<Texture2D>(path);
            if (tex && !ReleaseBuild.IsRelease) artPaths[tex] = path;
            return tex;
        }

        Sprite Display(Sprite source)
        {
            if (!VisualPresetManager.SoftWorld || !source) return source;
            if (beachArt.TryGetValue(source, out var cached)) return cached;
            Texture2D original = source.texture;
            if (!artPaths.TryGetValue(original, out var path))
            {
                if (source != idleDown) return source;
                path = "Sprites/astral-kin/" + original.name;
            }
            path = path.Replace("Sprites/astral-kin/", "Sprites/astral-kin-soft/");
            var tex = Resources.Load<Texture2D>(path);
            if (!tex || tex.width != original.width || tex.height != original.height)
            {
                Debug.LogWarning("[Sunshore] Missing or mismatched Warrior layer " + path);
                return beachArt[source] = source;
            }
            Rect rect = source.rect;
            Vector2 pivot = source.pivot;
            float ppu = source.pixelsPerUnit;
            Sprite copy = Sprite.Create(tex, rect, new Vector2(pivot.x / rect.width, pivot.y / rect.height),
                ppu, 0, SpriteMeshType.FullRect, source.border);
            // Preserve custom boot, cape and hand cuts as well as tight sprite meshes.
            Vector2[] points = source.vertices;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 p = points[i] * ppu + pivot;
                points[i] = new Vector2(Mathf.Clamp(p.x, 0, rect.width), Mathf.Clamp(p.y, 0, rect.height));
            }
            copy.OverrideGeometry(points, source.triangles);
            copy.hideFlags = HideFlags.DontSave;
            return beachArt[source] = copy;
        }

        internal void ClearBeachArt()
        {
            ClearIdleInk();
            foreach (var pair in beachArt)
                if (pair.Value && pair.Key != pair.Value) Object.Destroy(pair.Value);
            beachArt.Clear();
        }
    }
}
