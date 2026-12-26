using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Layout of the camp screen, three groups: the camp (background + heroes, in ChatGPT concept pixels of concept-c5-chatgpt.jpg 1670 x 941,
    /// scaled to cover the screen), the top-left title + back button (concept px) and the journal page (its own 768 x 1024 art pixels, ChatGPT's zone
    /// table). The two UI groups scale like a 1280 x 720 stage (1280 / 1670 of a concept pixel per stage unit, shrunk on small screens); the journal
    /// stays on the right edge, the title in the top-left corner.
    /// </summary>
    public sealed partial class CharacterCampScreen
    {
        const float ConceptW = 1670f, ConceptH = 941f, StageW = 1280f, StageH = 720f;
        // journal page: its own pixels (ChatGPT's CC_Journal, 768 x 1024), drawn 705 x 940 concept px flush with the right edge; zones = ChatGPT's
        // "phan vung UI" table for that image (x, y, w, h from its top-left); the class emblem zone is the whole 512 x 256 cell scaled up to look as big as on the concept
        const float JournalW = 768f, JournalH = 1024f, JournalShown = 940f / 1024f, JournalRight = 0f;
        static readonly Rect ClassArtZone = new Rect(114f, 52f, 540f, 270f), ClassNameZone = new Rect(120f, 290f, 528f, 80f), RoleZone = new Rect(120f, 370f, 528f, 45f);
        static readonly Rect NameLabelZone = new Rect(85f, 556f, 612f, 56f), FieldZone = new Rect(134f, 622f, 430f, 76f), DiceZone = new Rect(580f, 618f, 90f, 86f);
        static readonly Rect FlowerZone = new Rect(110f, 420f, 548f, 110f), NameFrameZone = new Rect(85f, 548f, 612f, 188f);
        static readonly Rect HintZone = new Rect(90f, 755f, 588f, 45f), CreateZone = new Rect(100f, 814f, 568f, 114f);
        // ChatGPT: name text padding 24 each side; Create text safe zone art x 112-528, y 40-120 of 640 x 160 = 80 / 28 journal px at 114 high
        const float FieldPadX = 24f, CreatePadX = 80f, CreatePadY = 28f;
        // top-left: back button and title plate
        // (ChatGPT: plate 451 x 113 at (115, 0), 9-slice 70 art px each end, text safe zone art y 42-118 of 160 = 30 concept px top and bottom)
        const float BackX = 12f, BackY = 5f, BackSize = 102f, TitleX = 115f, TitleY = 0f, TitleW = 451f, TitleH = 113f, TitlePadX = 49f, TitlePadY = 30f;
        // text sizes: title in concept px, the rest in journal px
        const int TitleSize = 40, ClassNameSize = 96, RoleSize = 40, NameLabelSize = 38, NameSize = 44, HintSize = 29, CreateSize = 50;

        static readonly Color NameInk = new Color32(0x54, 0x2B, 0x16, 0xFF); // ChatGPT: name text #542B16
        static readonly Color Brown = new Color32(0x5A, 0x34, 0x1C, 0xFF), BrownSoft = new Color32(0x6E, 0x48, 0x2C, 0xFF);
        static readonly Color HintInk = new Color32(0x5E, 0x42, 0x2E, 0xFF), HintBad = new Color32(0xB8, 0x45, 0x3A, 0xFF);
        static readonly Color TitleInk = new Color32(0xFF, 0xF1, 0xD6, 0xFF);
        static readonly Color CreateInk = new Color32(0xFF, 0xF1, 0xCE, 0xFF), CreateOutline = new Color32(0x46, 0x25, 0x14, 0xFF); // ChatGPT: #FFF1CE on #462514
        static readonly Color WoodShadow = new Color32(0x3A, 0x1E, 0x0C, 0xC0);

        // 9-slice borders (art px l, b, r, t) of the ChatGPT pieces, measured on the cut files (Tools/build-character-camp-art.py)
        static readonly Vector4 FieldBorder = new Vector4(48, 0, 48, 0), CreateBorder = new Vector4(112, 0, 112, 0), TitleBorder = new Vector4(70, 0, 70, 0);

        RectTransform root, camp, topLeft, journal;
        Text classNameText, roleText, hint;
        Image classArt;
        InputField input;
        Button createButton, backButton, diceButton;

        static Font Serif { get { Font f = Resources.Load<Font>("Fonts/CrimsonText/CrimsonText-Bold"); return f != null ? f : RoSoftTheme.ExtraBold; } }

        void Build()
        {
            root = UiKit.Fill(UiKit.Canvas(transform).transform, "CharacterCamp");
            UiKit.Panel(root, new Color32(0x2A, 0x1E, 0x14, 0xFF), true); // stops every touch reaching the game below; shows past the camp art only on odd screens

            camp = Group(root, "Camp", ConceptW, ConceptH, new Vector2(0.5f, 0.5f));
            BuildScene(camp);

            topLeft = Group(root, "TopLeft", TitleX + TitleW + 10f, BackY + BackSize + 10f, new Vector2(0f, 1f));
            backButton = ArtButton(topLeft, "CampBack", CharacterCampArt.One(CharacterCampArt.UiPath, "btn-back"), BackX, BackY, BackSize, BackSize, OnBack);
            Image plate = Sliced(topLeft, "TitlePlate", "title", TitleBorder, TitleX, TitleY, TitleW, TitleH);
            Text title = Label(plate.rectTransform, "Text", "Create Character", TitleSize, TitleInk, Serif);
            Inset(title.rectTransform, TitlePadX, TitlePadY, TitlePadX, TitlePadY);
            Shade(title, WoodShadow, 2f);

            journal = Group(root, "Journal", JournalW, JournalH, new Vector2(1f, 0.5f));
            BuildJournal(journal);
        }

        void BuildJournal(RectTransform page)
        {
            Pic(page, "Page", CharacterCampArt.One(CharacterCampArt.UiPath, "journal"), 0f, 0f, JournalW, JournalH).raycastTarget = true; // taps on the page stop here
            classArt = Pic(page, "ClassArt", null, ClassArtZone.x, ClassArtZone.y, ClassArtZone.width, ClassArtZone.height);
            classArt.preserveAspect = true;
            classNameText = Label(Box(page, "ClassName", ClassNameZone), "Text", "", ClassNameSize, Brown, Serif);
            classNameText.fontStyle = FontStyle.Italic;
            roleText = Label(Box(page, "Role", RoleZone), "Text", "", RoleSize, BrownSoft, Serif);
            roleText.fontStyle = FontStyle.Italic;
            Image flowers = Pic(page, "Flowers", CharacterCampArt.One(CharacterCampArt.UiPath, "flower-strip"), FlowerZone.x, FlowerZone.y, FlowerZone.width, FlowerZone.height);
            flowers.preserveAspect = true;
            Pic(page, "NameFrame", CharacterCampArt.One(CharacterCampArt.UiPath, "name-frame"), NameFrameZone.x, NameFrameZone.y, NameFrameZone.width, NameFrameZone.height);
            Label(Box(page, "NameLabel", NameLabelZone), "Text", "Character Name", NameLabelSize, Brown, Serif);

            Image field = Sliced(page, "CampNameField", "name-field", FieldBorder, FieldZone.x, FieldZone.y, FieldZone.width, FieldZone.height);
            field.raycastTarget = true;
            Text placeholder = Label(field.rectTransform, "Placeholder", "Enter a name", NameSize - 8, new Color32(0x9A, 0x84, 0x6C, 0xFF), Serif);
            placeholder.fontStyle = FontStyle.Italic;
            Text typed = Label(field.rectTransform, "Typed", "", NameSize, NameInk, Serif);
            Inset(placeholder.rectTransform, FieldPadX, 0f, FieldPadX, 2f);
            Inset(typed.rectTransform, FieldPadX, 0f, FieldPadX, 2f);
            input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = field; input.textComponent = typed; input.placeholder = placeholder;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = NameMax;
            input.customCaretColor = true; input.caretColor = Brown;
            input.onValidateInput = (text, pos, c) => HeroNameRules.IsNameChar(c) ? c : '\0'; // the server only takes letters, digits and _
            input.onValueChanged.AddListener(v => offlineStatus = ""); // a new name clears the last refusal
            diceButton = ArtButton(page, "CampDice", CharacterCampArt.One(CharacterCampArt.UiPath, "btn-dice"), DiceZone.x, DiceZone.y, DiceZone.width, DiceZone.height, OnDice);

            hint = Label(Box(page, "Hint", HintZone), "Text", Hint, HintSize, HintInk, Serif);
            hint.fontStyle = FontStyle.Italic;

            Image create = Sliced(page, "CampCreate", "btn-create", CreateBorder, CreateZone.x, CreateZone.y, CreateZone.width, CreateZone.height);
            create.raycastTarget = true;
            createButton = CharacterFlowKit.Clickable(create.rectTransform, create, Submit);
            Text label = Label(create.rectTransform, "Label", "Create Character", CreateSize, CreateInk, Serif);
            Inset(label.rectTransform, CreatePadX, CreatePadY, CreatePadX, CreatePadY);
            Outline(label, CreateOutline);
        }

        /// <summary>Keeps the camp covering the screen and the two UI groups at stage scale: title top-left, journal on the right edge, centred.</summary>
        void Fit()
        {
            float w = root.rect.width, h = root.rect.height;
            if (w <= 0f || h <= 0f) return;
            float cover = Mathf.Max(w / ConceptW, h / ConceptH);
            camp.localScale = new Vector3(cover, cover, 1f);
            float ui = Mathf.Min(w / StageW, h / StageH) * StageW / ConceptW; // one concept px in canvas units, on the stage
            topLeft.localScale = new Vector3(ui, ui, 1f);
            journal.localScale = new Vector3(ui * JournalShown, ui * JournalShown, 1f);
            topLeft.anchoredPosition = Vector2.zero;
            journal.anchoredPosition = new Vector2(-JournalRight * ui, 0f);
        }

        /// <summary>The journal shows a class: its illustration, name and role.</summary>
        void ShowClass()
        {
            shownClass = Class;
            CampHero hero = HeroOf(shownClass);
            classNameText.text = HeroClassDef.Get(shownClass).Title;
            roleText.text = hero != null ? hero.Role : "";
            Sprite art = hero != null ? CharacterCampArt.One(CharacterCampArt.UiPath, "class-art-" + hero.Art) : null;
            classArt.sprite = art;
            classArt.enabled = art != null;
            PlaceArrow();
        }

        // ---- small builders (concept px, top-left origin, y down) ----

        static RectTransform Group(RectTransform parent, string name, float w, float h, Vector2 anchor)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static RectTransform Box(Transform parent, string name, Rect r) { return UiKit.Rect(parent, name, r.x, r.y, r.width, r.height); }

        static Image Pic(Transform parent, string name, Sprite art, float x, float y, float w, float h)
        {
            Image img = UiKit.Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = art;
            img.enabled = art != null; // missing art: nothing, not a white box
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A 9-slice piece whose whole art height fits the box, so round ends stay round at any width.</summary>
        static Image Sliced(Transform parent, string name, string art, Vector4 border, float x, float y, float w, float h)
        {
            Image img = Pic(parent, name, CharacterCampArt.One(CharacterCampArt.UiPath, art, border), x, y, w, h);
            img.type = Image.Type.Sliced;
            if (img.sprite != null) img.pixelsPerUnitMultiplier = img.sprite.rect.height / h;
            return img;
        }

        static Button ArtButton(Transform parent, string name, Sprite art, float x, float y, float w, float h, System.Action onClick)
        {
            Image img = Pic(parent, name, art, x, y, w, h);
            img.preserveAspect = true;
            img.raycastTarget = true;
            return CharacterFlowKit.Clickable(img.rectTransform, img, onClick);
        }

        /// <summary>Text filling its box, centred both ways on the glyphs (ui-layout-rules: alignByGeometry).</summary>
        static Text Label(RectTransform box, string name, string text, int size, Color color, Font font)
        {
            RectTransform rt = UiKit.Fill(box, name);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.alignByGeometry = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        /// <summary>CSS-like padding inside the parent box (left, top, right, bottom).</summary>
        static void Inset(RectTransform rt, float l, float t, float r, float b) { rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }

        static void Shade(Text t, Color c, float d) { Shadow s = t.gameObject.AddComponent<Shadow>(); s.effectColor = c; s.effectDistance = new Vector2(d, -d); }

        static void Outline(Text t, Color c) { UnityEngine.UI.Outline o = t.gameObject.AddComponent<UnityEngine.UI.Outline>(); o.effectColor = c; o.effectDistance = new Vector2(2f, -2f); }
    }
}
