using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>Quests chapter (pages 09-10): the active quests on the left (tap one), its objective, progress and reward on the right, and the full Quest Log.</summary>
    public sealed class StarJournalQuestSpread : StarJournalSpread
    {
        const int Rows = 7;
        readonly Image[] rows = new Image[Rows];
        readonly Text[] rowText = new Text[Rows];
        readonly List<QuestDef> shown = new List<QuestDef>();
        Text empty, title, body;
        int selected;

        public override int FirstPage { get { return 9; } }

        protected override void Build(RectTransform left, RectTransform right)
        {
            StarJournalDecor.Heading(left, "Quests", 198f, 82f, 340f, 58f, 46);
            for (int i = 0; i < Rows; i++)
            {
                int row = i;
                rows[i] = U.Img(left, "Row" + i, 185f, 160f + i * 54f, 370f, 46f, "chip", true);
                rowText[i] = U.Txt(rows[i].transform, "Text", 18f, 0f, 334f, 46f, "", 18, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
                rowText[i].resizeTextForBestFit = true; rowText[i].resizeTextMinSize = 12; rowText[i].resizeTextMaxSize = 18;
                U.Clickable(rows[i], () => { selected = row; Refresh(); });
            }
            empty = U.Txt(left, "Empty", 190f, 300f, 360f, 60f, "No active quests.\nVillagers with a ! have work for you.", 19, U.TextSoft, TextAnchor.MiddleCenter, RoSoftTheme.Bold);
            StarJournalDecor.Heading(right, "Objective", 663f, 82f, 330f, 58f, 46);
            title = U.Txt(right, "Title", 650f, 160f, 380f, 36f, "", 26, U.SkillName, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            U.Fit(title, 16, 26);
            body = U.Txt(right, "Body", 650f, 205f, 380f, 230f, "", 18, U.Text, TextAnchor.UpperLeft, RoSoftTheme.Bold);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.15f;
            new U.ArtButton(right, "OpenLog", 700f, 470f, 270f, 50f, "btn-primary", null, "Open Quest Log", 22, () => { StarJournal.Close(); QuestLogWindow.Open(); });
        }

        public override void Refresh()
        {
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            shown.Clear();
            foreach (QuestDef q in QuestCatalog.All)
            {
                QuestState s = p.Quests.StateOf(q);
                if (s == QuestState.Active || s == QuestState.ReadyToTurnIn) shown.Add(q);
            }
            if (selected >= shown.Count) selected = 0;
            empty.gameObject.SetActive(shown.Count == 0);
            for (int i = 0; i < Rows; i++)
            {
                bool has = i < shown.Count;
                rows[i].gameObject.SetActive(has);
                if (!has) continue;
                StarJournalArt.Set(rows[i], i == selected ? "chip-selected" : "chip");
                bool ready = p.Quests.StateOf(shown[i]) == QuestState.ReadyToTurnIn;
                rowText[i].text = shown[i].Title + (ready ? "  (ready)" : "");
                rowText[i].color = i == selected ? U.ButtonText : U.Text;
            }
            if (shown.Count == 0) { title.text = ""; body.text = "Your next adventure is waiting in the village."; return; }
            QuestDef d = shown[selected];
            title.text = d.Title;
            string progress = d.Count > 1 ? "\nProgress: " + p.Quests.ProgressOf(d) + " / " + d.Count : "";
            body.text = d.Objective + progress + "\n\n" + d.Description + "\n\nReward: " + d.RewardText(p.ClassId) + (d.GiverName != null ? "\nFrom: " + d.GiverName : "");
        }
    }

    /// <summary>Settings chapter (pages 11-12): music and sound switches (AudioPrefs, as the Settings window) and the full Settings window.</summary>
    public sealed class StarJournalSettingsSpread : StarJournalSpread
    {
        U.ArtButton music, sound;

        public override int FirstPage { get { return 11; } }

        protected override void Build(RectTransform left, RectTransform right)
        {
            StarJournalDecor.Heading(left, "Settings", 198f, 82f, 340f, 58f, 46);
            U.Txt(left, "MusicLabel", 200f, 190f, 160f, 44f, "Music", 22, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            music = new U.ArtButton(left, "Music", 390f, 190f, 140f, 44f, "btn-primary", "btn-primary-disabled", "On", 20, () => { AudioPrefs.MusicOn = !AudioPrefs.MusicOn; Refresh(); });
            U.Txt(left, "SoundLabel", 200f, 254f, 160f, 44f, "Sound", 22, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            sound = new U.ArtButton(left, "Sound", 390f, 254f, 140f, 44f, "btn-primary", "btn-primary-disabled", "On", 20, () => { AudioPrefs.SfxOn = !AudioPrefs.SfxOn; Refresh(); });
            StarJournalDecor.Heading(right, "More", 663f, 82f, 330f, 58f, 46);
            Text t = U.Txt(right, "Body", 660f, 170f, 350f, 200f, "Graphics, controls, monster names, account and hero change are in the Settings window.", 20, U.Text, TextAnchor.UpperLeft, RoSoftTheme.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            new U.ArtButton(right, "OpenSettings", 700f, 400f, 270f, 50f, "btn-primary", null, "Open Settings", 22, () => { StarJournal.Close(); SettingsWindow.Open(); });
        }

        public override void Refresh()
        {
            music.Set(true, AudioPrefs.MusicOn ? "On" : "Off");
            Swap(music, AudioPrefs.MusicOn);
            sound.Set(true, AudioPrefs.SfxOn ? "On" : "Off");
            Swap(sound, AudioPrefs.SfxOn);
        }

        /// <summary>Off = the grey enamel button, still pressable.</summary>
        static void Swap(U.ArtButton b, bool on) { b.Back.sprite = StarJournalArt.Get(on ? "btn-primary" : "btn-primary-disabled") ?? b.Back.sprite; }
    }
}
