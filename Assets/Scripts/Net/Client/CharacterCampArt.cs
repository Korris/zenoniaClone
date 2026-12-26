using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Art of the Create Character camp (ChatGPT, docs/reference/character-camp/create-character-asset-spec-chatgpt.txt), cut into game files by
    /// Tools/build-character-camp-art.py: the scene in Resources/Sprites/character-camp/ (beach, hero sheets, hearth, flame, crab), the UI pieces in
    /// Resources/Sprites/ui/character-camp/. Sheets are cols x rows grids of equal cells read left to right, top row first.
    /// </summary>
    public static class CharacterCampArt
    {
        public const string ScenePath = "Sprites/character-camp/", UiPath = "Sprites/ui/character-camp/";

        /// <summary>One texture of Resources/{path}{name}.png as a single sprite (null when missing), 9-sliced with border (art px l, b, r, t).</summary>
        public static Sprite One(string path, string name, Vector4 border = default(Vector4))
        {
            Texture2D tex = Resources.Load<Texture2D>(path + name);
            if (tex == null) { Debug.LogWarning("[ZenoniaProto] missing camp art " + path + name); return null; }
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        /// <summary>The first `count` cells of a cols x rows sheet (empty array when missing).</summary>
        public static Sprite[] Frames(string path, string name, int cols, int rows, int count)
        {
            Texture2D tex = Resources.Load<Texture2D>(path + name);
            if (tex == null) { Debug.LogWarning("[ZenoniaProto] missing camp sheet " + path + name); return new Sprite[0]; }
            int cw = tex.width / cols, ch = tex.height / rows;
            var frames = new Sprite[Mathf.Min(count, cols * rows)];
            for (int i = 0; i < frames.Length; i++)
            {
                int c = i % cols, r = i / cols;
                frames[i] = Sprite.Create(tex, new Rect(c * cw, tex.height - (r + 1) * ch, cw, ch), new Vector2(0.5f, 0.1f), 100f, 0, SpriteMeshType.FullRect);
            }
            return frames;
        }
    }

    /// <summary>
    /// Plays a sprite sheet on a UI Image at a fixed rate; `phase` (0..1 of the loop) de-syncs heroes that share a rate. With EnableBlend the next
    /// cell fades in over the last part of each frame (a child Image on top), so ChatGPT's redrawn cells flow into each other instead of popping.
    /// </summary>
    public sealed class CampFlipbook : MonoBehaviour
    {
        /// <summary>Share of each frame spent fading into the next one (the rest holds the cell still).</summary>
        const float BlendShare = 0.55f;

        public Sprite[] Frames;
        public float Fps;
        public float Phase;
        /// <summary>Follow another sheet instead of the clock: frame = Map[leader's frame] (the crab reaching for the Archer's cake, ChatGPT sync table).</summary>
        public CampFlipbook Leader;
        public int[] Map;
        Image image, next;
        int shown = -1, shownNext = -1;

        public static CampFlipbook On(Image image, Sprite[] frames, float fps, float phase)
        {
            CampFlipbook f = image.gameObject.AddComponent<CampFlipbook>();
            f.image = image; f.Frames = frames; f.Fps = fps; f.Phase = phase;
            if (frames.Length > 0) image.sprite = frames[0];
            image.enabled = frames.Length > 0;
            return f;
        }

        /// <summary>Cross-fade each cell into the next (adds a same-size overlay Image as a child).</summary>
        public void EnableBlend()
        {
            if (next != null) return;
            var go = new GameObject("Blend", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(image.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            next = go.GetComponent<Image>();
            next.raycastTarget = false;
            next.preserveAspect = image.preserveAspect;
            next.color = new Color(1f, 1f, 1f, 0f);
        }

        float Position() { return Time.unscaledTime * Fps + Phase * Frames.Length; }

        /// <summary>The frame the clock is on (also what a follower reads, so it never lags a frame behind its leader).</summary>
        public int Frame() { return Frames == null || Frames.Length == 0 || Fps <= 0f ? 0 : (int)Position() % Frames.Length; }

        void Update()
        {
            if (Frames == null || Frames.Length < 2) return;
            int i;
            if (Leader != null && Map != null && Map.Length > 0) i = Mathf.Clamp(Map[Leader.Frame() % Map.Length], 0, Frames.Length - 1);
            else if (Fps > 0f) i = Frame();
            else return;
            if (i != shown) { shown = i; image.sprite = Frames[i]; }
            if (next == null || Fps <= 0f) return;
            int j = (i + 1) % Frames.Length;
            if (j != shownNext) { shownNext = j; next.sprite = Frames[j]; }
            float frac = Position() % 1f;
            float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((frac - (1f - BlendShare)) / BlendShare));
            next.color = new Color(1f, 1f, 1f, a);
        }
    }
}
