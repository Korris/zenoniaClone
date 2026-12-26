using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>Quests chapter (pages 09-10): the active quests on the left (tap one), its objective, progress and reward on the right, and the full Quest Log.</summary>
    public sealed partial class StarJournalQuestSpread : StarJournalSpread
    {
        const int Rows = 7;
        readonly Image[] rows = new Image[Rows];
        readonly Text[] rowText = new Text[Rows];
        readonly List<QuestDef> shown = new List<QuestDef>();
        Text empty, title, body;
        int selected;

        public override int FirstPage { get { return 11; } }
        static readonly string[] SubCaptions = { "Quests", "Objective" };
        public override string[] SubNames { get { return SubCaptions; } }

        protected override void Build(RectTransform left, RectTransform right)
        {
            if (AstralJournalArt.MusicBox) { BuildMusic(left, right); return; } // Celestial Music Box: StarJournalQuestSpread.MusicBox.cs
            StarJournalDecor.Heading(left, "Quests", 198f, 82f, 340f, 58f, 46);
            for (int i = 0; i < Rows; i++)
            {
                int row = i;
                rows[i] = U.Img(left, "Row" + i, 185f, 160f + i * 54f, 370f, 46f, "chip", true);
                rowText[i] = U.Txt(rows[i].transform, "Text", 18f, 0f, 334f, 46f, "", 18, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
                rowText[i].resizeTextForBestFit = true; rowText[i].resizeTextMinSize = 12; rowText[i].resizeTextMaxSize = 18;
                U.Clickable(rows[i], () => { selected = row; Refresh(); OpenSub(1); }); // portrait notebook: a tapped quest opens its objective page
            }
            empty = U.Txt(left, "Empty", 190f, 300f, 360f, 60f, "No active quests.\nVillagers with a ! have work for you.", 19, U.TextSoft, TextAnchor.MiddleCenter, RoSoftTheme.Bold);
            StarJournalDecor.Heading(right, "Objective", 663f, 82f, 330f, 58f, 46);
            title = U.Txt(right, "Title", 650f, 160f, 380f, 36f, "", 26, U.SkillName, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            U.Fit(title, 16, 26);
            body = U.Txt(right, "Body", 650f, 205f, 380f, 230f, "", 18, U.Text, TextAnchor.UpperLeft, RoSoftTheme.Bold);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.15f;
            new U.ArtButton(right, "OpenLog", 700f, 470f, 270f, 50f, "btn-primary", null, "Open Quest Log", 22, () => { StarJournal.CloseNow(); QuestLogWindow.Open(); });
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
            if (AstralJournalArt.MusicBox) { RefreshMusic(p); return; }
            if (shown.Count == 0) { title.text = ""; body.text = "Your next adventure is waiting in the village."; return; }
            QuestDef d = shown[selected];
            title.text = d.Title;
            string progress = d.Count > 1 ? "\nProgress: " + p.Quests.ProgressOf(d) + " / " + d.Count : "";
            body.text = d.Objective + progress + "\n\n" + d.Description + "\n\nReward: " + d.RewardText(p.ClassId) + (d.GiverName != null ? "\nFrom: " + d.GiverName : "");
        }
    }

}
