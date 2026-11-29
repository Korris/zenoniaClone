using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// The four choice grids of step 1. Every thumbnail is the real hero filmed by its own HeroPreviewStage in thumbnail mode (bald body + face layers,
    /// or bald body + hair), cropped to the head by HeadUv, so a card always matches what the game draws: Hair Style = each style in the current
    /// colour, Hair Color = the current style in each palette colour, Face Style = each face on the bald head (ChatGPT's "bald heads" cards),
    /// Eye Color = the current face's eyes in each iris colour. Grids are built per class (counts come from Choices) and laid out like CSS boxes:
    /// tray padding, fixed card size, gap, rows centred.
    /// </summary>
    public sealed partial class CharacterCustomizeScreen
    {
        const float TrayX = 26f, TrayW = 393f;
        const float FaceTrayH = 244f;   // 3 rows of 12 faces (male + female sets); the eye tray below takes 2 rows
        const float ThumbColumn = 18f; // world units per thumbnail slot: wide enough that a neighbour's hair never enters a crop
        static int originSeq;

        sealed class Card { public Image Bg, Check; public RawImage Pic; public Text Label; }

        sealed class Grid
        {
            public string Name;
            public RectTransform Tray;
            public HeroPreviewStage.ThumbMode Mode;
            public float Span, Dy;            // crop: side in skull widths, centre below the head anchor in skull widths
            public float SpanTop, DyTop;      // the same for a set whose anchor is the skull TOP with the real skull width (no face layers: RO Fantasy V3)
            public int Dir8;
            public float Dx;                  // crop centre right of the head anchor in skull widths (Eye Color: one eye)
            public bool Wide;                 // the picture fills the card's width (eye crops), else a square
            public HeroPreviewStage Stage;
            public readonly List<Card> Cards = new List<Card>();
            public System.Action<int> Pick;
            public int Count { get { return Cards.Count; } }
        }

        Grid hairStyles, hairColors, faces, eyes, portrait;
        Grid[] AllGrids { get { return new[] { hairStyles, hairColors, faces, eyes, portrait }; } }
        GameObject facePart, noFaceNote;
        Text hairHeader;

        void BuildHairPanel(RectTransform p)
        {
            hairHeader = Header(p, "HairStyleHeader", PanelW, 16f, "Hair Style", 150f);
            hairStyles = NewGrid("CcHairStyle", Sliced(p, "HairStyleTray", "tray", TrayX, 56f, TrayW, 176f, 1.6f).rectTransform, HeroPreviewStage.ThumbMode.Hair, 2.2f, -0.2f, 0, OnHairStyle, 0f, 1.75f, 0.45f);
            Header(p, "HairColorHeader", PanelW, 246f, "Hair Color", 150f);
            hairColors = NewGrid("CcHairColor", Sliced(p, "HairColorTray", "tray", TrayX, 286f, TrayW, 196f, 1.6f).rectTransform, HeroPreviewStage.ThumbMode.Hair, 2.1f, -0.2f, 0, OnHairColor, 0f, 1.6f, 0.45f);
        }

        void BuildFacePanel(RectTransform p)
        {
            facePart = UiKit.Rect(p, "FacePart", 0f, 0f, PanelW, PanelH).gameObject;
            Transform f = facePart.transform;
            Header(f, "FaceHeader", PanelW, 16f, "Face Style", 150f);
            faces = NewGrid("CcFace", Sliced(f, "FaceTray", "tray", TrayX, 56f, TrayW, FaceTrayH, 1.6f).rectTransform, HeroPreviewStage.ThumbMode.Face, 1.3f, -0.03f, 0, OnFace);
            Header(f, "EyeHeader", PanelW, 312f, "Eye Color", 150f);
            eyes = NewGrid("CcEye", Sliced(f, "EyeTray", "tray", TrayX, 350f, TrayW, 138f, 1.6f).rectTransform, HeroPreviewStage.ThumbMode.Eyes, 0.4f, 0.22f, 0, OnEyeColor, 0.27f); // one eye alone (no skin), centred in its card (ChatGPT reviews 1-2)
            // a class whose art paints the face on the body (no face layers): "Classic Appearance" (ChatGPT review 2): the class's own face as a portrait
            // rendered from the game, a neutral line, and the eye colour shown as fixed; presented as the class's look, never as a missing feature
            noFaceNote = UiKit.Rect(p, "NoFaces", 0f, 0f, PanelW, PanelH).gameObject;
            Transform n = noFaceNote.transform;
            Header(n, "NoFaceHeader", PanelW, 16f, "Face Style", 150f);
            RectTransform tray = Sliced(n, "ClassicTray", "tray", TrayX, 56f, TrayW, 274f, 1.6f).rectTransform;
            RectTransform area = UiKit.Rect(tray, "PortraitArea", 0f, 14f, TrayW, 168f);
            portrait = NewGrid("CcPortrait", area, HeroPreviewStage.ThumbMode.Head, 1.9f, -0.15f, 0, i => { }, 0f, 1.5f, 0.55f);
            Txt(tray, "ClassicTitle", 0f, 190f, TrayW, 30f, "Classic Appearance", 21, Ink, TextAnchor.MiddleCenter, Serif);
            Txt(tray, "ClassicText", 24f, 222f, TrayW - 48f, 40f, "This class uses its original face and eye color.", 15, InkSoft, TextAnchor.MiddleCenter);
            Header(n, "NoFaceEyeHeader", PanelW, 346f, "Eye Color", 150f);
            Image fixedCard = Sliced(n, "EyeFixed", "card", (PanelW - 190f) * 0.5f, 388f, 190f, 54f, 2.2f);
            Txt(fixedCard.rectTransform, "Text", 0f, 0f, 190f, 54f, "Fixed for this class", 15, InkSoft, TextAnchor.MiddleCenter);
        }

        static Grid NewGrid(string name, RectTransform tray, HeroPreviewStage.ThumbMode mode, float span, float dy, int dir8, System.Action<int> pick, float dx = 0f, float spanTop = 0f, float dyTop = 0f)
        {
            var g = new Grid { Name = name, Tray = tray, Mode = mode, Span = span, Dy = dy, Dx = dx, Dir8 = dir8, Pick = pick, SpanTop = spanTop > 0f ? spanTop : span, DyTop = spanTop > 0f ? dyTop : dy };
            TuneFromArgs(g);
            return g;
        }

        /// <summary>Test builds: "--cc-thumb CcFace=span,dy,dir8" (repeatable) overrides a grid's crop, so a capture can tune it without a rebuild.</summary>
        static void TuneFromArgs(Grid g)
        {
            if (ReleaseBuild.IsRelease) return;
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++)
            {
                bool top = a[i + 1].StartsWith(g.Name + "@top="); // "CcHairStyle@top=span,dy" tunes the skull-top sets
                if (a[i] != "--cc-thumb" || !(top || a[i + 1].StartsWith(g.Name + "="))) continue;
                string[] p = a[i + 1].Substring(g.Name.Length + (top ? 5 : 1)).Split(',');
                if (top)
                {
                    float t;
                    var ci = System.Globalization.CultureInfo.InvariantCulture;
                    if (p.Length > 0 && float.TryParse(p[0], System.Globalization.NumberStyles.Float, ci, out t)) g.SpanTop = t;
                    if (p.Length > 1 && float.TryParse(p[1], System.Globalization.NumberStyles.Float, ci, out t)) g.DyTop = t;
                    continue;
                }
                float v;
                int d;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (p.Length > 0 && float.TryParse(p[0], System.Globalization.NumberStyles.Float, inv, out v)) g.Span = v;
                if (p.Length > 1 && float.TryParse(p[1], System.Globalization.NumberStyles.Float, inv, out v)) g.Dy = v;
                if (p.Length > 2 && int.TryParse(p[2], out d)) g.Dir8 = d;
                if (p.Length > 3 && float.TryParse(p[3], System.Globalization.NumberStyles.Float, inv, out v)) g.Dx = v;
            }
        }

        /// <summary>Cards + thumbnail stages for the class on screen (rebuilt on every open: the counts depend on the class).</summary>
        void BuildThumbs()
        {
            facePart.SetActive(choices.HasFaces);
            noFaceNote.SetActive(!choices.HasFaces);
            int hs = choices.HairStyles;
            // 1-3 styles: one row of big cards; 4-6 (the shared per-gender list): 3 columns x 2 rows
            if (hs <= 3) Fill(hairStyles, hs, hs, hs == 3 ? 112f : 120f, 156f, hs == 3 ? 12f : 16f, 8f, choices.HairName); // 3 cards keep 16 of tray padding
            else Fill(hairStyles, hs, 3, 116f, 78f, 10f, 6f, choices.HairName);
            Fill(hairColors, choices.HairColors, 5, 70f, 88f, 7f, 6f, Choices.HairColorName);
            if (choices.HasFaces)
            {
                int rows = Mathf.Max(1, (choices.Faces + 3) / 4);
                Fill(faces, choices.Faces, 4, 88f, Mathf.Min(100f, (FaceTrayH - 12f - 6f * (rows - 1)) / rows), 8f, 6f, choices.FaceName);
                Fill(eyes, choices.EyeColors, 4, 90f, 64f, 6f, 4f, choices.EyeName);
            }
            else { Fill(faces, 0, 1, 1f, 1f, 0f, 0f, null); Fill(eyes, 0, 1, 1f, 1f, 0f, 0f, null); }
            Fill(portrait, choices.HasFaces ? 0 : 1, 1, 176f, 164f, 0f, 0f, i => "");
        }

        /// <summary>n cards in rows of `cols` (a short last row centred), the block centred in the tray; label inside the card's bottom.</summary>
        void Fill(Grid g, int n, int cols, float w, float h, float gapX, float gapY, System.Func<int, string> label)
        {
            foreach (Card c in g.Cards) Destroy(c.Bg.gameObject);
            g.Cards.Clear();
            if (g.Stage != null) { Destroy(g.Stage.gameObject); g.Stage = null; }
            if (n <= 0) return;
            int rows = (n + cols - 1) / cols;
            float blockH = rows * h + (rows - 1) * gapY, y0 = (g.Tray.rect.height > 0f ? g.Tray.rect.height : g.Tray.sizeDelta.y) * 0.5f - blockH * 0.5f;
            float trayW = g.Tray.sizeDelta.x;
            for (int i = 0; i < n; i++)
            {
                int row = i / cols, col = i % cols, inRow = Mathf.Min(cols, n - row * cols);
                float rowW = inRow * w + (inRow - 1) * gapX;
                g.Cards.Add(NewCard(g, i, (trayW - rowW) * 0.5f + col * (w + gapX), y0 + row * (h + gapY), w, h, label(i)));
            }
            Vector3 origin = new Vector3(-46000f - 4000f * (originSeq++ % 8), -26000f, 0f); // own spot per grid, apart from every other preview stage
            g.Stage = HeroPreviewStage.Create(transform, g.Cards[0].Pic, n, ThumbColumn, origin);
            g.Stage.Thumbnails(g.Mode);
            foreach (Card c in g.Cards) c.Pic.texture = g.Stage.Texture;
            g.Stage.SetActive(true);
        }

        Card NewCard(Grid g, int index, float x, float y, float w, float h, string text)
        {
            var c = new Card();
            c.Bg = Sliced(g.Tray, g.Name + index, "card", x, y, w, h, 2.2f);
            c.Bg.raycastTarget = true;
            bool twoLines = g == hairColors || g == eyes;
            float labelH = string.IsNullOrEmpty(text) ? 0f : twoLines ? 32f : 18f, pad = string.IsNullOrEmpty(text) ? 8f : 5f;
            float picH = h - labelH - pad - (labelH == 0f ? pad : 0f), picW = g.Wide ? w - 2f * pad : Mathf.Min(w - 2f * pad, picH);
            Transform picParent = c.Bg.rectTransform;
            float px = (w - picW) * 0.5f, py = pad;
            c.Pic = UiKit.Rect(picParent, "Pic", px, py, picW, picH).gameObject.AddComponent<RawImage>();
            c.Pic.raycastTarget = false;
            c.Label = Txt(c.Bg.rectTransform, "Label", 3f, h - labelH - 2f, w - 6f, labelH, text, 14, Ink, TextAnchor.MiddleCenter);
            c.Label.lineSpacing = 0.8f;
            c.Label.resizeTextForBestFit = true; c.Label.resizeTextMinSize = 12; c.Label.resizeTextMaxSize = 14; // min <= max, or best fit grows the window; 12 = ChatGPT's floor
            c.Label.verticalOverflow = VerticalWrapMode.Truncate;
            float ck = Mathf.Min(g == hairColors ? 20f : 24f, picH * 0.5f);
            c.Check = Pic(c.Bg.rectTransform, "Check", Kit("check"), w - ck - 2f, picH + pad - ck + 4f, ck, ck);
            int i = index;
            Button b = c.Bg.gameObject.AddComponent<Button>();
            b.targetGraphic = c.Bg;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => g.Pick(i));
            return c;
        }

        /// <summary>Highlights and thumbnail looks for the current pick (each stage only redraws a slot whose look changed).</summary>
        void RefreshThumbs(CharacterAppearanceData look)
        {
            HeroClass id = Class;
            for (int i = 0; i < hairStyles.Count; i++) ShowCard(hairStyles, i, id, With(look, l => l.hairStyle = i), i == look.hairStyle);
            for (int i = 0; i < hairColors.Count; i++) ShowCard(hairColors, i, id, With(look, l => l.hairColorIndex = i), i == look.hairColorIndex);
            for (int i = 0; i < faces.Count; i++) { int f = choices.FaceIds[i]; ShowCard(faces, i, id, With(look, l => l.faceStyle = f), f == look.faceStyle); }
            for (int i = 0; i < eyes.Count; i++) ShowCard(eyes, i, id, With(look, l => l.eyeColorIndex = i), i == look.eyeColorIndex);
            if (portrait.Count > 0) ShowCard(portrait, 0, id, look, false);
        }

        static CharacterAppearanceData With(CharacterAppearanceData look, System.Action<CharacterAppearanceData> edit)
        {
            CharacterAppearanceData c = look.Clone();
            edit(c);
            return c;
        }

        static void ShowCard(Grid g, int i, HeroClass id, CharacterAppearanceData look, bool picked)
        {
            g.Stage.Set(i, id, look, "", 1f);
            g.Stage.SetPose(i, g.Dir8);
            Card c = g.Cards[i];
            c.Bg.sprite = Kit(picked ? "card-selected" : "card");
            c.Check.enabled = picked;
        }

        void SetThumbsActive(bool on)
        {
            foreach (Grid g in AllGrids) if (g != null && g.Stage != null) g.Stage.SetActive(on && root != null && root.gameObject.activeSelf);
            if (on && IsShown) { shown = null; } // the stages cleared their slots: show the look again
        }

        /// <summary>Crops follow the heads (the body breathes): every frame after the stages drew.</summary>
        void LateUpdate()
        {
            if (!IsShown || nameStep) return;
            foreach (Grid g in AllGrids)
            {
                if (g == null || g.Stage == null) continue;
                for (int i = 0; i < g.Count; i++)
                {
                    RectTransform pic = g.Cards[i].Pic.rectTransform;
                    bool top = !choices.HasFaces;
                    Rect? uv = g.Stage.HeadUv(i, top ? g.SpanTop : g.Span, top ? g.DyTop : g.Dy, pic.sizeDelta.x / Mathf.Max(1f, pic.sizeDelta.y), g.Dx);
                    if (uv.HasValue) g.Cards[i].Pic.uvRect = uv.Value;
                }
            }
        }
    }
}
