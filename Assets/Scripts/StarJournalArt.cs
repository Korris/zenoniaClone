using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Pieces of the Asteria Star Journal (book menu), painted by ChatGPT and cut by Tools/cut-ui-paper-sheet.py
    /// (configs Tools/ui-star-journal-sheets/*.json) into Resources/Sprites/ui/star-journal/. 9-slice borders come from the json the tool
    /// writes (Resources/Data/ui/star-journal-borders.json, "star-journal/&lt;piece&gt;": [left, bottom, right, top] in source px).
    /// Nothing here draws: a missing piece is logged once and shown as nothing.
    /// </summary>
    public static class StarJournalArt
    {
        public const string Folder = "Sprites/ui/star-journal/";
        const string BordersPath = "Data/ui/star-journal-borders";
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Dictionary<string, Vector4> borders;

        /// <summary>Like Get, without the missing-piece warning (optional pieces).</summary>
        public static Sprite TryGet(string piece)
        {
            if (!cache.ContainsKey(piece) && !(AstralJournalArt.Active && (AstralJournalArt.IsKitId(piece) || AstralJournalArt.Resolve(piece) != null)) && Resources.Load<Texture2D>(Folder + piece) == null) { cache[piece] = null; return null; }
            return Get(piece);
        }

        public static Sprite Get(string piece)
        {
            if (string.IsNullOrEmpty(piece)) return null;
            Sprite s;
            if (cache.TryGetValue(piece, out s)) return s;
            if (AstralJournalArt.Active) // Astral Compass Edition: the kit piece takes the place of the old one (AstralJournalArt table)
            {
                s = AstralJournalArt.IsKitId(piece) ? AstralCompassArt.Get(AstralJournalArt.Box(piece)) : AstralJournalArt.Resolve(piece); // "s10-01" = a kit piece by id
                if (s != null) { cache[piece] = s; return s; }
            }
            var tex = Resources.Load<Texture2D>(Folder + piece);
            if (tex == null) { Debug.LogWarning("[ZenoniaProto] Star Journal: missing piece " + piece); cache[piece] = null; return null; }
            tex.wrapMode = TextureWrapMode.Clamp;
            Vector4 b;
            Borders().TryGetValue(piece, out b);
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b);
            s.name = piece;
            cache[piece] = s;
            return s;
        }

        static Dictionary<string, Vector4> Borders()
        {
            if (borders != null) return borders;
            borders = new Dictionary<string, Vector4>();
            var json = Resources.Load<TextAsset>(BordersPath);
            if (json == null) return borders;
            foreach (Match m in Regex.Matches(json.text, "\"(?:star-journal/)?([^\"/]+)\"\\s*:\\s*\\[\\s*([\\d.]+)\\s*,\\s*([\\d.]+)\\s*,\\s*([\\d.]+)\\s*,\\s*([\\d.]+)\\s*\\]"))
                borders[m.Groups[1].Value] = new Vector4(F(m.Groups[2].Value), F(m.Groups[3].Value), F(m.Groups[4].Value), F(m.Groups[5].Value));
            return borders;
        }

        static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        /// <summary>
        /// Puts a piece on an image. 9-slice pieces are sliced with `sliceScale` = on-screen units per source px of the border; 0 = fit the
        /// art's height to the image's (a pill / button keeps its round caps whatever its size, ui-layout-rules Sổ lỗi 19/11). Other pieces keep their aspect.
        /// </summary>
        public static void Set(Image img, string piece, float sliceScale = 0f)
        {
            Sprite s = Get(piece);
            img.sprite = s;
            img.enabled = s != null;
            bool sliced = s != null && s.border != Vector4.zero;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.preserveAspect = !sliced;
            if (sliced && sliceScale <= 0f) sliceScale = Mathf.Max(1f, img.rectTransform.sizeDelta.y) / s.rect.height;
            img.pixelsPerUnitMultiplier = sliced ? 1f / Mathf.Max(0.01f, sliceScale) : 1f; // border px / multiplier = border units
        }
    }
}
