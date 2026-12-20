using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    // Per-map references only. Never modify a shared sprite, texture or material.
    internal sealed class SunshoreSoftScenery
    {
        readonly Dictionary<SpriteRenderer, Sprite> sprites = new Dictionary<SpriteRenderer, Sprite>();
        readonly Dictionary<MeshRenderer, Material> meshes = new Dictionary<MeshRenderer, Material>();
        readonly Dictionary<Sprite, Sprite> copies = new Dictionary<Sprite, Sprite>();
        readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();
        readonly Dictionary<Texture, Texture2D> textures = new Dictionary<Texture, Texture2D>();
        readonly List<SpriteRenderer> pending = new List<SpriteRenderer>();

        static string Folder(string name)
        {
            if (name.StartsWith("sunshore-beach", System.StringComparison.Ordinal)) return "tiles/";
            if (name.StartsWith("ssb", System.StringComparison.Ordinal) ||
                name.StartsWith("ssd", System.StringComparison.Ordinal) ||
                name == "sunshore-ground-cover-atlas") return "props/";
            return null;
        }

        Texture2D Twin(Texture source)
        {
            if (textures.TryGetValue(source, out var cached)) return cached;
            string path = "Sprites/village/sunshore-soft/" + Folder(source.name) + source.name;
            if (source.name.StartsWith("ssbPalm", System.StringComparison.Ordinal))
                path = "Sprites/village/sunshore-painted/" + source.name;
            var art = Resources.Load<Texture2D>(path);
            if (art == null || art.width != source.width || art.height != source.height)
            {
                Debug.LogWarning("Missing or mismatched soft scenery: " + path);
                art = null;
            }
            else
            {
                art.wrapMode = source.wrapMode;
                art.filterMode = source.filterMode;
                art.mipMapBias = source.mipMapBias;
            }
            return textures[source] = art;
        }

        public SunshoreSoftScenery(Transform root, Transform sharedLife)
        {
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sharedLife && sr.transform.IsChildOf(sharedLife)) continue;
                var s = sr.sprite;
                if (s == null || Folder(s.texture.name) == null) continue;
                sprites.Add(sr, s);
                pending.Add(sr);
            }
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mat = mr.sharedMaterial;
                if (!mat || !mat.HasProperty("_MainTex") || !mat.mainTexture || Folder(mat.mainTexture.name) == null) continue;
                if (!materials.ContainsKey(mat))
                {
                    Texture2D art = Twin(mat.mainTexture);
                    if (!art) continue;
                    materials[mat] = new Material(mat) { mainTexture = art, hideFlags = HideFlags.DontSave };
                }
                meshes.Add(mr, mat);
            }
            Debug.Log($"[Sunshore] F8 scenery: {sprites.Count} sprites, {meshes.Count} meshes");
        }

        bool showing;
        public void Show(Camera camera)
        {
            if (!showing)
            {
                foreach (var pair in meshes) if (pair.Key) pair.Key.sharedMaterial = materials[pair.Value];
                showing = true;
            }
            // Load the large ground tiles only as the camera approaches.
            if (!camera || pending.Count == 0) return;
            Vector3 center = camera.transform.position;
            float h = camera.orthographicSize, w = h * camera.aspect;
            for (int i = pending.Count - 1; i >= 0; --i)
            {
                var sr = pending[i];
                if (!sr) { pending.RemoveAt(i); continue; }
                var bounds = sr.bounds;
                if (Mathf.Abs(center.x - bounds.center.x) > w + bounds.extents.x + 32 ||
                    Mathf.Abs(center.y - bounds.center.y) > h + bounds.extents.y + 32) continue;
                pending.RemoveAt(i);
                Sprite s = sprites[sr];
                if (!copies.TryGetValue(s, out var copy))
                {
                    Texture2D tex = Twin(s.texture);
                    if (!tex) continue;
                    var pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                    copies[s] = copy = Sprite.Create(tex, s.rect, pivot, s.pixelsPerUnit, 0, SpriteMeshType.FullRect, s.border);
                }
                sr.sprite = copy;
            }
        }

        public void Restore()
        {
            if (!showing) return;
            pending.Clear();
            foreach (var pair in sprites)
                if (pair.Key) { pair.Key.sprite = pair.Value; pending.Add(pair.Key); }
            foreach (var pair in meshes) if (pair.Key) pair.Key.sharedMaterial = pair.Value;
            showing = false;
            foreach (var pair in sprites) if (pair.Key) Debug.Assert(pair.Key.sprite == pair.Value);
            foreach (var pair in meshes) if (pair.Key) Debug.Assert(pair.Key.sharedMaterial == pair.Value);
        }

        public void Dispose()
        {
            Restore();
            foreach (var copy in copies.Values) Object.Destroy(copy);
            foreach (var mat in materials.Values) Object.Destroy(mat);
        }
    }
}
