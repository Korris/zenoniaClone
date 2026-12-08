using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Layout of both creation steps on a 1280 x 720 stage scaled to fit the screen and centred (like the hero select), numbers from ChatGPT's
    /// mockups x 0.766 (1672 px wide): docs/reference/ui/character-creation-appearance/mockup-chatgpt-2-appearance.png (step 1) and
    /// mockup-chatgpt-3-name-create.png (step 2). The live hero (HeroPreviewStage) moves between the two steps; the grids are in .Thumbs.cs.
    /// </summary>
    public sealed partial class CharacterCustomizeScreen
    {
        const float StageW = 1280f, StageH = 720f;
        // step 1
        const float PanelY = 128f, PanelW = 445f, PanelH = 496f, LeftX = 31f, RightX = 804f;
        const float HeroX = 640f, FeetY = 532f, HeroViewH = 410f, HeroColumnW = 26f, PedestalW = 250f, PedestalAspect = 500f / 197f, PedestalFeet = 0.36f;
        const float ArrowY = 352f, ArrowSize = 50f, ArrowDx = 128f;
        const float ButtonY = 641f, ButtonH = 58f, ButtonW = 236f;
        // step 2
        const float NamePanelX = 118f, NamePanelY = 120f, NamePanelW = 1044f, NamePanelH = 552f;
        const float NameHeroX = 338f, NameFeetY = 560f;
        const float InnerX = 482f, InnerY = 226f, InnerW = 636f, InnerH = 414f;

        RectTransform root, stage, step1, step2, heroRt, pedestalRt, stepBar;
        Text titleText, hint, status, nextLabel, createLabel;
        InputField input;
        Button createButton, nameBackButton, backButton, nextButton, diceButton, randomButton, clearButton;
        GameObject errorStrip;
        readonly Image[] stepPills = new Image[3];
        readonly Text[] stepLabels = new Text[3];

        /// <summary>Background, logo, title ribbon and pedestal shared with the hero select (its Fantasy kit, or the old hero-select-ro piece it reuses).</summary>
        static Sprite HeroSelectArt(string name) { return UiFantasyKit.Get(UiFantasyKit.HeroSelect, UiFantasyKit.HeroSelectOld, name, default(Vector4), default(Vector4)); }

        void Build()
        {
            root = UiKit.Fill(UiKit.Canvas(transform).transform, "CharacterCustomize");
            UiKit.Panel(root, Color.black, true); // also stops every touch reaching the game below
            RectTransform bg = UiKit.Fill(root, "Background");
            Image bgImage = bg.gameObject.AddComponent<Image>();
            bgImage.sprite = HeroSelectArt("bg");
            bgImage.raycastTarget = false;
            AspectRatioFitter fit = bg.gameObject.AddComponent<AspectRatioFitter>(); // covers any screen shape
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = bgImage.sprite != null ? bgImage.sprite.rect.width / bgImage.sprite.rect.height : StageW / StageH;

            stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
            stage.SetParent(root, false);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(StageW, StageH);

            Pic(stage, "Logo", HeroSelectArt("logo"), 20f, 12f, 225f, 78f);
            titleText = HeroSelectScreen.TitleBanner(stage, "Customize Character", 480f); // the Fantasy winged pill, shared with the hero select

            step1 = UiKit.Rect(stage, "Step1", 0f, 0f, StageW, StageH);
            step2 = UiKit.Rect(stage, "Step2", 0f, 0f, StageW, StageH);
            BuildStep2Frame(); // the wide panel sits behind the hero, so it is built before the shared pedestal / hero

            pedestalRt = Pic(stage, "Pedestal", HeroSelectArt("pedestal"), HeroX, FeetY, PedestalW, PedestalW / PedestalAspect, new Vector2(0.5f, 1f - PedestalFeet)).rectTransform;
            float viewW = HeroViewH * HeroColumnW / HeroPreviewStage.ViewH;
            heroRt = UiKit.Rect(stage, "Hero", 0f, 0f, viewW, HeroViewH);
            heroRt.pivot = new Vector2(0.5f, HeroPreviewStage.FeetFromBottom / HeroPreviewStage.ViewH); // the pivot is the feet
            preview = HeroPreviewStage.Create(transform, heroRt.gameObject.AddComponent<RawImage>(), 1, HeroColumnW);

            BuildStep1();
            BuildStep2Content();
            stepBar = BuildStepBar(stage);
        }

        void FitStage()
        {
            float s = Mathf.Min(root.rect.width / StageW, root.rect.height / StageH);
            if (s > 0f) stage.localScale = new Vector3(s, s, 1f);
        }

        // ---- step 1: Customize Character ----

        void BuildStep1()
        {
            RectTransform left = Sliced(step1, "HairPanel", "panel-tall", LeftX, PanelY, PanelW, PanelH, 2f).rectTransform;
            RectTransform right = Sliced(step1, "FacePanel", "panel-tall", RightX, PanelY, PanelW, PanelH, 2f).rectTransform;
            BuildHairPanel(left);
            BuildFacePanel(right);
            ArtButton(step1, "TurnLeft", "btn-arrow", HeroX - ArrowDx - ArrowSize * 0.5f, ArrowY - ArrowSize * 0.5f, ArrowSize, ArrowSize, () => OnTurn(-1));
            ArtButton(step1, "TurnRight", "btn-arrow", HeroX + ArrowDx - ArrowSize * 0.5f, ArrowY - ArrowSize * 0.5f, ArrowSize, ArrowSize, () => OnTurn(1), true);
            Text unused;
            backButton = KitButton(step1, "LookBack", "btn-white", "icon-back", 115f, ButtonY, 240f, ButtonH, "Back", 30, OnBack, out unused);
            randomButton = KitButton(step1, "Random", "btn-gold", "icon-dice", HeroX - ButtonW * 0.5f, ButtonY, ButtonW, ButtonH, "Random", 30, OnRandom, out unused);
            nextButton = KitButton(step1, "Next", "btn-teal", "icon-next", 932f, ButtonY, ButtonW, ButtonH, "Next", 30, OnNext, out nextLabel);
            // the label first, the chevron after it (ChatGPT: "NEXT >")
            nextButton.transform.Find("Row/Icon").SetAsLastSibling();
        }

        // ---- step 2: Name & Create ----

        void BuildStep2Frame()
        {
            Sliced(step2, "NamePanel", "panel-tall", NamePanelX, NamePanelY, NamePanelW, NamePanelH, 2f); // Fantasy: one panel skin for every big panel
        }

        void BuildStep2Content()
        {
            Image innerImg = Sliced(step2, "NameInner", "tray", InnerX, InnerY, InnerW, InnerH, 1.3f);
            innerImg.color = new Color(1f, 1f, 1f, 0.82f); // ChatGPT review: a touch less blue than the outer panel (the white panel shows through)
            RectTransform inner = innerImg.rectTransform; // ChatGPT review: the inner box recessed, not a second raised frame
            float cx = InnerW * 0.5f;
            Pic(inner, "Emblem", Kit("emblem-quill"), cx - 78f, 12f, 156f, 62f);
            Txt(inner, "Prompt", 0f, 70f, InnerW, 40f, "Choose a name for your adventure!", 24, InkSoft, TextAnchor.MiddleCenter, Serif);

            // name field (pill) + clear button inside its right end + the dice square beside it
            const float FieldX = 46f, FieldY = 118f, FieldW = 476f, FieldH = 58f;
            Image fieldBg = Sliced(inner, "Input", "name-field", FieldX, FieldY, FieldW, FieldH, 105f / FieldH);
            fieldBg.raycastTarget = true;
            RectTransform field = fieldBg.rectTransform;
            Text placeholder = Txt(field, "Placeholder", 26f, 0f, FieldW - 80f, FieldH, "Enter a name", 22, new Color32(0x77, 0x87, 0x9A, 0xFF), TextAnchor.MiddleLeft); // Fantasy hint grey blue
            Text typed = Txt(field, "Typed", 26f, 0f, FieldW - 80f, FieldH, "", 28, Ink, TextAnchor.MiddleLeft, Serif);
            placeholder.fontStyle = FontStyle.Italic;
            placeholder.horizontalOverflow = typed.horizontalOverflow = HorizontalWrapMode.Overflow;
            input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = fieldBg; input.textComponent = typed; input.placeholder = placeholder;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = NameMax;
            input.customCaretColor = true; input.caretColor = Ink;
            input.onValidateInput = (text, pos, c) => IsNameChar(c) ? c : '\0'; // the server only takes letters, digits and _
            input.onValueChanged.AddListener(v => { hintDirty = true; offlineStatus = ""; });
            clearButton = ArtButton(field, "Clear", "btn-clear", FieldW - 50f, (FieldH - 36f) * 0.5f, 36f, 36f, () => input.text = "");
            diceButton = ArtButton(inner, "Dice", "btn-dice", FieldX + FieldW + 12f, FieldY - 1f, 66f, 66f, OnDice); // the art's bevel sits low: 3 below geometric centre looks centred

            // the rule line: info icon + text centred as one row
            RectTransform ruleRow = UiKit.Rect(inner, "Rule", 0f, 190f, InnerW, 30f);
            var lay = ruleRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            lay.spacing = 8f; lay.childAlignment = TextAnchor.MiddleCenter;
            lay.childControlWidth = lay.childControlHeight = true; lay.childForceExpandWidth = lay.childForceExpandHeight = false;
            Image info = Pic(ruleRow, "Info", Kit("icon-info"), 0f, 0f, 1f, 1f);
            var ile = info.gameObject.AddComponent<LayoutElement>(); ile.preferredWidth = ile.preferredHeight = 22f;
            hint = Txt(ruleRow, "Hint", 0f, 0f, 1f, 1f, NameHint, 17, NameInk, TextAnchor.MiddleCenter);
            hint.horizontalOverflow = HorizontalWrapMode.Overflow;

            // thin blue-grey line (the painted divider stretched to the row) and a fresh star over its middle, so the star keeps its shape
            Pic(inner, "Divider", Kit("divider"), cx - 180f, 228f, 360f, 22f).preserveAspect = false;
            Pic(inner, "DividerStar", Kit("header-star"), cx - 9f, 230f, 18f, 18f);

            // error strip: pale red pill, icon + message centred; hidden when there is nothing to say
            Image strip = Sliced(inner, "Error", "error-strip", 56f, 258f, InnerW - 112f, 38f, 78f / 38f);
            errorStrip = strip.gameObject;
            var slay = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            slay.padding = new RectOffset(16, 16, 0, 0); slay.spacing = 8f; slay.childAlignment = TextAnchor.MiddleCenter;
            slay.childControlWidth = slay.childControlHeight = true; slay.childForceExpandWidth = slay.childForceExpandHeight = false;
            Image err = Pic(strip.rectTransform, "Icon", Kit("icon-error"), 0f, 0f, 1f, 1f);
            var ele = err.gameObject.AddComponent<LayoutElement>(); ele.preferredWidth = ele.preferredHeight = 24f;
            status = Txt(strip.rectTransform, "Status", 0f, 0f, 1f, 1f, "", 18, NameBad, TextAnchor.MiddleCenter, null, true);
            var sle = status.gameObject.AddComponent<LayoutElement>(); sle.flexibleWidth = 0f;

            Text unused;
            nameBackButton = KitButton(inner, "NameBack", "btn-white", "icon-back", 46f, 320f, 220f, 62f, "Back", 30, OnNameBack, out unused);
            createButton = KitButton(inner, "Create", "btn-teal", "icon-check", 306f, 320f, 290f, 62f, "Create Character", 26, Submit, out createLabel);
        }

        void ShowStatus(string s, bool bad)
        {
            bool on = nameStep && !string.IsNullOrEmpty(s);
            if (errorStrip.activeSelf != on) errorStrip.SetActive(on);
            status.text = s ?? "";
            status.color = bad ? NameBad : NameInk;
        }

        // ---- step bar: Select Class > Customize > Name & Create (the current step teal) ----

        static readonly string[] StepNames = { "Select Class", "Customize", "Name & Create" };
        static readonly string[] StepIcons = { "icon-step-class", "icon-step-face", "icon-step-name" };

        RectTransform BuildStepBar(Transform parent)
        {
            RectTransform bar = UiKit.Rect(parent, "StepBar", 0f, 0f, 10f, 40f);
            bar.pivot = new Vector2(0.5f, 0.5f);
            var lay = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            lay.spacing = 4f; lay.childAlignment = TextAnchor.MiddleCenter;
            lay.childControlWidth = lay.childControlHeight = true; lay.childForceExpandWidth = lay.childForceExpandHeight = false;
            bar.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            for (int i = 0; i < 3; i++)
            {
                if (i > 0)
                {
                    Image chev = Pic(bar, "Chevron" + i, Kit("icon-next"), 0f, 0f, 1f, 1f); // Fantasy: the white chevron with a navy rim
                    var cle = chev.gameObject.AddComponent<LayoutElement>(); cle.preferredWidth = 14f; cle.preferredHeight = 20f;
                }
                Image pill = Sliced(bar, "Step" + i, "step", 0f, 0f, 1f, 1f, 105f / 40f);
                var ple = pill.gameObject.AddComponent<LayoutElement>(); ple.preferredHeight = 40f;
                var play = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
                play.padding = new RectOffset(26, 26, 0, 2); play.spacing = 8f; play.childAlignment = TextAnchor.MiddleCenter;
                play.childControlWidth = play.childControlHeight = true; play.childForceExpandWidth = play.childForceExpandHeight = false;
                Image icon = Pic(pill.rectTransform, "Icon", Kit(StepIcons[i]), 0f, 0f, 1f, 1f);
                var ile = icon.gameObject.AddComponent<LayoutElement>(); ile.preferredWidth = ile.preferredHeight = 24f;
                Text t = Txt(pill.rectTransform, "Label", 0f, 0f, 1f, 1f, StepNames[i], 18, Ink, TextAnchor.MiddleCenter, Serif);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                stepPills[i] = pill;
                stepLabels[i] = t;
            }
            return bar;
        }

        /// <summary>Step 1 or 2: panels, title, the hero's place, the lit step pill.</summary>
        void ShowStep(bool name)
        {
            nameStep = name && Naming;
            step1.gameObject.SetActive(!nameStep);
            step2.gameObject.SetActive(nameStep);
            SetThumbsActive(!nameStep);
            titleText.text = nameStep ? "Name & Create" : "Customize Character";
            nextLabel.text = Naming ? "Next" : "Confirm";
            float x = nameStep ? NameHeroX : HeroX, feet = nameStep ? NameFeetY : FeetY;
            heroRt.anchoredPosition = new Vector2(x, -feet);
            float pw = nameStep ? 290f : PedestalW;
            pedestalRt.sizeDelta = new Vector2(pw, pw / PedestalAspect);
            pedestalRt.anchoredPosition = new Vector2(x, -feet);
            stepBar.anchoredPosition = new Vector2(StageW * 0.5f, nameStep ? -172f : -101f); // ChatGPT review 1: off the ribbon, 8 above the panels
            for (int i = 0; i < 3; i++)
            {
                bool lit = i == (nameStep ? 2 : 1);
                stepPills[i].sprite = Kit(lit ? "step-active" : "step");
                stepLabels[i].color = lit ? Cream : Ink;
                Shadow sh = stepLabels[i].GetComponent<Shadow>();
                if (lit && sh == null) { sh = stepLabels[i].gameObject.AddComponent<Shadow>(); sh.effectColor = ButtonShadow; sh.effectDistance = new Vector2(1f, -1f); }
                if (sh != null) sh.enabled = lit;
            }
            if (nameStep) { previewDir = 0; preview.SetPose(0, previewDir); input.ActivateInputField(); } // facing the player: a last look at face and hair
            hintDirty = true;
        }
    }
}
