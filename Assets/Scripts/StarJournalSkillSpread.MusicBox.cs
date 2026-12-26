using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Skills in the Celestial Music Box (ChatGPT mockup docs/reference/ui/hud-redesign-261223/musicbox/page-03-skills-mockup-chatgpt.png, spec page-03-skills-spec-chatgpt.txt).
    /// Left tray: Skills heading, Skill Points pill + Reset (= Respec, two taps), the 8 skills as round nodes on the constellation (the REAL prerequisites of SkillTable drawn as lines,
    /// selected node ringed, "+" on the ones that can be learned, padlock on locked ones), the class + level in the middle. Right tray: Skill Details (icon, name, rank, description, stat table,
    /// Assign + Upgrade). The mockup's animated skill preview has no data behind it: that block holds the 8-slot hotbar instead (Assign puts the picked skill on a slot, or drag a node / slot).
    /// Same fields and handlers as the other styles; RefreshDetail / RefreshHotbar are shared, only the tree refresh is its own.
    /// </summary>
    public sealed partial class StarJournalSkillSpread
    {
        const float MNode = 50f;
        Vector2[] musicCentre = new Vector2[SkillDef.PerClass]; // content units of the Left root
        Text classPill;

        // screen centres of the 8 nodes: top, upper right, right, lower right, bottom, lower left, left, upper left (the mockup's octagon on the real tray)
        static readonly Vector2[] NodeScreen =
        {
            new Vector2(459f, 304f), new Vector2(536f, 336f), new Vector2(568f, 398f), new Vector2(536f, 462f),
            new Vector2(459f, 492f), new Vector2(382f, 462f), new Vector2(350f, 398f), new Vector2(382f, 336f),
        };

        void BuildMusic(RectTransform left, RectTransform right)
        {
            treePage = left;
            Heading(left, "Skills");
            Slice(left, "PointsPill", 314f, 239f, 194f, 24f, "e01-20", 0.45f);
            spPill = Tx(left, "PointsText", 314f, 239f, 194f, 24f, "", 13f, Ink, TextAnchor.MiddleCenter);
            respecBack = Btn(left, "Respec", 516f, 239f, 90f, 24f, "e01-20", "", 11f, OnRespec);
            respecLabel = respecBack.GetComponentInChildren<Text>();
            Pic(left, "Zodiac", 359f, 298f, 200f, 200f, "zodiac-character").color = new Color(1f, 1f, 1f, 0.6f);
            linkHolder = UiKit.Rect(left, "Links", 0f, 0f, StarJournal.FrameW, StarJournal.FrameH);
            for (int i = 0; i < nodes.Length; i++)
            {
                Vector2 c = NodeScreen[i];
                Vector2 p = Loc(left, c.x, c.y);
                musicCentre[i] = p;
                nodes[i] = BuildNodeMusic(left, i, c);
            }
            Image pill = Slice(left, "ClassPill", 394f, 386f, 130f, 24f, "e01-17", 0.45f);
            classPill = Label(pill, "", 11.5f, false);

            BuildDetailMusic(right);
        }

        Node BuildNodeMusic(RectTransform page, int i, Vector2 centre)
        {
            var n = new Node();
            Vector2 p = Loc(page, centre.x, centre.y);
            float w = MNode / S;
            n.Root = UiKit.Rect(page, "Node" + i, p.x - w * 0.5f, p.y - w * 0.5f, w, w);
            n.Root.pivot = new Vector2(0.5f, 0.5f); // grows about its middle when picked
            n.Root.anchoredPosition = new Vector2(p.x, -p.y);
            n.Glow = U.Img(n.Root, "Ring", -w * 0.17f, -w * 0.17f, w * 1.34f, w * 1.34f, "e02-15"); // selected: gold ring with teal gems
            n.Frame = U.Img(n.Root, "Frame", 0f, 0f, w, w, "e03-19", true);
            n.Icon = U.Img(n.Root, "Icon", w * 0.1f, w * 0.1f, w * 0.8f, w * 0.8f, null);
            n.Icon.preserveAspect = true;
            n.Lock = U.Img(n.Root, "Lock", w * 0.5f - 8f / S, w * 0.5f - 9f / S, 16f / S, 17f / S, "skill-lock");
            n.Badge = U.Img(n.Root, "Badge", w * 0.5f - 15f / S, w - 6f / S, 30f / S, 12f / S, "pill-count");
            n.Rank = U.Txt(n.Badge.transform, "Rank", 0f, 0f, 30f / S, 12f / S, "", Mathf.RoundToInt(9f / S), Ink, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            n.Arrow = U.Img(n.Root, "Plus", w - 11f / S, -3f / S, 14f / S, 14f / S, "e01-30"); // can be learned / ranked up
            int index = i;
            U.Clickable(n.Frame, () => OnNode(index));
            n.Frame.gameObject.AddComponent<StarJournalSkillDrag>().Init(this, true, i);
            return n;
        }

        void RefreshTreeMusic(PlayerState p, HeroController hero)
        {
            classPill.text = hero.Class.Name + "   Lv. " + p.Level;
            spPill.text = "Skill Points   " + p.SkillPointsFree;
            int cost = SkillRespec.Cost(p.Level);
            respecLabel.text = respecArmed ? "Confirm " + N(cost) + " G" : "Reset " + N(cost) + " G";
            SetSlice(respecBack, respecArmed ? "e01-21" : "e01-20", 0.45f);
            respecLabel.color = respecArmed ? U.ButtonText : Ink;
            foreach (Link l in links)
            {
                bool met = p.Skills[l.Need.Index] >= l.Need.Rank;
                StarJournalArt.Set(l.Line, met ? "link-active" : "link-locked");
                l.Line.preserveAspect = false;
                l.Star.color = met ? Color.white : new Color(0.75f, 0.68f, 0.6f, 0.8f);
                l.Line.color = met ? Color.white : new Color(1f, 1f, 1f, 0.9f);
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                SkillDef d = SkillTable.Get(p.ClassId, i);
                Node n = nodes[i];
                int r = p.Skills[i];
                LearnResult lr = p.Skills.CanLearn(d, p.Level);
                bool locked = r == 0 && (lr == LearnResult.LevelTooLow || lr == LearnResult.PrereqMissing);
                n.Learnable = lr == LearnResult.Ok;
                n.Frame.sprite = AstralCompassArt.Get(AstralJournalArt.Box(locked ? "e03-20" : "e03-19"));
                n.Icon.sprite = StarJournalSkillIcons.Get(d); n.Icon.enabled = n.Icon.sprite != null;
                n.Icon.color = r > 0 ? Color.white : locked ? new Color(0.5f, 0.48f, 0.5f, 1f) : new Color(0.82f, 0.8f, 0.8f, 1f);
                n.Lock.enabled = locked && n.Lock.sprite != null;
                n.Rank.text = locked && lr == LearnResult.LevelTooLow ? "Lv " + d.UnlockLevel : r + "/" + SkillDef.MaxRank;
                n.Rank.color = locked ? U.Disabled : Ink;
                n.Glow.enabled = i == selected && n.Glow.sprite != null;
                n.Arrow.enabled = n.Learnable && n.Arrow.sprite != null;
                n.Root.localScale = Vector3.one * (i == selected ? 1.08f : 1f);
                if (i == selected) n.Root.SetAsLastSibling();
            }
        }

        void BuildDetailMusic(RectTransform right)
        {
            Heading(right, "Skill Details");
            Pic(right, "IconFrame", 686f, 238f, 48f, 48f, "e03-19");
            detailIcon = Pic(right, "Icon", 691f, 243f, 38f, 38f, null);
            detailName = Tx(right, "Name", 742f, 238f, 250f, 19f, "", 15f, Ink, TextAnchor.MiddleLeft);
            U.Fit(detailName, Mathf.RoundToInt(10f / S), Mathf.RoundToInt(15f / S));
            detailType = Tx(right, "Type", 742f, 257f, 250f, 12f, "", 10.5f, InkSoft, TextAnchor.MiddleLeft);
            rankText = Tx(right, "Rank", 742f, 270f, 80f, 16f, "", 12f, Ink, TextAnchor.MiddleLeft);
            maxCrest = Slice(right, "NextPill", 826f, 270f, 46f, 16f, "e01-17", 0.45f);
            nextText = Label(maxCrest, "", 10f, false);
            rankArrow = U.Img(right, "RankArrow", 0f, 0f, 1f, 1f, null); // not in the mockup: RefreshDetail only toggles it
            keyboard = U.Img(right, "Keyboard", 0f, 0f, 1f, 1f, null);

            // the mockup's preview frame holds the hotbar here
            Image back = Panel(right, "HotbarPanel", 668f, 290f, 328f, 54f);
            tray = back.rectTransform;
            Tx(right, "HotbarHint", 668f, 293f, 328f, 12f, "Hotbar: drag a skill here, or tap Assign", 10f, InkSoft, TextAnchor.MiddleCenter);
            for (int i = 0; i < slotFrames.Length; i++)
            {
                int slot = i;
                float x = 687.5f + i * 37f, y = 309f;
                slotFrames[i] = Pic(right, "Slot" + i, x, y, 30f, 30f, "hotbar-slot", false);
                slotFrames[i].raycastTarget = true;
                slotIcons[i] = U.Img(slotFrames[i].transform, "Icon", 2f / S, 2f / S, 26f / S, 26f / S, null);
                slotIcons[i].preserveAspect = true;
                Tx(right, "Key" + i, x + 1.5f, y + 1f, 10f, 10f, (i + 1).ToString(), 8.5f, InkSoft, TextAnchor.UpperLeft);
                U.Clickable(slotFrames[i], () => OnSlot(slot));
                slotFrames[i].gameObject.AddComponent<StarJournalSkillDrag>().Init(this, false, i);
            }

            description = Tx(right, "Description", 668f, 350f, 328f, 34f, "", 11.5f, Ink, TextAnchor.UpperLeft);
            U.Fit(description, Mathf.RoundToInt(8.5f / S), Mathf.RoundToInt(11.5f / S));
            Panel(right, "Table", 668f, 388f, 328f, 62f);
            // columns: Total Damage / MP Cost / Range, then Cooldown / Final Hit
            int[] order = { 3, 0, 2, 1, 4 };
            for (int k = 0; k < order.Length; k++)
            {
                int i = order[k];
                float x = k < 3 ? 678f : 836f, y = 392f + (k < 3 ? k : k - 3) * 19f;
                Pic(right, "StatIcon" + i, x, y + 1.5f, 15f, 15f, StatIcons[i]);
                Tx(right, "StatName" + i, x + 19f, y, 70f, 18f, StatNames[i], 11f, InkSoft, TextAnchor.MiddleLeft);
                statValue[i] = Tx(right, "StatValue" + i, x + 78f, y, 72f, 18f, "", 11.5f, Ink, TextAnchor.MiddleRight);
                U.Fit(statValue[i], Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11.5f / S));
            }
            extra = Tx(right, "Extra", 668f, 454f, 328f, 38f, "", 11f, U.Extra, TextAnchor.MiddleCenter);
            U.Fit(extra, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11f / S));
            Vector2 a = Loc(right, 668f, 498f), l = Loc(right, 838f, 498f);
            assign = new U.ArtButton(right, "Assign", a.x, a.y, 158f / S, 26f / S, "btn-primary", "btn-primary-disabled", "Assign", Mathf.RoundToInt(13f / S), OnAssign);
            learn = new U.ArtButton(right, "Learn", l.x, l.y, 158f / S, 26f / S, "btn-primary", "btn-primary-disabled", "Learn", Mathf.RoundToInt(13f / S), OnLearn);
        }
    }
}
