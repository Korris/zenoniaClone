using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// The ONE menu button of the Astral Compass HUD, bottom centre: the closed Star Journal book (s09-00) rising over a navy label plate
    /// (s07-08) that reads "Star Journal" (PC adds the key cap B). A red dot (s05-10) shows while a skill point is free, a quest is ready
    /// to hand in or a new item waits in the bag. Tap = the journal's Bag chapter (StarJournal.Open); with `--ui-book off` it presses the
    /// old bag key. Box model: plate 196 x 44 (padding 10 / 24, centred text), book 64 wide over its top edge.
    /// </summary>
    public sealed partial class AstralHudJournalButton
    {
        const float PlateW = 196f, PlateH = 44f, BookW = 64f, Height = 92f;
        public readonly RectTransform Root;
        readonly GameObject dot;
        bool shownDot;
        float wait;

        /// <summary>Root is anchored at (anchor, bottom) with its pivot bottom-centre; the caller sets x / y (no scale: the press squash resets it).</summary>
        public AstralHudJournalButton(RectTransform parent, Vector2 anchor)
        {
            Root = RoHud.Box(parent, "StarJournalButton", anchor, 0f, 0f, PlateW, Height);
            Root.pivot = new Vector2(0.5f, 0f);
            TouchControls.Img(Root, null, Color.clear, true); // one touch target over book + plate
            RectTransform plate = RoHud.Box(Root, "Plate", new Vector2(0.5f, 0f), 0f, PlateH * 0.5f, PlateW, PlateH);
            AstralHud.Slice(plate, AstralHudArt.JournalPlate, 0.45f, PlateH * 0.5f);
            AstralHud.Put(Root, "Book", AstralHudArt.JournalBook, new Vector2(0.5f, 0f), 0f, PlateH + 10f, BookW, BookW * 0.95f);
            AstralHud.Txt(RoHud.Box(Root, "Label", new Vector2(0.5f, 0f), 0f, 13f, PlateW - 60f, 22f), "Star Journal", 17, AstralHud.PlateText, TextAnchor.MiddleCenter, true, AstralHud.PlateOutline);
            AstralHud.KeyCap(Root, new Vector2(0.5f, 0f), -PlateW * 0.5f + 36f, 13f, InputAdapter.KeyLabel(GameKey.Inventory), 20f);
            Image d = AstralHud.Put(Root, "Dot", AstralHudArt.DotRed, new Vector2(0.5f, 0f), 30f, PlateH + 42f, 20f, 20f);
            dot = d.gameObject;
            dot.SetActive(false);
            PaperHudPress.Tap(Root.gameObject, Open);
            NameTags.Occlude(Root);
        }

        static void Open()
        {
            if (UiWindows.ModalOpen || StarJournal.IsOpen) return;
            if (StarJournal.Enabled) StarJournal.Open(JournalTab.Bag);
            else TouchControls.Press(GameKey.Inventory); // --ui-book off: the old bag window
        }

        /// <summary>Every 0.25 s, also behind windows (the bag clears its new-item flags when it is open): sets the red dot.</summary>
        public void Tick(PlayerState p, float dt)
        {
            wait -= dt;
            if (wait > 0f) return;
            wait = 0.25f;
            NewItemFlags.Tick(p, UiScreens.IsOpen(UiScreen.Bag));
            bool on = p != null && (p.SkillPointsFree > 0 || NewItemFlags.Any || HudBadges.QuestReady(p.Quests));
            if (on == shownDot) return;
            shownDot = on;
            dot.SetActive(on);
        }
    }
}
