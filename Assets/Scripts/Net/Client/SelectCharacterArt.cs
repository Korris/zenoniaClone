using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Art of the beach Select Character screen (ChatGPT, docs/reference/character-camp/select-character-asset-spec-chatgpt.txt), cut by
    /// Tools/build-character-camp-art.py with the prefix select-: scene layers in Sprites/character-camp/ (select-beach, select-sunshade,
    /// select-foliage-*, select-hero-&lt;class&gt;), UI pieces in Sprites/ui/character-camp/ (select-nameplate, select-card-*, select-gear, ...).
    /// The Create Character pieces it reuses (title plate, back button, journal, create button, crab) come from the same folders.
    /// One standing picture per class (960 x 1280 cell, feet at (480, 1216)); the card portrait is a crop of the same picture.
    /// </summary>
    public static class SelectCharacterArt
    {
        /// <summary>Cell of a standing hero (art px) and ChatGPT's anchors in it, from its top-left.</summary>
        public const float HeroCellW = 960f, HeroCellH = 1280f, HeroFeetY = 1216f;
        /// <summary>ChatGPT's starting portrait crop (head and shoulders), from the cell's top-left. Per-class tweaks: PortraitShift.</summary>
        static readonly Rect PortraitCrop = new Rect(160f, 48f, 640f, 640f);
        static readonly Dictionary<string, Vector2> PortraitShift = new Dictionary<string, Vector2>(); // class art name -> (dx, dy) art px, after the art is in

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>Class art name used in file names (Wizard is drawn as the Battlemage).</summary>
        public static string ClassArt(HeroClass id)
        {
            switch (id)
            {
                case HeroClass.Wizard: return "battlemage";
                default: return HeroClassDef.Get(id).Name.ToLowerInvariant();
            }
        }

        /// <summary>A whole picture (cached; null when the file is missing), 9-sliced with border (art px l, b, r, t).</summary>
        public static Sprite One(string path, string name, Vector4 border = default(Vector4))
        {
            string key = path + name + border;
            Sprite s;
            if (cache.TryGetValue(key, out s)) return s;
            s = CharacterCampArt.One(path, name, border);
            cache[key] = s;
            return s;
        }

        /// <summary>The class's standing picture, pivot on the feet (0.5, 1 - 1216 / 1280).</summary>
        public static Sprite Hero(HeroClass id)
        {
            string name = "select-hero-" + ClassArt(id), key = "hero:" + name;
            Sprite s;
            if (cache.TryGetValue(key, out s)) return s;
            Texture2D tex = Resources.Load<Texture2D>(CharacterCampArt.ScenePath + name);
            s = tex == null ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 1f - HeroFeetY / HeroCellH), 100f, 0, SpriteMeshType.FullRect);
            if (tex == null) Debug.LogWarning("[ZenoniaProto] missing select art " + name);
            cache[key] = s;
            return s;
        }

        /// <summary>The class's card portrait: the head-and-shoulders crop of its standing picture.</summary>
        public static Sprite Portrait(HeroClass id)
        {
            string art = ClassArt(id), key = "portrait:" + art;
            Sprite s;
            if (cache.TryGetValue(key, out s)) return s;
            Sprite hero = Hero(id);
            s = null;
            if (hero != null)
            {
                Texture2D tex = hero.texture;
                float k = tex.width / HeroCellW; // a picture saved at another size keeps the same crop
                Vector2 shift;
                PortraitShift.TryGetValue(art, out shift);
                Rect r = new Rect((PortraitCrop.x + shift.x) * k, tex.height - (PortraitCrop.y + shift.y + PortraitCrop.height) * k, PortraitCrop.width * k, PortraitCrop.height * k);
                r.x = Mathf.Clamp(r.x, 0f, tex.width - r.width);
                r.y = Mathf.Clamp(r.y, 0f, tex.height - r.height);
                s = Sprite.Create(tex, r, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            cache[key] = s;
            return s;
        }
    }

    /// <summary>
    /// Small uGUI builders for the painted beach screens (layout in art / concept px, top-left origin, y down): pictures, 9-slices that keep
    /// their round ends, centred text with CSS-like padding. Same rules as the Create Character camp (ui-layout-rules: alignByGeometry).
    /// </summary>
    public static class BeachUi
    {
        public static Font Serif { get { Font f = Resources.Load<Font>("Fonts/CrimsonText/CrimsonText-Bold"); return f != null ? f : RoSoftTheme.ExtraBold; } }

        public static RectTransform Group(RectTransform parent, string name, float w, float h, Vector2 anchor)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Box(Transform parent, string name, Rect r) { return UiKit.Rect(parent, name, r.x, r.y, r.width, r.height); }

        public static Image Pic(Transform parent, string name, Sprite art, Rect r)
        {
            Image img = Box(parent, name, r).gameObject.AddComponent<Image>();
            img.sprite = art;
            img.enabled = art != null; // missing art: nothing, not a white box
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A 9-slice piece drawn at `scale` art px per box unit (the whole art height fits the box when scale = art h / box h).</summary>
        public static Image Sliced(Transform parent, string name, Sprite art, Rect r, float artPerUnit)
        {
            Image img = Pic(parent, name, art, r);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = artPerUnit;
            return img;
        }

        public static Button ArtButton(Transform parent, string name, Sprite art, Rect r, System.Action onClick)
        {
            Image img = Pic(parent, name, art, r);
            img.preserveAspect = true;
            img.raycastTarget = true;
            return CharacterFlowKit.Clickable(img.rectTransform, img, onClick);
        }

        /// <summary>One line of text filling its box, centred both ways on the glyphs; shrinks to fit (never wraps).</summary>
        public static Text Label(RectTransform box, string name, string text, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = UiKit.Fill(box, name);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = Serif;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.alignByGeometry = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.resizeTextForBestFit = true; // long names / "Battlemage · Lv. 100" shrink instead of spilling over the tick or portrait
            t.resizeTextMinSize = Mathf.Max(8, size / 2);
            t.resizeTextMaxSize = size;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        public static Text Label(Transform parent, string name, Rect r, string text, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            return Label(Box(parent, name, r), "Text", text, size, color, style);
        }

        /// <summary>CSS-like padding inside the parent box (left, top, right, bottom).</summary>
        public static void Inset(RectTransform rt, float l, float t, float r, float b) { rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }

        public static void Shade(Text t, Color c, float d) { Shadow s = t.gameObject.AddComponent<Shadow>(); s.effectColor = c; s.effectDistance = new Vector2(d, -d); }

        public static void Outline(Text t, Color c, float d = 2f) { UnityEngine.UI.Outline o = t.gameObject.AddComponent<UnityEngine.UI.Outline>(); o.effectColor = c; o.effectDistance = new Vector2(d, -d); }

        /// <summary>A rect scaled about the origin (art px of a piece drawn smaller / larger).</summary>
        public static Rect Scale(Rect r, float k) { return new Rect(r.x * k, r.y * k, r.width * k, r.height * k); }
    }
}
