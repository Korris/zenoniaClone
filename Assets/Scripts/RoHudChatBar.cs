using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Collapsed chat of the RO Soft HUD (02-hud.png): the round chat button (red unread count) and the
    /// navy one-line bar "World | Rin: Anyone for Sograt? | ^" with the newest line of any channel, its channel name in that channel's
    /// colour. Tapping the button, the bar or the chevron opens the chat panel (ChatWindow). Box model: padding 4 / 14, gaps 8 (rules).
    /// Placement (user 19/11: "cái khung chat ở bản mobile cho nằm giữa", a deliberate change from the mockup's bottom-left): button + bar
    /// as one group, centred on the screen at the bottom but kept in the free span between the joystick and the skill ring; the bar
    /// shrinks (never under MinBarW) when that span is narrow (4:3), so it never covers either. PC (RoHud.Pc, no joystick): bottom-left at
    /// level with the RO3 hotbar and left of it (RoHud.PcBottomRow), bar 60 % opaque; the open panel (RoHudChatPanel) sits above it.
    /// </summary>
    public sealed partial class RoHudChatBar : ChatFeed
    {
        const int PadX = 14, PadY = 4, Gap = 8;
        const float BubbleGap = 6f, MinBarW = 170f, MaxBarW = 400f;
        const string WorldTealHex = "5FE0CF"; // 02-hud.png's "Thế giới" (ChatGPT review 05/12: teal, not green)
        static readonly Color WorldTeal = RoSoftTheme.Hex("#" + WorldTealHex);
        /// <summary>Free span edges: right of the joystick ring, left of the skill ring (its left slot), units from the safe-area sides.</summary>
        static readonly float JoyRight = RoHud.JoyX + RoHud.JoySize * 0.5f + 8f, RingLeft = RoHud.AttackX + RoHud.SkillArc * 0.951f + RoHud.SkillSize * 0.5f + 8f;

        /// <summary>Lays the group out each frame the safe-area width changed (rotation, window resize).</summary>
        sealed class Centre : MonoBehaviour
        {
            public RectTransform group;
            float shownW = -1f;
            void LateUpdate()
            {
                float w = ((RectTransform)transform).rect.width;
                if (Mathf.Abs(w - shownW) < 0.5f) return;
                shownW = w;
                if (RoHud.Pc) // PC: no joystick, bottom-left like a PC chat (the panel opens on the same corner), left of the hotbar
                {
                    float pcBarW, scale;
                    RoHud.PcBottomRow(w, RoHud.ChatBubbleSize + BubbleGap, out pcBarW, out scale);
                    group.sizeDelta = new Vector2(RoHud.ChatBubbleSize + BubbleGap + pcBarW, group.sizeDelta.y);
                    group.anchoredPosition = new Vector2(RoHud.Margin, group.anchoredPosition.y);
                    return;
                }
                float span = w - JoyRight - RingLeft, bubble = RoHud.ChatBubbleSize + BubbleGap;
                float barW = Mathf.Clamp(span - bubble, MinBarW, MaxBarW), gw = bubble + barW;
                float x = Mathf.Clamp((w - gw) * 0.5f, JoyRight, Mathf.Max(JoyRight, w - RingLeft - gw)); // screen centre, kept in the span
                group.sizeDelta = new Vector2(gw, group.sizeDelta.y);
                group.anchoredPosition = new Vector2(x, group.anchoredPosition.y);
            }
        }
        GameObject badge;
        Text badgeText, channel, line;
        float shownTime = -1f;

        public static RoHudChatBar Build(Transform layer, Action open)
        {
            if (AstralHud.On) return BuildAstral(layer, open); // Astral Compass: RoHudChatBar.Astral.cs
            var v = new RoHudChatBar();
            v.root = UiKit.Fill(layer, "RoChat");
            RectTransform group = RoHud.Box(v.root, "Group", RoHud.BottomLeft, 0f, RoHud.Pc ? RoHud.PcChatY : RoHud.ChatY, RoHud.ChatBubbleSize + BubbleGap + RoHud.ChatBarW, RoHud.ChatBarH);
            group.pivot = new Vector2(0f, 0.5f);
            NameTags.Occlude(group); // the bar is 90 % opaque: no name tag / monster foot label shows through it

            RectTransform bubble = RoHud.Box(group, "ChatButton", new Vector2(0f, 0.5f), RoHud.ChatBubbleSize * 0.5f, 0f, RoHud.ChatBubbleSize, RoHud.ChatBubbleSize);
            Image art = RoHud.Art(bubble, "hud-chat-button", true);
            UiWinKit.MakeButton(art, () => open());
            RectTransform b;
            v.badgeText = RoHud.Pill(bubble, "Badge", RoHud.TopRight, new Vector2(0.5f, 0.5f), -4f, -4f, 18f, "hud-badge-alert", null, 0f, "", 10, Color.white, out b, 18f);
            b.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(4, 4, 1, 1);
            v.badge = b.gameObject;
            RoHud.KeyCap(bubble, new Vector2(0.5f, 1f), 0f, -2f, InputAdapter.KeyLabel(GameKey.Chat)); // PC: Enter, centred on top (a left-corner cap ran off the screen edge)

            RectTransform bar = UiKit.Fill(group, "Bar");
            bar.offsetMin = new Vector2(RoHud.ChatBubbleSize + BubbleGap, 0f); // right of the button, the rest of the group
            v.root.gameObject.AddComponent<Centre>().group = group;
            Image barArt = RoHud.Art(bar, "hud-chat-bar-grey", true); // 02-hud.png: opaque grey-blue (ChatGPT sheet K, review 05/12), not bright blue
            barArt.color = new Color(0.92f, 0.93f, 0.92f, RoHud.Pc ? 0.85f : 0.95f); // review: 8 % darker, a touch greener; // PC: a little see-through while nobody types (RO3 review); typing opens the panel
            UiWinKit.MakeButton(barArt, () => open());
            var row = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(PadX, PadX, PadY, PadY);
            row.spacing = Gap;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            float h = RoHud.ChatBarH - PadY * 2;
            v.channel = RoHud.Label(UiKit.Rect(bar, "Channel", 0f, 0f, 10f, h), "World", 14, WorldTeal, TextAnchor.MiddleLeft);
            Text sep = RoHud.Label(UiKit.Rect(bar, "Sep", 0f, 0f, 4f, h), "|", 13, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleCenter, false);
            v.line = RoHud.Label(UiKit.Rect(bar, "Line", 0f, 0f, 10f, h), "", 14, Color.white, TextAnchor.MiddleLeft, false);
            v.line.horizontalOverflow = HorizontalWrapMode.Wrap;
            v.line.verticalOverflow = VerticalWrapMode.Truncate;
            v.line.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            v.line.GetComponent<LayoutElement>().minWidth = 40f;
            v.line.GetComponent<LayoutElement>().preferredWidth = 1f; // a long line must not squeeze the channel name: it only takes the space left
            RectTransform chev = UiKit.Rect(bar, "Expand", 0f, 0f, 14f, 10f);
            RoHud.Art(chev, "hud-chevron-up");
            var le = chev.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = 16f; le.preferredHeight = le.minHeight = 10f;
            v.SetUnread(0);
            return v;
        }

        public override void SetUnread(int n)
        {
            if (badge == null) return; // flat PC kit: the chat panel is always open, this bar is an empty stand-in
            badge.SetActive(n > 0);
            badgeText.text = n > 99 ? "99+" : n.ToString();
        }

        public override void Refresh(IList<ChatMessage> history)
        {
            if (channel == null) { RefreshAstral(history); return; }
            if (history.Count == 0) { channel.text = "World"; line.text = ""; shownTime = -1f; return; }
            ChatMessage m = history[history.Count - 1];
            if (m.Time == shownTime) return; // the bar has no fading: only a new line changes it
            shownTime = m.Time;
            channel.text = "<color=#" + (m.Channel == ChatChannel.World ? WorldTealHex : ChatTextFormat.Feed.Tag(m.Channel)) + ">" + m.Channel + "</color>"; // World in 02-hud.png's teal
            line.text = string.IsNullOrEmpty(m.Sender) ? m.Text : m.Sender + ": " + m.Text;
        }
    }
}
