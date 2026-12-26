using System;
using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Settings in the Celestial Music Box (ChatGPT mockup docs/reference/ui/hud-redesign-261223/musicbox/page-07-settings-mockup-chatgpt.png, spec page-07-settings-spec-chatgpt.txt).
    /// Left tray "Settings": a category list (Graphics, Audio, Controls) with the options of the picked category beside it; right tray "Gameplay": the Off / On rows + "More settings".
    /// Every row is a real pref the Settings window edits (GraphicsQuality, RenderScale, AudioPrefs, PetViewPrefs, MonsterLabelPrefs, View25DCameraControl). The mockup's Performance, Language, Account,
    /// Auto-Battle, Skill Auto-Cast, Auto Pick-up, Show Item Name, Auto Accept Party Invite, Shadows / Effects / Outline / Bloom, Brightness, UI Scale, Sprite Quality, Frame Rate, Resolution list,
    /// Redeem Code and Support have no setting in the game and are left out; the category icons are not painted yet.
    /// </summary>
    public sealed partial class StarJournalSettingsSpread
    {
        static readonly string[] Categories = { "Graphics", "Audio", "Controls" };
        readonly Image[] catChips = new Image[Categories.Length];
        readonly Text[] catTexts = new Text[Categories.Length];
        RectTransform[] groups;
        int cat;

        void BuildMusic(RectTransform left, RectTransform right)
        {
            // ---- left tray: categories + options ----
            Heading(left, "Settings");
            Panel(left, "OptionsCard", 394f, 238f, 232f, 288f);
            groups = new RectTransform[Categories.Length];
            for (int i = 0; i < Categories.Length; i++)
            {
                int index = i;
                catChips[i] = Slice(left, "Cat" + Categories[i], 291f, 242f + i * 36f, 98f, 30f, "e01-12", 0.45f);
                catTexts[i] = Label(catChips[i], Categories[i], 13f, false);
                U.Clickable(catChips[i], () => { cat = index; Refresh(); });
                groups[i] = UiKit.Rect(left, "Group" + Categories[i], 0f, 0f, StarJournal.FrameW, StarJournal.FrameH);
            }
            RectTransform g = groups[0];
            Tx(g, "QualityCaption", 404f, 246f, 212f, 14f, "Graphics quality", 11.5f, InkSoft, TextAnchor.MiddleLeft);
            SegmentsM(g, 404f, 264f, 212f, 24f, new[] { "Low", "Medium", "High" }, () => (int)GraphicsQuality.Current, i => GraphicsQuality.Set((GraphicsQuality.Level)i), 12f);
            Tx(g, "ResolutionCaption", 404f, 300f, 212f, 14f, "Resolution", 11.5f, InkSoft, TextAnchor.MiddleLeft);
            SegmentsM(g, 404f, 318f, 212f, 24f, RenderScale.Labels, () => RenderScale.StepIndex, RenderScale.SetStep, 12f);
            ToggleM(g, 404f, 356f, 212f, "Dynamic resolution", () => RenderScale.Dynamic, RenderScale.SetDynamic);

            g = groups[1];
            ToggleM(g, 404f, 250f, 212f, "Music", () => AudioPrefs.MusicOn, on => AudioPrefs.MusicOn = on);
            ToggleM(g, 404f, 284f, 212f, "Sound effects", () => AudioPrefs.SfxOn, on => AudioPrefs.SfxOn = on);

            g = groups[2];
            ToggleM(g, 404f, 250f, 212f, "Rotate camera", () => View25DCameraControl.RotateOn, on => View25DCameraControl.RotateOn = on);
            ToggleM(g, 404f, 284f, 212f, "Invert camera drag", () => View25DCameraControl.Invert, on => View25DCameraControl.Invert = on);
            ToggleM(g, 404f, 318f, 212f, "Camera springs back", () => View25DCameraControl.SpringBack, on => View25DCameraControl.SpringBack = on);

            refreshers.Add(() =>
            {
                for (int i = 0; i < Categories.Length; i++)
                {
                    groups[i].gameObject.SetActive(i == cat);
                    SetSlice(catChips[i], i == cat ? "e01-14" : "e01-12", 0.45f);
                    catTexts[i].color = i == cat ? U.ButtonText : Ink;
                }
            });

            // ---- right tray: Gameplay ----
            Heading(right, "Gameplay");
            Panel(right, "GameplayCard", 668f, 238f, 328f, 96f);
            OffOnM(right, 250f, "Other players' pets", () => PetViewPrefs.ShowOthers, on => PetViewPrefs.ShowOthers = on);
            OffOnM(right, 286f, "All monster names / HP", () => MonsterLabelPrefs.ShowAll, on => MonsterLabelPrefs.ShowAll = on);
            Text note = Tx(right, "Note", 668f, 340f, 328f, 30f, "Monster names and HP show only for the monster you fight, unless you switch this on.", 10.5f, InkSoft, TextAnchor.UpperLeft);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            Plaque(right, "OtherPlaque", 732f, 392f, 200f, 22f, "Other", 13f);
            Btn(right, "MoreSettings", 702f, 424f, 260f, 28f, "e01-19", "More settings", 13f, () => { StarJournal.CloseNow(); SettingsWindow.Open(); });
            Text more = Tx(right, "MoreNote", 668f, 458f, 328f, 28f, "Change hero and the rest live in the full Settings window.", 10.5f, InkSoft, TextAnchor.UpperCenter);
            more.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>A caption with the kit switch at its right end and a rule under the row.</summary>
        void ToggleM(RectTransform r, float sx, float sy, float sw, string caption, Func<bool> get, Action<bool> set)
        {
            Tx(r, "Caption", sx, sy, sw - 52f, 22f, caption, 12f, Ink, TextAnchor.MiddleLeft);
            Image sw2 = Pic(r, "Switch", sx + sw - 44f, sy + 1f, 44f, 20f, AstralJournalArt.ToggleOn);
            Pic(r, "Rule", sx, sy + 25f, sw, 2f, "rule-short", false).color = RuleTint;
            U.Clickable(sw2, () => { set(!get()); Refresh(); });
            refreshers.Add(() => sw2.sprite = AstralJournalArt.Toggle(get()));
        }

        /// <summary>A caption with an Off | On pair at its right end (the mockup's Gameplay rows).</summary>
        void OffOnM(RectTransform r, float sy, string caption, Func<bool> get, Action<bool> set)
        {
            Tx(r, "Caption", 678f, sy, 190f, 24f, caption, 12f, Ink, TextAnchor.MiddleLeft);
            SegmentsM(r, 880f, sy, 106f, 24f, new[] { "Off", "On" }, () => get() ? 1 : 0, i => set(i == 1), 12f);
        }

        /// <summary>A row of exclusive choices: the chosen one teal with a cream label, the others cream.</summary>
        void SegmentsM(RectTransform r, float sx, float sy, float sw, float sh, string[] labels, Func<int> get, Action<int> set, float px)
        {
            float gap = 4f, bw = (sw - gap * (labels.Length - 1)) / labels.Length;
            var chips = new Image[labels.Length];
            var texts = new Text[labels.Length];
            for (int j = 0; j < labels.Length; j++)
            {
                int index = j;
                chips[j] = Slice(r, "Seg" + j, sx + j * (bw + gap), sy, bw, sh, "e01-12", 0.45f);
                texts[j] = Label(chips[j], labels[j], px, false);
                U.Fit(texts[j], Mathf.RoundToInt(8f / S), Mathf.RoundToInt(px / S));
                U.Clickable(chips[j], () => { set(index); Refresh(); });
            }
            refreshers.Add(() =>
            {
                int now = get();
                for (int j = 0; j < chips.Length; j++)
                {
                    SetSlice(chips[j], j == now ? "e01-14" : "e01-12", 0.45f);
                    texts[j].color = j == now ? U.ButtonText : Ink;
                }
            });
        }
    }
}
