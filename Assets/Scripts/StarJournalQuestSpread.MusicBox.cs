using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Quests in the Celestial Music Box (ChatGPT mockup docs/reference/ui/hud-redesign-261223/musicbox/page-06-quests-mockup-chatgpt.png, no spec text). Left tray "Quests": the active quests as
    /// cream rows (the picked one teal, a chevron at the end). Right tray: the picked quest's title on the brown plaque, description, Objectives (progress), Rewards and the full Quest Log button.
    /// Same data and taps as the other styles. The mockup's Main / Side / Daily tabs, quest icons, the picture banner, the Track checkbox and reward tiles have no data in the game and are left
    /// out (one "Active n" pill stands where the tabs are; the reward is the existing text line).
    /// </summary>
    public sealed partial class StarJournalQuestSpread
    {
        Text tabText, desc, objText, objCount, rewardText;
        Image check, coin;

        void BuildMusic(RectTransform left, RectTransform right)
        {
            // ---- left tray ----
            Heading(left, "Quests");
            Image tab = Slice(left, "ActiveTab", 392f, 238f, 120f, 22f, "e01-14", 0.45f);
            tabText = Label(tab, "Active", 12.5f, true);
            for (int i = 0; i < Rows; i++)
            {
                int row = i;
                Vector2 p = Loc(left, 292f, 266f + i * 36f);
                rows[i] = U.Img(left, "Row" + i, p.x, p.y, 330f / S, 32f / S, "chip", true);
                rowText[i] = U.Txt(rows[i].transform, "Text", 14f / S, 0f, 292f / S, 32f / S, "", Mathf.RoundToInt(12.5f / S), U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
                rowText[i].resizeTextForBestFit = true; rowText[i].resizeTextMinSize = Mathf.RoundToInt(9f / S); rowText[i].resizeTextMaxSize = Mathf.RoundToInt(12.5f / S);
                U.Img(rows[i].transform, "Chevron", 308f / S, 8f / S, 12f / S, 16f / S, "arrow-right");
                U.Clickable(rows[i], () => { selected = row; Refresh(); });
            }
            empty = Tx(left, "Empty", 296f, 330f, 322f, 60f, "No active quests.\nVillagers with a ! have work for you.", 13f, InkSoft, TextAnchor.MiddleCenter);
            empty.horizontalOverflow = HorizontalWrapMode.Wrap;

            // ---- right tray ----
            Image wood = Slice(right, "TitlePlaque", 672f, 203f, 320f, 30f, "e01-04", 0.49f);
            title = U.OnButton(wood.transform, "", Mathf.RoundToInt(14f / S));
            U.Fit(title, Mathf.RoundToInt(9f / S), Mathf.RoundToInt(14f / S));
            desc = Tx(right, "Description", 668f, 240f, 328f, 70f, "", 11.5f, Ink, TextAnchor.UpperLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            U.Fit(desc, Mathf.RoundToInt(8.5f / S), Mathf.RoundToInt(11.5f / S));
            Plaque(right, "ObjectivesPlaque", 732f, 316f, 200f, 20f, "Objectives", 12f);
            Panel(right, "ObjectivesCard", 668f, 340f, 328f, 44f);
            check = Slice(right, "Check", 678f, 355f, 14f, 14f, "e01-12", 0.45f);
            objText = Tx(right, "Objective", 700f, 342f, 218f, 40f, "", 12f, Ink, TextAnchor.MiddleLeft);
            objText.horizontalOverflow = HorizontalWrapMode.Wrap;
            U.Fit(objText, Mathf.RoundToInt(8.5f / S), Mathf.RoundToInt(12f / S));
            objCount = Tx(right, "Progress", 920f, 342f, 68f, 40f, "", 12f, Ink, TextAnchor.MiddleRight);
            Plaque(right, "RewardsPlaque", 732f, 394f, 200f, 20f, "Rewards", 12f);
            Panel(right, "RewardsCard", 668f, 418f, 328f, 46f);
            coin = Pic(right, "Coin", 678f, 431f, 20f, 20f, "e01-28");
            rewardText = Tx(right, "Reward", 704f, 420f, 284f, 42f, "", 12f, Ink, TextAnchor.MiddleLeft);
            rewardText.horizontalOverflow = HorizontalWrapMode.Wrap;
            U.Fit(rewardText, Mathf.RoundToInt(8.5f / S), Mathf.RoundToInt(12f / S));
            Btn(right, "OpenLog", 738f, 498f, 188f, 26f, "e01-19", "Open Quest Log", 13f, () => { StarJournal.CloseNow(); QuestLogWindow.Open(); });
        }

        void RefreshMusic(PlayerState p)
        {
            tabText.text = "Active  " + shown.Count;
            if (shown.Count == 0)
            {
                title.text = "No quest picked";
                desc.text = "Your next adventure is waiting in the village.";
                objText.text = objCount.text = rewardText.text = "";
                coin.enabled = false;
                SetSlice(check, "e01-12", 0.45f);
                return;
            }
            QuestDef d = shown[selected];
            bool ready = p.Quests.StateOf(d) == QuestState.ReadyToTurnIn;
            int progress = ready ? d.Count : Mathf.Min(d.Count, p.Quests.ProgressOf(d));
            title.text = d.Title;
            desc.text = d.Description + (d.GiverName != null ? "\nFrom: " + d.GiverName : "");
            objText.text = ready ? d.Objective + " (return to turn in)" : d.Objective;
            objCount.text = "(" + progress + "/" + d.Count + ")";
            objCount.color = ready ? Good : Ink;
            SetSlice(check, ready ? "e01-14" : "e01-12", 0.45f);
            rewardText.text = d.RewardText(p.ClassId);
            coin.enabled = d.RewardGold > 0 && coin.sprite != null;
        }
    }
}
