using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Settings chapter (pages 13-14; mockup journal-ch07): the options of the Settings window as real controls in the book. Left "Sound and play": music, sound effects, other
    /// players' pets, every monster's name / HP. Right "Display": graphics level, render scale, dynamic resolution and the three 2.5D camera switches (the same prefs classes
    /// SettingsWindow edits: AudioPrefs, PetViewPrefs, MonsterLabelPrefs, GraphicsQuality, RenderScale, View25DCameraControl). "More settings" closes the book and opens the
    /// Settings window (hero change lives there). Switches are the kit's toggle art (s03); with --journal-style old they are On / Off buttons.
    /// </summary>
    public sealed partial class StarJournalSettingsSpread : StarJournalSpread
    {
        const float RowH = 46f, RowStep = 54f, RowY = 150f, LeftX = 180f, LeftW = 376f, RightX = 650f, RightW = 372f, Pad = 16f;
        readonly List<Action> refreshers = new List<Action>();

        public override int FirstPage { get { return 13; } }
        static readonly string[] SubCaptions = { "Sound & Play", "Display" };
        public override string[] SubNames { get { return SubCaptions; } }

        protected override void Build(RectTransform left, RectTransform right)
        {
            if (AstralJournalArt.MusicBox) { BuildMusic(left, right); return; } // Celestial Music Box: StarJournalSettingsSpread.MusicBox.cs
            StarJournalDecor.Heading(left, "Settings", 198f, 82f, 340f, 58f, 46);
            Switch(left, 0, LeftX, LeftW, "Music", () => AudioPrefs.MusicOn, on => AudioPrefs.MusicOn = on);
            Switch(left, 1, LeftX, LeftW, "Sound effects", () => AudioPrefs.SfxOn, on => AudioPrefs.SfxOn = on);
            Switch(left, 2, LeftX, LeftW, "Other players' pets", () => PetViewPrefs.ShowOthers, on => PetViewPrefs.ShowOthers = on);
            Switch(left, 3, LeftX, LeftW, "All monster names / HP", () => MonsterLabelPrefs.ShowAll, on => MonsterLabelPrefs.ShowAll = on);
            Text note = U.Txt(left, "Note", LeftX + 4f, RowY + 4 * RowStep + 10f, LeftW - 8f, 90f,
                "Monster names and HP show only for the monster you fight, unless you switch this on.", 17, U.TextSoft, TextAnchor.UpperLeft, RoSoftTheme.Bold);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;

            StarJournalDecor.Heading(right, "Display", 663f, 82f, 330f, 58f, 46);
            Segments(right, 0, "Graphics", new[] { "Low", "Medium", "High" }, () => (int)GraphicsQuality.Current, i => GraphicsQuality.Set((GraphicsQuality.Level)i));
            Segments(right, 1, "Resolution", RenderScale.Labels, () => RenderScale.StepIndex, RenderScale.SetStep);
            Switch(right, 2, RightX, RightW, "Dynamic resolution", () => RenderScale.Dynamic, RenderScale.SetDynamic);
            Switch(right, 3, RightX, RightW, "Rotate camera", () => View25DCameraControl.RotateOn, on => View25DCameraControl.RotateOn = on);
            Switch(right, 4, RightX, RightW, "Invert camera drag", () => View25DCameraControl.Invert, on => View25DCameraControl.Invert = on);
            Switch(right, 5, RightX, RightW, "Camera springs back", () => View25DCameraControl.SpringBack, on => View25DCameraControl.SpringBack = on);
            new U.ArtButton(right, "MoreSettings", RightX + (RightW - 250f) * 0.5f, RowY + 6 * RowStep + 14f, 250f, 48f, "btn-primary", null, "More settings", 21,
                () => { StarJournal.CloseNow(); SettingsWindow.Open(); });
        }

        public override void Refresh() { foreach (Action r in refreshers) r(); }

        /// <summary>The cream plate of a row with its caption on the left.</summary>
        static void RowPlate(RectTransform page, float x, float y, float w, string caption)
        {
            U.Img(page, "Row", x, y, w, RowH, "pill-count");
            U.Txt(page, "Caption", x + Pad, y, w * 0.58f, RowH, caption, 19, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
        }

        /// <summary>An on / off row: the switch art flips with the pref; old art = a blue On / grey Off button.</summary>
        void Switch(RectTransform page, int row, float x, float w, string caption, Func<bool> get, Action<bool> set)
        {
            float y = RowY + row * RowStep;
            RowPlate(page, x, y, w, caption);
            bool kit = AstralJournalArt.Active;
            Image img = U.Img(page, "Switch", x + w - Pad - 66f, y + (RowH - 32f) * 0.5f, 66f, 32f, kit ? AstralJournalArt.ToggleOn : "btn-primary", true);
            Text label = kit ? null : U.OnButton(img.transform, "On", 16);
            U.Clickable(img, () => { set(!get()); Refresh(); });
            refreshers.Add(() =>
            {
                bool on = get();
                if (kit) img.sprite = AstralJournalArt.Toggle(on);
                else { StarJournalArt.Set(img, on ? "btn-primary" : "btn-primary-disabled"); label.text = on ? "On" : "Off"; }
            });
        }

        /// <summary>A row of exclusive choices on the right of the caption: the chosen one blue with a cream label, the others cream.</summary>
        void Segments(RectTransform page, int row, string caption, string[] labels, Func<int> get, Action<int> set)
        {
            float y = RowY + row * RowStep;
            RowPlate(page, RightX, y, RightW, caption);
            float gap = 4f, bw = Mathf.Min(64f, (RightW * 0.42f - gap * (labels.Length - 1)) / labels.Length), total = bw * labels.Length + gap * (labels.Length - 1);
            float x0 = RightX + RightW - Pad + 4f - total;
            var chips = new Image[labels.Length];
            var texts = new Text[labels.Length];
            for (int j = 0; j < labels.Length; j++)
            {
                int index = j;
                chips[j] = U.Img(page, "Seg" + j, x0 + j * (bw + gap), y + 6f, bw, RowH - 12f, "chip", true);
                texts[j] = U.Txt(chips[j].transform, "Label", 0f, 0f, bw, RowH - 12f, labels[j], 15, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Fit(texts[j], 10, 15);
                U.Clickable(chips[j], () => { set(index); Refresh(); });
            }
            refreshers.Add(() =>
            {
                int now = get();
                for (int j = 0; j < chips.Length; j++)
                {
                    StarJournalArt.Set(chips[j], j == now ? "chip-selected" : "chip");
                    texts[j].color = j == now ? U.ButtonText : U.Text;
                }
            });
        }
    }
}
