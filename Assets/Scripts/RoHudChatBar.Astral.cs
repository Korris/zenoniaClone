using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// RoHudChatBar, Astral Compass look. PC (mockup bottom-left): the round chat button (s09-03) overlapping a cream input bar (s09-06) that
    /// shows "Enter message..." or the newest line, with the paper plane (s09-07) at its right end; a tap on either opens the chat panel
    /// (Enter too: ChatWindow). Mobile: just the round chat button bottom-left under the joystick (the panel opens on tap). Unread count
    /// = red bead (s05-10) on the button. Same ChatFeed contract as the classic bar (Refresh / SetUnread).
    /// </summary>
    public sealed partial class RoHudChatBar
    {
        const string PlaceholderText = "Enter message...";
        static readonly Color PlaceholderInk = new Color(0.4f, 0.43f, 0.56f, 1f);

        /// <summary>Re-lays the PC group when the safe-area width changes: the bar takes what the centre cluster leaves (AstralHud.PcRow).</summary>
        sealed class AstralLayout : MonoBehaviour
        {
            public RectTransform group, bar;
            public float bubble;
            float shownW = -1f;
            void LateUpdate()
            {
                float w = ((RectTransform)transform).rect.width;
                if (Mathf.Abs(w - shownW) < 0.5f) return;
                shownW = w;
                float scale;
                float barW = AstralHud.PcRow(w, out scale);
                group.sizeDelta = new Vector2(bubble - 10f + barW, group.sizeDelta.y);
            }
        }

        static RoHudChatBar BuildAstral(Transform layer, Action open)
        {
            if (AstralHudFlat.On) return BuildFlatStandIn(layer); // flat PC kit: the chat panel is always open (RoHudChatPanelFlat)
            var v = new RoHudChatBar();
            bool pc = RoHud.Pc;
            float bubble = pc ? 42f : 52f, h = pc ? 37f : bubble;
            v.root = UiKit.Fill(layer, "RoChat");
            RectTransform group = RoHud.Box(v.root, "Group", RoHud.BottomLeft, 0f, pc ? 53f : 58f, bubble - 10f + 250f, h);
            group.pivot = new Vector2(0f, 0.5f);
            group.anchoredPosition = new Vector2(AstralHud.Margin, pc ? 53f : 58f);
            if (!pc) group.sizeDelta = new Vector2(bubble, h);
            NameTags.Occlude(group);

            RectTransform bar = null;
            if (pc) // the bar first, so the round button overlaps its left end
            {
                bar = UiKit.Fill(group, "Bar");
                bar.offsetMin = new Vector2(bubble - 10f, 0f);
                Image barArt = AstralHud.Slice(bar, AstralHudArt.ChatBar, 0.35f, 14f, true);
                UiWinKit.MakeButton(barArt, () => open());
                RectTransform lineRt = UiKit.Fill(bar, "Line");
                lineRt.offsetMin = new Vector2(22f, 4f); lineRt.offsetMax = new Vector2(-40f, -4f);
                v.line = AstralHud.Txt(lineRt, PlaceholderText, 14, PlaceholderInk, TextAnchor.MiddleLeft, false, false);
                v.line.horizontalOverflow = HorizontalWrapMode.Wrap;
                v.line.verticalOverflow = VerticalWrapMode.Truncate;
                AstralHud.Put(bar, "Send", AstralHudArt.ChatSend, new Vector2(1f, 0.5f), -20f, 0f, 26f, 26f);
            }

            RectTransform bub = RoHud.Box(group, "ChatButton", new Vector2(0f, 0.5f), bubble * 0.5f, 0f, bubble, bubble);
            Image art = AstralHud.Fill(bub, "Art", AstralHudArt.ChatBubble);
            art.raycastTarget = true;
            UiWinKit.MakeButton(art, () => open());
            Image bead = AstralHud.Put(bub, "Badge", AstralHudArt.DotRed, RoHud.TopRight, -2f, -2f, 20f, 20f);
            v.badgeText = AstralHud.Txt(UiKit.Fill(bead.transform, "Count"), "", 9, Color.white, TextAnchor.MiddleCenter);
            v.badge = bead.gameObject;
            if (pc)
            {
                var layout = v.root.gameObject.AddComponent<AstralLayout>();
                layout.group = group; layout.bar = bar; layout.bubble = bubble;
            }
            v.SetUnread(0);
            return v;
        }

        void RefreshAstral(IList<ChatMessage> history)
        {
            if (line == null) return; // mobile: the button only
            if (history.Count == 0) { line.text = PlaceholderText; line.color = PlaceholderInk; shownTime = -1f; return; }
            ChatMessage m = history[history.Count - 1];
            if (m.Time == shownTime) return;
            shownTime = m.Time;
            string tag = m.Channel == ChatChannel.World ? "1E9C8C" : ChatTextFormat.Feed.Tag(m.Channel); // darker teal on the cream bar
            string text = string.IsNullOrEmpty(m.Sender) ? m.Text : m.Sender + ": " + m.Text;
            line.color = AstralHud.Ink;
            line.text = "<color=#" + tag + ">" + m.Channel + "</color>  " + text;
        }
    }
}
