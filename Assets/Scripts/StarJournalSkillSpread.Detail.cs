using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Right page "Skill Details" (spec 3.5 C): big icon in its frame, name (Nunito ExtraBold, wine ink), "Basic • Active", the blue
    /// Rank pill -> next rank (or the gold MAX crest), the description, the stat table (MP Cost, Cooldown, Range, Total Damage, Final Hit:
    /// at this rank, with the next rank's value when it changes), the extra line (status effect in teal, or why it cannot be learned in
    /// warning red, or the result of the last action), then Learn / Rank up (1 SP) beside Assign Key (Assign Key alone at max rank).
    /// </summary>
    public sealed partial class StarJournalSkillSpread
    {
        static readonly string[] StatNames = { "MP Cost", "Cooldown", "Range", "Total Damage", "Final Hit" };
        static readonly string[] StatIcons = { "stat-mp", "stat-cooldown", "stat-range", "stat-damage", "stat-final" };
        const float TableX = 633f, TableY = 293f, TableW = 402f, RowH = 23f;

        Image detailIcon, maxCrest, rankArrow, keyboard;
        Text detailName, detailType, rankText, nextText, description, extra;
        readonly Text[] statValue = new Text[5];
        U.ArtButton learn, assign;

        void BuildDetail(RectTransform right)
        {
            StarJournalDecor.Heading(right, "Skill Details", 663f, 76f, 330f, 60f, 47);
            U.Img(right, "IconFrame", 644f, 156f, 108f, 102f, "skill-frame-detail").preserveAspect = false;
            detailIcon = U.Img(right, "Icon", 651f, 162f, 94f, 90f, null); // R2 S05: less navy between the two rims
            detailIcon.preserveAspect = true;
            detailName = U.Txt(right, "Name", 770f, 150f, 262f, 42f, "", 34, U.SkillName, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            U.Fit(detailName, 18, 30);
            detailType = U.Txt(right, "Type", 774f, 191f, 257f, 25f, "", 18, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.Bold);
            Image rankPill = U.Img(right, "RankPill", 773f, 215f, 119f, 29f, "pill-rank");
            rankText = U.OnButton(rankPill.transform, "", 17);
            rankArrow = U.Img(right, "RankArrow", 897f, 219f, 28f, 22f, "rank-arrow");
            maxCrest = U.Img(right, "MaxCrest", 928f, 210f, 100f, 36f, "max-crest");
            nextText = U.Txt(maxCrest.transform, "Text", 0f, 0f, 100f, 36f, "", 19, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            description = U.Txt(right, "Description", 643f, 254f, 382f, 40f, "", 18, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.Bold);
            U.Fit(description, 15, 18);
            U.Img(right, "Table", TableX, TableY, TableW, 119f, "card-stats", false, 0.5f);
            for (int i = 0; i < StatNames.Length; i++)
            {
                float y = TableY + 3f + i * RowH; // R1 S04: label column 683, values right-aligned to ~1018
                U.Img(right, "StatIcon" + i, 648f, y - 1f, 25f, 25f, StatIcons[i]);
                U.Txt(right, "StatName" + i, 683f, y, 166f, RowH, StatNames[i], 18, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.Bold);
                statValue[i] = U.Txt(right, "StatValue" + i, 843f, y, 175f, RowH, "", 19, U.Text, TextAnchor.MiddleRight, RoSoftTheme.ExtraBold);
                if (i > 0) U.Img(right, "StatRule" + i, 660f, y - 1f, 350f, 2f, "rule-short").color = new Color(1f, 1f, 1f, 0.35f);
            }
            extra = U.Txt(right, "Extra", 636f, 410f, 396f, 44f, "", 19, U.Extra, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Fit(extra, 15, 19);
            learn = new U.ArtButton(right, "Learn", 646f, 450f, 176f, 50f, "btn-primary", "btn-primary-disabled", "Learn", 20, OnLearn);
            assign = new U.ArtButton(right, "Assign", 685f, 450f, 296f, 50f, "btn-primary", "btn-primary-disabled", "Assign Key", 22, OnAssign);
            keyboard = U.Img(assign.Back.transform, "Keyboard", 0f, 13.5f, 31f, 23f, "icon-keyboard");
        }

        void RefreshDetail(PlayerState p)
        {
            SkillDef d = SkillTable.Get(p.ClassId, selected);
            int r = p.Skills[d.Index];
            bool max = r >= SkillDef.MaxRank;
            detailIcon.sprite = StarJournalSkillIcons.Get(d); detailIcon.enabled = detailIcon.sprite != null;
            detailName.text = d.Name;
            detailType.text = d.Tier + "  •  " + (d.Legacy != LegacySkill.None || d.Effects.Length > 0 ? "Active" : "Passive");
            rankText.text = "Rank " + r + "/" + SkillDef.MaxRank;
            rankArrow.enabled = rankArrow.sprite != null;
            if (!AstralJournalArt.MusicBox) { StarJournalArt.Set(maxCrest, max ? "max-crest" : "pill-count"); maxCrest.preserveAspect = false; } // music box: a fixed cream pill
            nextText.text = max ? "MAX" : (r + 1) + "/" + SkillDef.MaxRank;
            description.text = Headline(StripColor(SkillDescribe.Description(d, Mathf.Max(1, r)))); // the numbers are in the table below
            int now = Mathf.Max(1, r), next = Mathf.Min(SkillDef.MaxRank, now + 1);
            bool showNext = r > 0 && !max;
            Row(0, d.MpAt(now).ToString(), showNext && d.MpAt(next) != d.MpAt(now) ? "→ " + d.MpAt(next) : "");
            Row(1, d.CooldownMs <= 0 ? "None" : (d.CooldownMs / 1000f).ToString("0.#", CultureInfo.InvariantCulture) + "s", "");
            Row(2, RangeText(d), "");
            float total = TotalPct(d), fin = FinalPct(d);
            Row(3, total > 0f ? Mathf.RoundToInt(total * d.DamageMul(now)) + "% ATK" : "-", showNext && total > 0f ? "+" + Mathf.RoundToInt(total * (d.DamageMul(next) - d.DamageMul(now))) + "%" : "");
            Row(4, fin > 0f ? Mathf.RoundToInt(fin * d.DamageMul(now)) + "% ATK" : "-", "");

            string why = SkillTreeActions.Reason(p, d);
            if (sayUntilActive) { extra.text = sayText; extra.color = sayOk ? U.Extra : U.Warning; }
            else if (assignMode) { extra.text = "Tap a hotbar slot to place " + d.Name + "."; extra.color = U.Extra; }
            else if (why != null && !max) { extra.text = why == "Max rank" ? "" : why; extra.color = U.Warning; }
            else { extra.text = Tagline(FirstLine(StripColor(SkillDescribe.StatusLines(d)))); extra.color = U.Extra; }

            bool canLearn = why == null;
            bool box = AstralJournalArt.MusicBox; // Assign (left) + Upgrade (right) stay where the mockup has them: no moving, no keyboard icon
            if (max)
            {
                if (box) learn.Set(true, "Max rank", true);
                else { learn.Set(false); SetRect(assign.Back.rectTransform, 685f, 296f); } // alone, centred on the page (R1 S06)
            }
            else
            {
                learn.Set(true, r > 0 ? (box ? "Upgrade · 1 SP" : "Rank Up · 1 SP") : "Learn · 1 SP", !canLearn);
                if (!box) SetRect(assign.Back.rectTransform, 830f, 196f);
            }
            assign.Set(true, assignMode ? "Pick a slot..." : box ? "Assign" : "Assign Key", r <= 0);
            if (!box) CentreIconAndLabel(assign, keyboard, 12f);
        }

        /// <summary>Value at this rank; the next rank's value follows in green when it changes.</summary>
        void Row(int i, string value, string next) { statValue[i].text = string.IsNullOrEmpty(next) ? value : value + "  <color=#197638>" + next + "</color>"; }

        /// <summary>Icon + caption as one group centred in the button (R1 S06: keyboard 31 x 23, 12-unit gap).</summary>
        static void CentreIconAndLabel(U.ArtButton b, Image icon, float gap)
        {
            float w = b.Back.rectTransform.sizeDelta.x, text = b.Label.preferredWidth, group = icon.rectTransform.sizeDelta.x + gap + text;
            float left = (w - group) * 0.5f;
            icon.rectTransform.anchoredPosition = new Vector2(left, icon.rectTransform.anchoredPosition.y);
            b.Label.alignment = TextAnchor.MiddleLeft;
            b.Label.rectTransform.offsetMin = new Vector2(left + icon.rectTransform.sizeDelta.x + gap, 0f);
            b.Label.rectTransform.offsetMax = Vector2.zero;
        }

        static void SetRect(RectTransform rt, float x, float w)
        {
            rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
        }

        /// <summary>Farthest reach of the skill's areas in tiles (centre offset + radius / length), else its target or cast range.</summary>
        static string RangeText(SkillDef d)
        {
            float t = 0f;
            foreach (SkillEffect e in d.Effects) t = Mathf.Max(t, e.Range + Mathf.Max(e.Radius, e.Length));
            if (t <= 0f) t = Mathf.Max(d.TargetRange, d.CastRange);
            if (t <= 0f) return "Self";
            return t.ToString("0.#", CultureInfo.InvariantCulture) + (t == 1f ? " tile" : " tiles");
        }

        /// <summary>% ATK of one whole cast at rank 1 (the hand-tuned legacy skills keep their own numbers).</summary>
        static float TotalPct(SkillDef d)
        {
            if (d.Legacy == LegacySkill.EarthBreak) return LegacySkillNumbers.EarthBreakTotalMult * 100f;
            if (d.Legacy == LegacySkill.BladeCyclone) return LegacySkillNumbers.BladeCycloneTotalMult * 100f;
            return d.StrikeTotalPct;
        }

        static float FinalPct(SkillDef d)
        {
            float f = 0f;
            foreach (SkillEffect e in d.Effects) if (e.Kind == EffectKind.Strike && e.Finisher) f = Mathf.Max(f, e.Pct);
            return f;
        }

        static string StripColor(string s) { return string.IsNullOrEmpty(s) ? "" : System.Text.RegularExpressions.Regex.Replace(s, "</?(color|b|i)[^>]*>", ""); }

        /// <summary>The what-it-does part of the description: up to the first ":" or the first sentence (mockup: one short line).</summary>
        static string Headline(string s)
        {
            int colon = s.IndexOf(':'), dot = s.IndexOf(". ");
            int cut = colon > 0 ? colon : dot > 0 ? dot : -1;
            s = cut > 0 ? s.Substring(0, cut).TrimEnd(',', ' ') + "." : s;
            var arc = System.Text.RegularExpressions.Regex.Match(s, @"^Hit enemies in a (\d+)-degree arc, [^ ]+ tiles? ahead (\d+) times\.$");
            return arc.Success ? "Strike " + arc.Groups[2].Value + " times in a " + arc.Groups[1].Value + "° arc." : s; // R2 S01 wording; the range is in the table
        }

        /// <summary>"GATHER pulls enemies up to 0.8 tiles toward a point in front" -> "GATHER: Pulls enemies up to 0.8 tiles toward a point ahead." (R1 S05).</summary>
        static string Tagline(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var m = System.Text.RegularExpressions.Regex.Match(s, "^([A-Z][A-Z ]+[A-Z]) (.+)$");
            if (m.Success) s = m.Groups[1].Value + ": " + char.ToUpperInvariant(m.Groups[2].Value[0]) + m.Groups[2].Value.Substring(1);
            s = s.Replace(" in front", " ahead");
            return s.EndsWith(".") ? s : s + ".";
        }

        static string FirstLine(string s) { int n = s.IndexOf('\n'); return n >= 0 ? s.Substring(0, n) : s; }
    }
}
