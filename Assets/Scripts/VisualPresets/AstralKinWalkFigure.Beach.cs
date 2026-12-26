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

        // R5 repaint of the layered rig (25/12/2026, user: "làm cái sprite 2 trò mới y chang sprite cũ, chỉ đổi qua tông màu mới"):
        // while the Delete test is on, a layer with the same path under Sprites/astral-kin-r5/ (same size, same pivots) replaces the original,
        // so the old idle tricks play unchanged (timing, warp, fx, separate sword) in the new paint. Missing file = the original layer.
        readonly Dictionary<Sprite, Sprite> r5Art = new Dictionary<Sprite, Sprite>();
        bool r5LastFrame;

        Sprite Display(Sprite source)
        {
            bool r5 = MechanicV4IdleTest.On;
            if (r5 != r5LastFrame) { r5LastFrame = r5; ClearBeachArt(); }
            if (r5 && source)
            {
                Sprite r5s = Swap(source, r5Art, "Sprites/astral-kin-r5/", false);
                if (r5s != source) return r5s;
            }
            if (!VisualPresetManager.SoftWorld || !source) return source;
            return Swap(source, beachArt, "Sprites/astral-kin-soft/", true);
        }

        Sprite Swap(Sprite source, Dictionary<Sprite, Sprite> cache, string folder, bool warn)
        {
            if (cache.TryGetValue(source, out var cached)) return cached;
            Texture2D original = source.texture;
            if (!artPaths.TryGetValue(original, out var path))
            {
                if (source != idleDown) return source;
                path = "Sprites/astral-kin/" + original.name;
            }
            path = path.Replace("Sprites/astral-kin/", folder);
            var tex = Resources.Load<Texture2D>(path);
            if (!tex || tex.width != original.width || tex.height != original.height)
            {
                if (warn) Debug.LogWarning("[Sunshore] Missing or mismatched Warrior layer " + path);
                return cache[source] = source;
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
            return cache[source] = copy;
        }

        internal void ClearBeachArt()
        {
            ClearIdleInk();
            foreach (var cache in new[] { beachArt, r5Art })
            {
                foreach (var pair in cache)
                    if (pair.Value && pair.Key != pair.Value) Object.Destroy(pair.Value);
                cache.Clear();
            }
        }
    }
}
