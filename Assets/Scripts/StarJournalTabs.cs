using System;
using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// The seven chapter tabs on the right edge of the cover (JournalTab order): fixed slots (no layout group, so nothing moves when one is picked), the selected tab slides out
    /// 12 units. Tabs stay live while a sheet turns, so the player can tap on.
    /// Astral Compass Edition: a plate per tab (AstralJournalArt.TabOff dim navy-violet, TabOn gold = the open chapter), the chapter's kit icon on the left and its name in
    /// Nunito ExtraBold (cream on navy, navy ink on gold), box model padding 8 / gap 6. Old art (--journal-style old): painted tab-* pieces, the Mounts tab reuses the pet tab.
    /// </summary>
    public sealed class StarJournalTabs
    {
        static readonly string[] Names = { "Profile", "Bag", "Skills", "Pets", "Mounts", "Quests", "Settings" };
        static readonly string[] OldPieces = { "profile", "bag", "skills", "pet", "pet", "quests", "settings" };
        const float SlideSeconds = 0.05f, StarSize = 45f; // 0-50 ms of the turn: the tab nudges out; star as on mockup 2 (55 px)
        const float Pad = 8f, Gap = 6f, IconH = 54f; // kit tab box model

        readonly bool astral = AstralJournalArt.Active;
        /// <summary>Portrait notebook: seven cream tabs in a column on the right edge, tucked under the board (icon baked in, upright), the open one teal and slid out.</summary>
        readonly bool row = AstralJournalArt.Explorer;
        readonly RectTransform[] roots = new RectTransform[7];
        readonly Image[] backs = new Image[7];
        readonly Text[] labels = new Text[7];
        readonly Image star;
        readonly float[] outNow = new float[7], outGoal = new float[7];
        int selected = -1;

        public StarJournalTabs(RectTransform frame, Action<JournalTab> onTap)
        {
            if (row) { BuildColumn(frame, onTap); return; }
            for (int i = 0; i < Names.Length; i++)
            {
                int index = i;
                float y = StarJournalLayout.TabY + i * StarJournalLayout.TabStep;
                roots[i] = UiKit.Rect(frame, "Tab" + Names[i], StarJournalLayout.TabX, y, StarJournalLayout.TabW, StarJournalLayout.TabH);
                backs[i] = U.Img(roots[i], "Back", 0f, 0f, StarJournalLayout.TabW, StarJournalLayout.TabH, astral ? null : Piece(i, false), true);
                backs[i].preserveAspect = false; // the painted tab is a little longer than the mockup's, stretched to its slot
                if (astral) BuildKitTab(i);
                else
                {
                    labels[i] = U.Txt(roots[i], "Label", 72f, 0f, 100f, StarJournalLayout.TabH - 8f, Names[i], 25, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
                    U.Fit(labels[i], 16, 25);
                }
                Button b = backs[i].gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() => onTap((JournalTab)index)); // live during a turn (StarJournalFlip keeps the latest target)
            }
            if (!astral) star = U.Img(frame, "TabStar", 0f, 0f, StarSize, StarSize, "tab-star"); // the gold plate of the kit already carries its star tips
        }

        void BuildColumn(RectTransform frame, Action<JournalTab> onTap)
        {
            for (int i = 0; i < Names.Length; i++)
            {
                int index = i;
                roots[i] = UiKit.Rect(frame, "Tab" + Names[i], StarJournalLayout.PTabX, ColumnY(i), StarJournalLayout.PTabW, StarJournalLayout.PTabH);
                backs[i] = U.Img(roots[i], "Back", 0f, 0f, StarJournalLayout.PTabW, StarJournalLayout.PTabH, AstralJournalArt.TabNormal(i), true);
                backs[i].preserveAspect = false;
                Button b = backs[i].gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() => onTap((JournalTab)index)); // live during a turn (StarJournalSheetFlip keeps the latest target)
            }
        }

        static float ColumnY(int i) { return StarJournalLayout.PTabY0 + i * StarJournalLayout.PTabStep; }

        /// <summary>Kit tab: plate + icon (left, padding 8) + label (right of the icon, gap 6), all inside the plate's box.</summary>
        void BuildKitTab(int i)
        {
            float w = StarJournalLayout.TabW, h = StarJournalLayout.TabH, iconW = IconH * 0.84f, x = Pad + 10f; // +10: clear of the plate's left star tip
            U.Img(roots[i], "Icon", x, (h - IconH) * 0.5f, iconW, IconH, AstralJournalArt.TabIcons[i]);
            float tx = x + iconW + Gap;
            labels[i] = U.Txt(roots[i], "Label", tx, 0f, w - tx - Pad - 8f, h, Names[i], 22, U.ButtonText, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            U.Fit(labels[i], 14, 22);
        }

        static string Piece(int i, bool on) { return "tab-" + OldPieces[i] + (on ? "-on" : ""); }

        /// <summary>Marks `t` as the open chapter; `instant` skips the slide (opening the book).</summary>
        public void Select(JournalTab t, bool instant)
        {
            selected = (int)t;
            for (int i = 0; i < roots.Length; i++)
            {
                bool on = i == selected;
                outGoal[i] = on ? (row ? StarJournalLayout.PTabOut : StarJournalLayout.TabOut) : 0f;
                if (instant) outNow[i] = outGoal[i];
                if (row)
                {
                    StarJournalArt.Set(backs[i], on ? AstralJournalArt.TabSelected(i) : AstralJournalArt.TabNormal(i));
                    backs[i].preserveAspect = false;
                }
                else if (astral)
                {
                    backs[i].sprite = AstralCompassArt.Sliced(on ? AstralJournalArt.TabOn : AstralJournalArt.TabOff, 0.45f);
                    backs[i].type = Image.Type.Sliced;
                    backs[i].pixelsPerUnitMultiplier = 1f / Mathf.Max(0.01f, StarJournalLayout.TabH / Mathf.Max(1f, backs[i].sprite != null ? backs[i].sprite.rect.height : 130f)); // caps scale with the tab's height
                    backs[i].enabled = backs[i].sprite != null;
                    backs[i].color = Color.white; // created with no piece: still takes taps, was clear
                    labels[i].color = on ? U.HeadingInk : U.ButtonText;
                }
                else
                {
                    StarJournalArt.Set(backs[i], Piece(i, on));
                    backs[i].preserveAspect = false;
                }
            }
            Place();
        }

        /// <summary>Slides the tabs toward their goal (unscaled time).</summary>
        public void Tick(float dt)
        {
            float step = (row ? StarJournalLayout.PTabOut : StarJournalLayout.TabOut) * dt / SlideSeconds;
            for (int i = 0; i < roots.Length; i++) outNow[i] = Mathf.MoveTowards(outNow[i], outGoal[i], step);
            Place();
        }

        void Place()
        {
            if (row)
            {
                for (int i = 0; i < roots.Length; i++) roots[i].anchoredPosition = new Vector2(StarJournalLayout.PTabX + outNow[i], -ColumnY(i)); // the open tab slides out to the right
                return;
            }
            for (int i = 0; i < roots.Length; i++)
                roots[i].anchoredPosition = new Vector2(StarJournalLayout.TabX + outNow[i], -(StarJournalLayout.TabY + i * StarJournalLayout.TabStep));
            if (selected < 0 || star == null) return;
            star.transform.SetAsLastSibling();
            float alpha = outNow[selected] / StarJournalLayout.TabOut;
            star.color = new Color(1f, 1f, 1f, alpha);
            star.rectTransform.anchoredPosition = new Vector2(StarJournalLayout.TabX + StarJournalLayout.TabW + outNow[selected] - 2f - StarSize * 0.5f,
                -(StarJournalLayout.TabY + selected * StarJournalLayout.TabStep + StarJournalLayout.TabH * 0.5f - StarSize * 0.5f)); // centred 2 units in from the tab's end, clear of the label
        }
    }
}
