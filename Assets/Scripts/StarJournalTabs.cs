using System;
using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// The six chapter tabs on the right edge of the cover (spec 3.3): fixed slots (no layout group, so nothing moves when one is picked),
    /// painted tab per chapter (tab-profile ... tab-settings, the selected art tab-*-on), the name in Nunito ExtraBold. The selected tab
    /// slides out 12 units and shows the gold star (tab-star). Tabs stay live while a sheet turns, so the player can tap on.
    /// </summary>
    public sealed class StarJournalTabs
    {
        static readonly string[] Names = { "Profile", "Bag", "Skills", "Pet", "Quests", "Settings" };
        const float SlideSeconds = 0.05f, StarSize = 45f; // 0-50 ms of the turn: the tab nudges out; star as on mockup 2 (55 px)

        readonly RectTransform[] roots = new RectTransform[6];
        readonly Image[] backs = new Image[6];
        readonly Image star;
        readonly float[] outNow = new float[6], outGoal = new float[6];
        int selected = -1;

        public StarJournalTabs(RectTransform frame, Action<JournalTab> onTap)
        {
            for (int i = 0; i < Names.Length; i++)
            {
                int index = i;
                float y = StarJournalLayout.TabY + i * StarJournalLayout.TabStep;
                roots[i] = UiKit.Rect(frame, "Tab" + Names[i], StarJournalLayout.TabX, y, StarJournalLayout.TabW, StarJournalLayout.TabH);
                backs[i] = U.Img(roots[i], "Back", 0f, 0f, StarJournalLayout.TabW, StarJournalLayout.TabH, Piece(i, false), true);
                backs[i].preserveAspect = false; // the painted tab is a little longer than the mockup's, stretched to its slot
                Text t = U.Txt(roots[i], "Label", 72f, 0f, 100f, StarJournalLayout.TabH - 8f, Names[i], 25, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
                U.Fit(t, 16, 25);
                Button b = backs[i].gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() => onTap((JournalTab)index)); // live during a turn (StarJournalFlip keeps the latest target)
            }
            star = U.Img(frame, "TabStar", 0f, 0f, StarSize, StarSize, "tab-star");
        }

        static string Piece(int i, bool on) { return "tab-" + Names[i].ToLowerInvariant() + (on ? "-on" : ""); }

        /// <summary>Marks `t` as the open chapter; `instant` skips the slide (opening the book).</summary>
        public void Select(JournalTab t, bool instant)
        {
            selected = (int)t;
            for (int i = 0; i < roots.Length; i++)
            {
                outGoal[i] = i == selected ? StarJournalLayout.TabOut : 0f;
                if (instant) outNow[i] = outGoal[i];
                StarJournalArt.Set(backs[i], Piece(i, i == selected));
                backs[i].preserveAspect = false;
            }
            Place();
        }

        /// <summary>Slides the tabs toward their goal (unscaled time).</summary>
        public void Tick(float dt)
        {
            float step = StarJournalLayout.TabOut * dt / SlideSeconds;
            for (int i = 0; i < roots.Length; i++) outNow[i] = Mathf.MoveTowards(outNow[i], outGoal[i], step);
            Place();
        }

        void Place()
        {
            for (int i = 0; i < roots.Length; i++)
                roots[i].anchoredPosition = new Vector2(StarJournalLayout.TabX + outNow[i], -(StarJournalLayout.TabY + i * StarJournalLayout.TabStep));
            if (selected < 0) return;
            star.transform.SetAsLastSibling();
            float alpha = outNow[selected] / StarJournalLayout.TabOut;
            star.color = new Color(1f, 1f, 1f, alpha);
            star.rectTransform.anchoredPosition = new Vector2(StarJournalLayout.TabX + StarJournalLayout.TabW + outNow[selected] - 2f - StarSize * 0.5f,
                -(StarJournalLayout.TabY + selected * StarJournalLayout.TabStep + StarJournalLayout.TabH * 0.5f - StarSize * 0.5f)); // centred 2 units in from the tab's end, clear of the label
        }
    }
}
