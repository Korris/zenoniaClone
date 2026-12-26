using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Left page "&lt;Class&gt; Skills" (spec 3.5 A): Lv / Skill Points pills, the zodiac ring, 8 nodes (81 units, rank badge on the bottom edge,
    /// name below in two lines, padlock + "Lv N" when locked, gold glow + arrow when selected, soft pulse when it can be learned) and one
    /// link per real prerequisite (SkillDef.Prereqs): a painted gold line stretched centre to centre under the nodes, a star at its middle;
    /// met = gold, not yet = grey-brown. Respec (cost from SkillRespec, two taps).
    /// </summary>
    public sealed partial class StarJournalSkillSpread
    {
        const float NodeSize = 84f, NodeY0 = 249.5f, NodeY1 = 417.5f; // R2: 84-unit frames on the R1 centres
        static readonly float[] NodeX = { 169.5f, 271.5f, 373.5f, 475.5f };

        sealed class Node
        {
            public RectTransform Root;
            public Image Frame, Icon, Glow, Arrow, Lock, Badge;
            public Text Rank, Name, Level;
            public bool Learnable;
        }

        sealed class Link { public Image Line, Star; public SkillReq Need; }

        readonly Node[] nodes = new Node[SkillDef.PerClass];
        readonly List<Link> links = new List<Link>();
        StarJournalDecor.HeadingBox title;
        Text levelPill, spPill, respecLabel;
        Image respecBack;
        RectTransform linkHolder, treePage;

        void BuildTree(RectTransform left)
        {
            treePage = left;
            title = StarJournalDecor.Heading(left, "Warrior Skills", 180f, 78f, 375f, 60f, 47);
            U.Img(left, "StarL", 200f, 160f, 18f, 18f, "heading-star");
            U.Img(left, "StarR", 530f, 160f, 18f, 18f, "heading-star");
            levelPill = Pill(left, "Level", 224f, 151f, 104f);
            spPill = Pill(left, "Points", 343f, 151f, 178f);
            U.Img(left, "Zodiac", 196f, 189f, 337f, 337f, "zodiac-character").color = StarJournalUi.Zodiac;
            linkHolder = UiKit.Rect(left, "Links", 0f, 0f, StarJournal.FrameW, StarJournal.FrameH);
            for (int i = 0; i < nodes.Length; i++) nodes[i] = BuildNode(left, i, NodeX[i % 4], i < 4 ? NodeY0 : NodeY1);
            U.Img(left, "RespecFlourishL", 206f, 594f, 46f, 5f, "rule-short").preserveAspect = false;
            U.Img(left, "RespecFlourishR", 497f, 594f, 46f, 5f, "rule-short").preserveAspect = false;
            respecBack = U.Img(left, "Respec", 258f, 572f, 233f, 45f, "pill-currency", true);
            U.Img(respecBack.transform, "Coin", 16f, 6f, 33f, 33f, "coin");
            respecLabel = U.Txt(respecBack.transform, "Label", 52f, 0f, 170f, 45f, "", 21, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Clickable(respecBack, OnRespec);
        }

        static Text Pill(RectTransform page, string name, float x, float y, float w)
        {
            Image p = U.Img(page, name, x, y, w, 36f, "pill-count");
            return U.Txt(p.transform, "Text", 0f, 0f, w, 36f, "", 20, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
        }

        Node BuildNode(RectTransform page, int i, float x, float y)
        {
            var n = new Node();
            n.Root = UiKit.Rect(page, "Node" + i, x, y, NodeSize, NodeSize);
            n.Glow = U.Img(n.Root, "Glow", -10.5f, -10.5f, 102f, 102f, "skill-glow");
            n.Frame = U.Img(n.Root, "Frame", 0f, 0f, NodeSize, NodeSize, "skill-frame", true);
            n.Icon = U.Img(n.Root, "Icon", 5f, 5f, NodeSize - 10f, NodeSize - 10f, null); // 74 units: the painting fills the frame
            n.Icon.preserveAspect = true;
            n.Lock = U.Img(n.Root, "Lock", NodeSize * 0.5f - 15f, NodeSize * 0.5f - 22f, 30f, 32f, "skill-lock");
            n.Level = U.Txt(n.Root, "Lv", 0f, NodeSize * 0.5f + 8f, NodeSize, 18f, "", 15, Color.white, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            n.Level.gameObject.AddComponent<Outline>().effectColor = new Color(0.22f, 0.15f, 0.18f, 0.9f);
            n.Badge = U.Img(n.Root, "Badge", NodeSize * 0.5f - 26f, NodeSize - 13f, 52f, 23f, "badge-rank");
            n.Rank = U.Txt(n.Badge.transform, "Rank", 0f, 0f, 52f, 23f, "", 16, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            n.Arrow = U.Img(n.Root, "Arrow", NodeSize * 0.5f - 14f, -24f, 28f, 19f, "select-arrow");
            n.Name = U.Txt(n.Root, "Name", -10f, NodeSize + 12f, NodeSize + 20f, 40f, "", 18, U.Text, TextAnchor.UpperCenter, RoSoftTheme.ExtraBold);
            n.Name.lineSpacing = 0.85f;
            n.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
            int index = i;
            U.Clickable(n.Frame, () => { OnNode(index); OpenSub(1); }); // portrait notebook: a tapped skill opens its details page (the Tree chip brings the tree back)
            n.Frame.gameObject.AddComponent<StarJournalSkillDrag>().Init(this, true, i);
            return n;
        }

        Vector2 NodeCentre(int i) { if (AstralJournalArt.MusicBox) return musicCentre[i]; return new Vector2(NodeX[i % 4] + NodeSize * 0.5f, (i < 4 ? NodeY0 : NodeY1) + NodeSize * 0.5f); }

        /// <summary>One painted line per real prerequisite of this class (SkillTable), centre to centre, under the nodes.</summary>
        void BuildLinks(string classId)
        {
            foreach (Link l in links) { Object.Destroy(l.Line.gameObject); Object.Destroy(l.Star.gameObject); }
            links.Clear();
            foreach (SkillDef d in SkillTable.ForClass(classId))
                foreach (SkillReq r in d.Prereqs)
                {
                    Vector2 a = NodeCentre(r.Index), b = NodeCentre(d.Index), v = b - a;
                    RectTransform rt = UiWinKit.Anchored(linkHolder, "Link" + r.Index + "-" + d.Index, new Vector2(0f, 1f), new Vector2(0f, 0.5f), a.x, -a.y, v.magnitude, 6f); // ~3 units of visible gold line (R1 S03)
                    rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-v.y, v.x) * Mathf.Rad2Deg);
                    Image line = rt.gameObject.AddComponent<Image>();
                    line.raycastTarget = false;
                    Vector2 m = (a + b) * 0.5f;
                    Image star = U.Img(linkHolder, "LinkStar" + r.Index + "-" + d.Index, m.x - 9f, m.y - 9f, 18f, 18f, "link-star");
                    links.Add(new Link { Line = line, Star = star, Need = r });
                }
        }

        void RefreshTree(PlayerState p, HeroController hero)
        {
            if (AstralJournalArt.MusicBox) { RefreshTreeMusic(p, hero); return; }
            title.SetText(hero.Class.Name + " Skills");
            levelPill.text = "Lv. " + p.Level;
            spPill.text = "Skill Points    " + p.SkillPointsFree;
            int cost = SkillRespec.Cost(p.Level);
            respecLabel.text = respecArmed ? "Confirm  " + cost.ToString("N0", CultureInfo.InvariantCulture) + " G" : "Respec   " + cost.ToString("N0", CultureInfo.InvariantCulture) + " G";
            StarJournalArt.Set(respecBack, respecArmed ? "btn-danger" : "pill-currency");
            respecLabel.color = respecArmed ? U.ButtonText : U.Text;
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
                StarJournalArt.Set(n.Frame, locked ? "skill-frame-locked" : i == selected ? "skill-frame-selected" : "skill-frame");
                float grow = i == selected ? 5f : 0f; // selected frame 94 units (R1 S02)
                n.Frame.rectTransform.anchoredPosition = new Vector2(-grow, grow);
                n.Frame.rectTransform.sizeDelta = new Vector2(NodeSize + 2f * grow, NodeSize + 2f * grow);
                n.Icon.sprite = StarJournalSkillIcons.Get(d); n.Icon.enabled = n.Icon.sprite != null;
                n.Icon.color = r > 0 ? Color.white : locked ? new Color(0.42f, 0.4f, 0.42f, 1f) : new Color(0.78f, 0.76f, 0.76f, 1f);
                n.Lock.enabled = locked && n.Lock.sprite != null;
                n.Level.text = "";
                n.Rank.text = locked && lr == LearnResult.LevelTooLow ? "Lv " + d.UnlockLevel : r + "/" + SkillDef.MaxRank; // R2 S03: a level lock shows its level on the badge
                n.Rank.color = locked ? U.Disabled : U.Text;
                n.Name.text = TwoLines(d.Name);
                n.Name.color = locked ? U.Disabled : U.Text;
                n.Name.fontSize = d.Name.Length > 16 ? 16 : 18;
                n.Glow.enabled = i == selected && n.Glow.sprite != null;
                n.Arrow.enabled = i == selected && n.Arrow.sprite != null;
            }
        }

        /// <summary>"Power Slash" -> "Power\nSlash" (spec: names in two lines, one word stays on one).</summary>
        static string TwoLines(string name)
        {
            int sp = name.IndexOf(' ');
            return sp > 0 ? name.Substring(0, sp) + "\n" + name.Substring(sp + 1) : name;
        }

        void PulseTree(float t)
        {
            if (AstralJournalArt.MusicBox) return; // the music box marks the selected node with a ring, no glow pulse
            float a = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * 4f));
            for (int i = 0; i < nodes.Length; i++)
            {
                Node n = nodes[i];
                if (i == selected || !n.Learnable || n.Glow.sprite == null) { if (i != selected) n.Glow.enabled = false; n.Glow.color = Color.white; continue; }
                n.Glow.enabled = true;
                n.Glow.color = new Color(1f, 1f, 1f, a * 0.6f);
            }
        }
    }
}
