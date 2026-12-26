using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Layout of the beach Select Character screen (ChatGPT concept docs/reference/character-camp/concept-c1-chatgpt.jpg, plan + zones
    /// select-character-asset-spec-chatgpt.txt), the sibling of the Create Character camp. Groups, all in ChatGPT's px:
    /// the beach (1670 x 941 concept px, cover-fit: background, sunshade, crab; foliage in front of the hero), the hero stand (concept px at
    /// stage scale, kept in the free space left of the journal: glow ring, the class's standing picture, sparkles, name plate, hold-to-delete),
    /// the title + back (top-left) and the journal (CC_Journal 768 x 1024 art px, shown 705 x 940 flush right: header, 2 x 3 cards, Play).
    /// Every picture is ChatGPT art cut by Tools/build-character-camp-art.py; text is set here (English).
    /// </summary>
    public sealed partial class CharacterListScreen
    {
        /// <summary>The beach screen replaces the RO Soft slot screen (false = the old one, CharacterListScreen.Build.cs, comes back).</summary>
        public const bool BeachSelect = true;

        const float ConceptW = 1670f, ConceptH = 941f, StageW = 1280f, StageH = 720f;
        const float JournalW = 768f, JournalH = 1024f, JournalShown = 940f / 1024f, JournalLeft = 965f; // concept x where the journal starts

        // concept px (ChatGPT "11.1 layout tong the" and "5. vi tri ghep")
        static readonly Rect BackZone = new Rect(14f, 9f, 102f, 102f), TitleZone = new Rect(115f, 0f, 470f, 113f), TitleTextZone = new Rect(144f, 16f, 377f, 72f);
        static readonly Rect StatusZone = new Rect(24f, 118f, 560f, 40f);
        static readonly Rect SunshadeZone = new Rect(0f, 90f, 360f, 360f), FoliageLeftZone = new Rect(-65f, 675f, 300f, 300f), FoliageRightZone = new Rect(748f, -25f, 360f, 360f), CrabZone = new Rect(98f, 449f, 124f, 99f);
        static readonly Rect HeroZone = new Rect(293f, 87f, 480f, 640f), RingZone = new Rect(293f, 630f, 480f, 120f), PlateZone = new Rect(224f, 739f, 592f, 148f);
        static readonly Rect DeleteZone = new Rect(840f, 777f, 72f, 72f), DeleteTouchZone = new Rect(830f, 767f, 92f, 92f), DeleteRingZone = new Rect(834f, 771f, 84f, 84f);
        // name plate art px (768 x 192)
        const float PlateArtW = 768f;
        static readonly Rect PlateGear = new Rect(150f, 47f, 88f, 88f), PlateName = new Rect(245f, 18f, 390f, 78f), PlateDivider = new Rect(247f, 98f, 386f, 10f), PlateClass = new Rect(234f, 110f, 412f, 52f);
        // journal art px (ChatGPT "12. layout ben trong clipboard")
        static readonly Rect HeadGear = new Rect(114f, 98f, 92f, 92f), HeadTitle = new Rect(214f, 94f, 346f, 94f), HeadBadge = new Rect(570f, 126f, 144f, 58f), HeadCount = new Rect(577f, 128f, 128f, 52f);
        static readonly Rect HeadUnderline = new Rect(228f, 181f, 294f, 12f), HeadDivider = new Rect(76f, 201f, 630f, 12f);
        static readonly Rect PlayZone = new Rect(110f, 783f, 560f, 150f), PlayTextZone = new Rect(210f, 809f, 360f, 94f);
        const float GridX = 74f, GridY = 222f, SlotCardW = 312f, SlotCardH = 164f, CardGapX = 12f, CardGapY = 16f;
        // card art px (640 x 336), scaled by SlotCardW / CardArtW
        const float CardArtW = 640f;
        static readonly Rect CardPortrait = new Rect(16f, 12f, 300f, 300f), CardName = new Rect(326f, 66f, 246f, 100f), CardNamePicked = new Rect(326f, 66f, 188f, 100f);
        static readonly Rect CardDivider = new Rect(326f, 182f, 270f, 12f), CardClass = new Rect(316f, 207f, 294f, 66f), CardTick = new Rect(514f, 0f, 112f, 112f);
        static readonly Rect CardPlus = new Rect(226f, 24f, 188f, 188f), CardCreate = new Rect(70f, 204f, 500f, 90f);
        // 9-slice borders (art px l, b, r, t): ChatGPT's tables
        static readonly Vector4 TitleBorder = new Vector4(70, 0, 70, 0), PlayBorder = new Vector4(112, 0, 112, 0), BadgeBorder = new Vector4(36, 0, 36, 0);
        // text sizes: title / plate in concept px, the rest in journal px (ChatGPT's screen sizes / 0.918)
        const int TitleSize = 46, PlateNameSize = 54, PlateClassSize = 30, HeadTitleSize = 70, CountSize = 40, CardNameSize = 36, CardClassSize = 21, CreateNewSize = 33, PlaySize = 72;

        static readonly Color PaperInk = new Color32(0x50, 0x29, 0x14, 0xFF), PaperInkSoft = new Color32(0x68, 0x41, 0x26, 0xFF); // ChatGPT: #502914, #684126
        static readonly Color ButtonInk = new Color32(0xFF, 0xF1, 0xCE, 0xFF), ButtonOutline = new Color32(0x46, 0x25, 0x14, 0xFF);
        static readonly Color TitleInk = new Color32(0xFF, 0xF1, 0xD6, 0xFF), WoodShadow = new Color32(0x3A, 0x1E, 0x0C, 0xC0);
        static readonly Color Teal = new Color32(0x13, 0x8F, 0x86, 0xFF), Warn = new Color32(0xA9, 0x43, 0x32, 0xFF);

        sealed class Card
        {
            public Image Face, Portrait, Tick, Plus, Divider;
            public Text Name, Info, Create;
            public RectTransform Rt, NameBox;
            public Button Button;
        }

        RectTransform beachScene, beachLeaves, beachFront, beachStand, beachTop, beachJournal, beachCorner;
        readonly Card[] cards = new Card[Rows];
        Image heroPic, ringSoft, ringCore, plateGear, plateDivider, deleteIcon, deleteRing, crabPic;
        readonly Image[] sparkles = new Image[6];
        Text plateName, plateClass, countText, playText, beachStatus;
        GameObject statusBox;
        Button beachBack, beachPlay, beachOffline, beachDirect;
        HoldToConfirmButton beachHold;
        Sprite[] crabFrames;

        static Sprite UiPiece(string name, Vector4 border = default(Vector4)) { return SelectCharacterArt.One(CharacterCampArt.UiPath, name, border); }
        static Sprite ScenePiece(string name) { return SelectCharacterArt.One(CharacterCampArt.ScenePath, name); }

        void BuildBeach()
        {
            root = UiKit.Fill(UiKit.Canvas(transform).transform, "CharacterSelectBeach");
            UiKit.Panel(root, new Color32(0x2A, 0x1E, 0x14, 0xFF), true); // stops every touch reaching the game below

            beachScene = BeachUi.Group(root, "Beach", ConceptW, ConceptH, new Vector2(0.5f, 0.5f));
            BeachUi.Pic(beachScene, "Sand", ScenePiece("select-beach"), new Rect(0f, 0f, ConceptW, ConceptH));
            BeachUi.Pic(beachScene, "FoliageRight", ScenePiece("select-foliage-right"), FoliageRightZone);
            BeachUi.Pic(beachScene, "Sunshade", ScenePiece("select-sunshade"), SunshadeZone);
            crabFrames = CharacterCampArt.Frames(CharacterCampArt.ScenePath, "crab", 4, 2, 8);
            crabPic = BeachUi.Pic(beachScene, "Crab", crabFrames.Length > 0 ? crabFrames[0] : null, CrabZone);
            crabPic.preserveAspect = true;

            beachFront = BeachUi.Group(root, "Stand", ConceptW, ConceptH, new Vector2(0f, 0.5f));
            BuildStand(beachFront);
            // the big leaves sit in front of the hero (cover-fit like the sand)
            beachLeaves = BeachUi.Group(root, "BeachFront", ConceptW, ConceptH, new Vector2(0.5f, 0.5f));
            BeachUi.Pic(beachLeaves, "FoliageLeft", ScenePiece("select-foliage-left"), FoliageLeftZone);
            beachStand = BeachUi.Group(root, "Plate", ConceptW, ConceptH, new Vector2(0f, 0.5f));
            BuildPlate(beachStand); // children of root draw in build order: sand, stand, leaves, plate, journal, title, corner

            beachJournal = BeachUi.Group(root, "Journal", JournalW, JournalH, new Vector2(1f, 0.5f));
            BuildJournal(beachJournal);

            beachTop = BeachUi.Group(root, "TopLeft", TitleZone.xMax + 10f, StatusZone.yMax + 10f, new Vector2(0f, 1f));
            beachBack = BeachUi.ArtButton(beachTop, "SelectBack", UiPiece("btn-back"), BackZone, OnBeachBack);
            Image plate = BeachUi.Sliced(beachTop, "TitlePlate", UiPiece("title", TitleBorder), TitleZone, 160f / TitleZone.height);
            plate.preserveAspect = false;
            Text title = BeachUi.Label(beachTop, "Title", TitleTextZone, "Select Character", TitleSize, TitleInk);
            BeachUi.Shade(title, WoodShadow, 2f);
            Image glass = CharacterFlowKit.RoPiece(beachTop, "StatusPlate", RoSoftSprites.Shape.Glass, StatusZone.x, StatusZone.y, StatusZone.width, StatusZone.height);
            statusBox = glass.gameObject;
            beachStatus = CharacterFlowKit.RoText(glass.transform, "Status", 12f, 0f, StatusZone.width - 24f, StatusZone.height, "", 17, RoSoftTheme.Ink);

            // online only: the old corner actions, small, bottom-left (ChatGPT's screen has no slot for them)
            beachCorner = BeachUi.Group(root, "Corner", 2f * CornerW + CornerGap, CornerH, new Vector2(0f, 0f));
            Text unused;
            beachOffline = CharacterFlowKit.RoButton(beachCorner, "PlayOffline", RoSoftSprites.Shape.Row, 0f, 0f, CornerW, CornerH, "Play Offline", 18, OnPlayOffline, out unused);
            beachDirect = CharacterFlowKit.RoButton(beachCorner, "DirectConnect", RoSoftSprites.Shape.Row, CornerW + CornerGap, 0f, CornerW, CornerH, "Connect (dev)", 18, () => ConnectScreenGui.ShowDevPage(), out unused);
        }

        /// <summary>Glow ring (two layers of one sprite: soft halo + core), the class's standing picture on its feet, sparkles round the ring.</summary>
        void BuildStand(RectTransform g)
        {
            Sprite ring = UiPiece("select-ring");
            ringSoft = BeachUi.Pic(g, "RingSoft", ring, RingZone);
            ringCore = BeachUi.Pic(g, "RingCore", ring, RingZone);
            foreach (Image r in new[] { ringSoft, ringCore }) { r.rectTransform.pivot = new Vector2(0.5f, 0.5f); r.rectTransform.anchoredPosition = new Vector2(RingZone.center.x, -RingZone.center.y); }
            heroPic = BeachUi.Pic(g, "SelectHero", null, HeroZone);
            heroPic.rectTransform.pivot = new Vector2(0.5f, 1f - SelectCharacterArt.HeroFeetY / SelectCharacterArt.HeroCellH);
            heroPic.rectTransform.anchoredPosition = new Vector2(HeroZone.center.x, -(HeroZone.y + HeroZone.height * SelectCharacterArt.HeroFeetY / SelectCharacterArt.HeroCellH));
            Sprite spark = UiPiece("select-sparkle");
            for (int i = 0; i < sparkles.Length; i++)
            {
                sparkles[i] = BeachUi.Pic(g, "Sparkle" + i, spark, new Rect(0f, 0f, 20f, 20f));
                sparkles[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                sparkles[i].preserveAspect = true;
            }
        }

        /// <summary>Name plate under the hero (gear, name, divider, class · level) and the hold-to-delete button on its right.</summary>
        void BuildPlate(RectTransform g)
        {
            float k = PlateZone.width / PlateArtW;
            Image plate = BeachUi.Pic(g, "NamePlate", UiPiece("select-nameplate"), PlateZone);
            plate.raycastTarget = true; // taps on the plate stop here
            Transform p = plate.transform;
            plateGear = BeachUi.Pic(p, "Gear", UiPiece("select-gear"), BeachUi.Scale(PlateGear, k));
            plateGear.preserveAspect = true;
            plateName = BeachUi.Label(p, "Name", BeachUi.Scale(PlateName, k), "", PlateNameSize, PaperInk, FontStyle.Italic);
            plateDivider = BeachUi.Pic(p, "Divider", UiPiece("select-divider"), BeachUi.Scale(PlateDivider, k));
            plateClass = BeachUi.Label(p, "Class", BeachUi.Scale(PlateClass, k), "", PlateClassSize, PaperInkSoft);

            deleteRing = BeachUi.Pic(g, "DeleteProgress", UiPiece("select-delete-progress"), DeleteRingZone);
            deleteRing.type = Image.Type.Filled;
            deleteRing.fillMethod = Image.FillMethod.Radial360;
            deleteRing.fillOrigin = (int)Image.Origin360.Top;
            deleteRing.fillClockwise = true;
            deleteRing.fillAmount = 0f;
            deleteIcon = BeachUi.Pic(g, "DeleteHero", UiPiece("select-delete"), DeleteZone);
            deleteIcon.preserveAspect = true;
            Image touch = UiKit.Panel(BeachUi.Box(g, "DeleteTouch", DeleteTouchZone), new Color(0f, 0f, 0f, 0f), true);
            beachHold = touch.gameObject.AddComponent<HoldToConfirmButton>();
            beachHold.Seconds = DeleteHoldSeconds;
            beachHold.Face = deleteIcon;
            beachHold.OnProgress = p01 => deleteRing.fillAmount = p01;
            beachHold.OnConfirmed = OnBeachDeleteHeld;
        }

        void BuildJournal(RectTransform page)
        {
            BeachUi.Pic(page, "Page", UiPiece("journal"), new Rect(0f, 0f, JournalW, JournalH)).raycastTarget = true; // taps on the page stop here
            BeachUi.Pic(page, "HeadGear", UiPiece("select-gear"), HeadGear).preserveAspect = true;
            BeachUi.Label(page, "HeadTitle", HeadTitle, "Characters", HeadTitleSize, PaperInk, FontStyle.Italic);
            Sprite badge = UiPiece("select-count-badge", BadgeBorder);
            BeachUi.Sliced(page, "CountBadge", badge, HeadBadge, badge != null ? badge.rect.height / HeadBadge.height : 1f);
            countText = BeachUi.Label(page, "Count", HeadCount, "", CountSize, PaperInk);
            BeachUi.Pic(page, "HeadUnderline", UiPiece("select-divider"), HeadUnderline);
            BeachUi.Pic(page, "HeadDivider", UiPiece("select-divider"), HeadDivider);
            for (int r = 0; r < Rows; r++) cards[r] = BuildBeachCard(page, r);

            Image play = BeachUi.Sliced(page, "SelectPlay", UiPiece("btn-create", PlayBorder), PlayZone, 160f / PlayZone.height);
            play.raycastTarget = true;
            beachPlay = CharacterFlowKit.Clickable(play.rectTransform, play, OnBeachPlay);
            playText = BeachUi.Label(page, "PlayText", PlayTextZone, "Play", PlaySize, ButtonInk);
            BeachUi.Outline(playText, ButtonOutline);
        }

        Card BuildBeachCard(RectTransform page, int r)
        {
            float k = SlotCardW / CardArtW;
            var c = new Card();
            Rect slot = new Rect(GridX + (r % 2) * (SlotCardW + CardGapX), GridY + (r / 2) * (SlotCardH + CardGapY), SlotCardW, SlotCardH);
            c.Face = BeachUi.Pic(page, "SlotCard" + r, UiPiece("select-card-normal"), slot);
            c.Face.raycastTarget = true;
            c.Rt = c.Face.rectTransform;
            c.Rt.pivot = new Vector2(0.5f, 0.5f); // pops about its centre
            c.Rt.anchoredPosition = new Vector2(slot.center.x, -slot.center.y);
            int index = r;
            c.Button = CharacterFlowKit.Clickable(c.Rt, c.Face, () => OnRow(index));
            Transform f = c.Face.transform;
            c.Portrait = BeachUi.Pic(f, "Portrait", null, BeachUi.Scale(CardPortrait, k));
            c.Portrait.preserveAspect = true;
            c.NameBox = BeachUi.Box(f, "NameBox", BeachUi.Scale(CardName, k));
            c.Name = BeachUi.Label(c.NameBox, "Text", "", CardNameSize, PaperInk, FontStyle.Italic);
            c.Divider = BeachUi.Pic(f, "Divider", UiPiece("select-divider"), BeachUi.Scale(CardDivider, k));
            c.Info = BeachUi.Label(f, "Class", BeachUi.Scale(CardClass, k), "", CardClassSize, PaperInkSoft);
            c.Tick = BeachUi.Pic(f, "Tick", UiPiece("select-tick"), BeachUi.Scale(CardTick, k));
            c.Tick.preserveAspect = true;
            c.Tick.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Rect tick = BeachUi.Scale(CardTick, k);
            c.Tick.rectTransform.anchoredPosition = new Vector2(tick.center.x, -tick.center.y);
            c.Plus = BeachUi.Pic(f, "Plus", UiPiece("select-plus"), BeachUi.Scale(CardPlus, k));
            c.Plus.preserveAspect = true;
            c.Create = BeachUi.Label(f, "CreateNew", BeachUi.Scale(CardCreate, k), "Create New", CreateNewSize, PaperInk);
            return c;
        }

        /// <summary>Keeps the beach covering the screen; the stand, title and journal at stage scale, the stand centred in the space left of the journal.</summary>
        void FitBeach()
        {
            float w = root.rect.width, h = root.rect.height;
            if (w <= 0f || h <= 0f) return;
            float cover = Mathf.Max(w / ConceptW, h / ConceptH);
            beachScene.localScale = beachLeaves.localScale = new Vector3(cover, cover, 1f);
            float ui = Mathf.Min(w / StageW, h / StageH) * StageW / ConceptW; // one concept px in canvas units, on the stage
            beachTop.localScale = beachStand.localScale = beachFront.localScale = new Vector3(ui, ui, 1f);
            beachJournal.localScale = new Vector3(ui * JournalShown, ui * JournalShown, 1f);
            beachCorner.localScale = new Vector3(ui * ConceptW / StageW, ui * ConceptW / StageW, 1f);
            beachCorner.anchoredPosition = new Vector2(16f * ui, 16f * ui);
            float free = w - (ConceptW - JournalLeft) * ui; // canvas units left of the journal
            float x = (free - JournalLeft * ui) * 0.5f;     // 0 on a 16:9 screen: exactly the concept
            beachFront.anchoredPosition = beachStand.anchoredPosition = new Vector2(x, 0f);
        }
    }
}
