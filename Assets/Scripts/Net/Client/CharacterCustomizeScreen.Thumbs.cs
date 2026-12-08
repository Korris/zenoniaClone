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

        Grid hairStyles, faces, portrait;
        Grid[] AllGrids { get { return new[] { hairStyles, faces, portrait }; } }
        GameObject facePart, noFaceNote, eyePart;

        // Colour pickers (30/11, user: "chỉ hiện vòng tròn màu"): ONLY a round swatch filled with the colour, no label / card; the pick = a gold
        // ring around it. Art: character-flow/swatch (white disc + dark rim, tinted to the ramp base) + character-flow/swatch-ring.
        // Box: SwatchD disc, SwatchGap between discs, SwatchCols per row, rows centred in the tray, ring SwatchRing around the disc.
        const float SwatchD = 46f, SwatchGap = 16f, SwatchRing = 64f;
        const int SwatchCols = 6;
        sealed class Swatches
        {
            public string Name;
            public RectTransform Tray;
            public readonly List<Image> Discs = new List<Image>(), Rings = new List<Image>();
            public System.Action<int> Pick;
            public int Count { get { return Discs.Count; } }
        }
        Swatches hairColors, eyes, eyesOnly;
        Text hairHeader;

        void BuildHairPanel(RectTransform p)
        {
            hairHeader = Header(p, "HairStyleHeader", PanelW, 16f, "Hair Style", 150f);
            hairStyles = NewGrid("CcHairStyle", Sliced(p, "HairStyleTray", "tray", TrayX, 56f, TrayW, 176f, 1.6f).rectTransform, HeroPreviewStage.ThumbMode.Hair, 2.2f, -0.2f, 0, OnHairStyle, 0f, 1.75f, 0.45f);
            Header(p, "HairColorHeader", PanelW, 246f, "Hair Color", 150f);
            hairColors = new Swatches { Name = "CcHairColor", Tray = Sliced(p, "HairColorTray", "tray", TrayX, 286f, TrayW, 196f, 1.6f).rectTransform, Pick = OnHairColor };
        }

        void BuildFacePanel(RectTransform p)
        {
            facePart = UiKit.Rect(p, "FacePart", 0f, 0f, PanelW, PanelH).gameObject;
            Transform f = facePart.transform;
            Header(f, "FaceHeader", PanelW, 16f, "Face Style", 150f);
            faces = NewGrid("CcFace", Sliced(f, "FaceTray", "tray", TrayX, 56f, TrayW, FaceTrayH, 1.6f).rectTransform, HeroPreviewStage.ThumbMode.Face, 1.3f, -0.03f, 0, OnFace);
            Header(f, "EyeHeader", PanelW, 312f, "Eye Color", 150f);
            eyes = new Swatches { Name = "CcEye", Tray = Sliced(f, "EyeTray", "tray", TrayX, 350f, TrayW, 138f, 1.6f).rectTransform, Pick = OnEyeColor };
            // one face only (Warrior trickster-baked, user 30/11: "bảng bên phải chỉ có eye color"): the right panel holds the eye colours alone
            eyePart = UiKit.Rect(p, "EyePart", 0f, 0f, PanelW, PanelH).gameObject;
            Header(eyePart.transform, "EyeOnlyHeader", PanelW, 16f, "Eye Color", 150f);
            eyesOnly = new Swatches { Name = "CcEye", Tray = Sliced(eyePart.transform, "EyeOnlyTray", "tray", TrayX, 56f, TrayW, 160f, 1.6f).rectTransform, Pick = OnEyeColor };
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
            bool eyeOnly = choices.Faces == 1 && choices.EyeColors > 0;
            facePart.SetActive(choices.HasFaces && !eyeOnly);
            eyePart.SetActive(eyeOnly);
            noFaceNote.SetActive(!choices.HasFaces);
            int hs = choices.HairStyles;
            // 1-3 styles: one row of big cards; 4-6 (the shared per-gender list): 3 columns x 2 rows
            if (hs <= 3) Fill(hairStyles, hs, hs, hs == 3 ? 112f : 120f, 156f, hs == 3 ? 12f : 16f, 8f, choices.HairName); // 3 cards keep 16 of tray padding
            else Fill(hairStyles, hs, 3, 116f, 78f, 10f, 6f, choices.HairName);
            FillSwatches(hairColors, choices.HairColors, i => HeroPalettes.HairRamp(i) != null ? HeroPalettes.HairRamp(i)[2] : HeroPalettes.Hair(i));
            if (choices.HasFaces)
            {
                int rows = Mathf.Max(1, (choices.Faces + 3) / 4);
                Fill(faces, choices.Faces, 4, 88f, Mathf.Min(100f, (FaceTrayH - 12f - 6f * (rows - 1)) / rows), 8f, 6f, choices.FaceName);
                FillSwatches(eyeOnly ? eyesOnly : eyes, choices.EyeColors, choices.EyeColor);
                FillSwatches(eyeOnly ? eyes : eyesOnly, 0, null);
            }
            else { Fill(faces, 0, 1, 1f, 1f, 0f, 0f, null); FillSwatches(eyes, 0, null); FillSwatches(eyesOnly, 0, null); }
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

        /// <summary>n round swatches in rows of SwatchCols (a short last row centred), the block centred in the tray; tap = Pick(i).</summary>
        void FillSwatches(Swatches g, int n, System.Func<int, Color32> colour)
        {
            foreach (Image d in g.Discs) Destroy(d.transform.parent.gameObject);
            g.Discs.Clear();
            g.Rings.Clear();
            if (n <= 0) return;
            int cols = Mathf.Min(SwatchCols, n), rows = (n + cols - 1) / cols;
            float cell = SwatchRing, step = SwatchD + SwatchGap;
            float blockH = rows * SwatchD + (rows - 1) * SwatchGap, y0 = g.Tray.sizeDelta.y * 0.5f - blockH * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int row = i / cols, col = i % cols, inRow = Mathf.Min(cols, n - row * cols);
                float rowW = inRow * SwatchD + (inRow - 1) * SwatchGap;
                float cx = (g.Tray.sizeDelta.x - rowW) * 0.5f + col * step + SwatchD * 0.5f, cy = y0 + row * step + SwatchD * 0.5f;
                RectTransform box = UiKit.Rect(g.Tray, g.Name + i, cx - cell * 0.5f, cy - cell * 0.5f, cell, cell); // the tap target: disc + ring area
                Image hit = box.gameObject.AddComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0f);
                Image ring = Pic(box, "Ring", UiArt.Get("character-flow/swatch-ring"), 0f, 0f, cell, cell);
                Image disc = Pic(box, "Disc", UiArt.Get("character-flow/swatch"), (cell - SwatchD) * 0.5f, (cell - SwatchD) * 0.5f, SwatchD, SwatchD);
                disc.color = colour(i);
                ring.enabled = false;
                int k = i;
                Button b = box.gameObject.AddComponent<Button>();
                b.targetGraphic = hit;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => g.Pick(k));
                g.Discs.Add(disc);
                g.Rings.Add(ring);
            }
        }

        static void ShowSwatches(Swatches g, int picked)
        {
            for (int i = 0; i < g.Count; i++) g.Rings[i].enabled = i == picked;
        }

        Card NewCard(Grid g, int index, float x, float y, float w, float h, string text)
        {
            var c = new Card();
            c.Bg = Sliced(g.Tray, g.Name + index, "card", x, y, w, h, 2.2f);
            c.Bg.raycastTarget = true;
            bool twoLines = false;
            float labelH = string.IsNullOrEmpty(text) ? 0f : twoLines ? 32f : 18f, pad = string.IsNullOrEmpty(text) ? 8f : 5f;
            const float LabelBottom = 5f; // ChatGPT review 06/12: the names sat on the card's bottom edge
            float picH = h - labelH - pad - (labelH == 0f ? pad : LabelBottom - 2f), picW = g.Wide ? w - 2f * pad : Mathf.Min(w - 2f * pad, picH);
            Transform picParent = c.Bg.rectTransform;
            float px = (w - picW) * 0.5f, py = pad;
            c.Pic = UiKit.Rect(picParent, "Pic", px, py, picW, picH).gameObject.AddComponent<RawImage>();
            c.Pic.raycastTarget = false;
            c.Label = Txt(c.Bg.rectTransform, "Label", 4f, h - labelH - LabelBottom, w - 8f, labelH, text, 14, Ink, TextAnchor.MiddleCenter);
            c.Label.lineSpacing = 0.8f;
            c.Label.resizeTextForBestFit = true; c.Label.resizeTextMinSize = 12; c.Label.resizeTextMaxSize = 14; // min <= max, or best fit grows the window; 12 = ChatGPT's floor
            c.Label.verticalOverflow = VerticalWrapMode.Truncate;
            float ck = Mathf.Min(24f, picH * 0.5f);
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
            ShowSwatches(hairColors, look.hairColorIndex);
            for (int i = 0; i < faces.Count; i++) { int f = choices.FaceIds[i]; ShowCard(faces, i, id, With(look, l => l.faceStyle = f), f == look.faceStyle); }
            ShowSwatches(eyes, look.eyeColorIndex);
            ShowSwatches(eyesOnly, look.eyeColorIndex);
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
