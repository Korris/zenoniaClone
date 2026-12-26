using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Astral Compass UI kit (HUD PC / mobile + Star Journal, 23/12/2026; design ChatGPT pham tan, docs/reference/ui/hud-redesign-261223/):
    /// painted pieces cut from 20 sheets by Tools/cut-green-key-ui-sheet-indexed.py into Resources/Sprites/ui/astral-compass/sNN-KK.png
    /// (sheet NN, piece KK in reading order; see docs/reference/ui/hud-redesign-261223/sheets/_index-sNN.jpg). Callers name pieces through
    /// their own alias tables (AstralHudArt, AstralJournalArt), never by raw file names spread in layout code.
    /// Get = plain sprite (pivot centre). Sliced = 9-slice with the border a fraction of the SHORT side (frames painted as plain boxes with
    /// full corners, so 0.3 keeps the corner ornaments out of the stretch).
    /// </summary>
    public static class AstralCompassArt
    {
        const string Dir = "Sprites/ui/astral-compass/";
        static readonly Dictionary<string, Sprite> plain = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite> sliced = new Dictionary<string, Sprite>();

        /// <summary>The kit is installed (first piece present); false = callers keep the old look.</summary>
        public static bool Ready => Resources.Load<Texture2D>(Dir + "s01-00") != null;

        /// <summary>Plain sprite of piece `id` ("s07-03"), null when missing.</summary>
        public static Sprite Get(string id)
        {
            if (plain.TryGetValue(id, out Sprite s)) return s;
            Texture2D t = Load(id);
            s = t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            plain[id] = s;
            return s;
        }

        /// <summary>9-slice sprite of piece `id`, border = `frac` x the short side on all four edges.</summary>
        public static Sprite Sliced(string id, float frac = 0.3f)
        {
            string key = id + "@" + frac.ToString("0.00");
            if (sliced.TryGetValue(key, out Sprite s)) return s;
            Texture2D t = Load(id);
            if (t != null)
            {
                float b = Mathf.Floor(Mathf.Min(t.width, t.height) * Mathf.Clamp(frac, 0.05f, 0.49f));
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            }
            sliced[key] = s;
            return s;
        }

        /// <summary>9-slice sprite with its own border per axis: left/right = `fx` x the width, top/bottom = `fy` x the height (long labels with ornate ends).</summary>
        public static Sprite SlicedXY(string id, float fx, float fy)
        {
            string key = id + "@" + fx.ToString("0.00") + "x" + fy.ToString("0.00");
            if (sliced.TryGetValue(key, out Sprite s)) return s;
            Texture2D t = Load(id);
            if (t != null)
            {
                float bx = Mathf.Floor(t.width * Mathf.Clamp(fx, 0.02f, 0.49f)), by = Mathf.Floor(t.height * Mathf.Clamp(fy, 0.02f, 0.49f));
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bx, by, bx, by));
            }
            sliced[key] = s;
            return s;
        }

        /// <summary>Explorer's Chronicle kit (23/12/2026, ChatGPT: the Select Character notebook look): pieces "eNN-KK" in Resources/Sprites/ui/explorer-chronicle/
        /// (docs/reference/ui/hud-redesign-261223/explorer-chronicle/_index-eNN.jpg). Same loader; the alias tables pick e-ids while it is installed.</summary>
        const string ExplorerDir = "Sprites/ui/explorer-chronicle/";
        public static bool ExplorerReady => Resources.Load<Texture2D>(ExplorerDir + "e01-00") != null;

        /// <summary>Flat PC HUD kit (e09, 23/12/2026, "HUD PC R3"): installed when its first piece (the status panel) is present.</summary>
        public static bool FlatReady => Resources.Load<Texture2D>(ExplorerDir + "e09-00") != null;

        /// <summary>Celestial Music Box shell (e04, 23/12/2026): the Star Journal's default look while its body piece is installed.</summary>
        public static bool MusicBoxReady => ExplorerReady && Resources.Load<Texture2D>(ExplorerDir + "e04-00") != null;

        static Texture2D Load(string id)
        {
            Texture2D t = Resources.Load<Texture2D>((id.Length > 0 && id[0] == 'e' ? ExplorerDir : Dir) + id);
            if (t != null) { t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; }
            else Debug.LogWarning("[ZenoniaProto] Astral Compass piece missing: " + id);
            return t;
        }

        /// <summary>Image child of `parent` showing piece `id`: plain (preserveAspect) or 9-slice when `slice` > 0 (`unitsPerPx` = on-screen
        /// units per source pixel of the border, so corners keep the same size whatever the box size).</summary>
        public static Image Image(Transform parent, string name, string id, float slice = 0f, float unitsPerPx = 0.25f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            if (slice > 0f)
            {
                img.sprite = Sliced(id, slice);
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.01f, unitsPerPx); // border units = border px / multiplier (ppu 100 = canvas ref ppu)
            }
            else
            {
                img.sprite = Get(id);
                img.preserveAspect = true;
            }
            img.raycastTarget = false;
            return img;
        }
    }
}
