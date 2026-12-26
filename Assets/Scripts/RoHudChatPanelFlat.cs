using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// The chat of the flat PC HUD (mockup hud-flat-pc-r3-chatgpt.png, bottom-left): ONE panel that is always open (no collapsed bar, no close X):
    /// a tab row (All, Map, Party, Whisper, System; the first is selected), the message area, and at the bottom the round "..." button, the input
    /// field "Enter message..." and the olive send button with the paper plane inside the field's right end. The mockup also has World and Guild tabs:
    /// the game has no Guild channel, and its "World" tab already shows every channel, so that one is labelled "All". Whisper / Map / Party / System
    /// filter by channel; typing on All or System sends to World. Same ChatWindow contract as RoHudChatPanel (field, placeholder, input, send).
    /// The panel width follows AstralHudFlat.Row (the cluster of potions / tray / journal on its right keeps its place). Ink on the cream plate.
    /// </summary>
    public sealed class RoHudChatPanelFlat : ChatPanel
    {
        static readonly ChatChannel[] Tabs = { ChatChannel.World, ChatChannel.Map, ChatChannel.Party, ChatChannel.Whisper, ChatChannel.System };
        static readonly string[] Names = { "All", "Map", "Party", "Whisper", "System" };
        const float Pad = 6f, TabTop = 5f, TabH = 22f, InputH = 26f, DotsW = 26f, TabCorner = 7f;
        const int LinesShown = 6; // the area holds ~4; extra lines (a wrapped message) just scroll off the top, clipped

        ChatChannel tab = ChatChannel.World;
        Action changed;
        readonly Image[] tabArt = new Image[Tabs.Length];
        readonly Text[] tabLabels = new Text[Tabs.Length];
        Text lines;

        /// <summary>Keeps the panel's width in step with the safe area (AstralHudFlat.Row), so it never reaches the potion slots.</summary>
        sealed class FitWidth : MonoBehaviour
        {
            float shownW = -1f;
            void LateUpdate()
            {
                RectTransform parent = transform.parent as RectTransform;
                if (parent == null) return;
                float w = parent.rect.width;
                if (Mathf.Abs(w - shownW) < 0.5f) return;
                shownW = w;
                float scale;
                float chat = AstralHudFlat.Row(w, out scale);
                RectTransform rt = (RectTransform)transform;
                rt.sizeDelta = new Vector2(chat, rt.sizeDelta.y);
            }
        }

        public static RoHudChatPanelFlat Build(Transform layer, Action changed, Action send)
        {
            var v = new RoHudChatPanelFlat { changed = changed };
            v.root = UiWinKit.Anchored(layer, "FlatChatPanel", Vector2.zero, Vector2.zero, AstralHudFlat.ChatLeft, AstralHudFlat.ChatBottom, AstralHudFlat.ChatW, AstralHudFlat.ChatH);
            AstralHud.Slice(v.root, AstralHudArt.FlatChatPanel, 0.2f, 16f, true); // raycast: a click on the panel never attacks
            v.root.gameObject.AddComponent<FitWidth>();

            // tab row: equal tabs, gap 2
            RectTransform row = AstralHudFlat.Edge(v.root, "Tabs", new Vector2(0f, 1f), Vector2.one, new Vector2(Pad, -(TabTop + TabH)), new Vector2(-Pad, -TabTop));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 2f;
            hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = hl.childForceExpandHeight = true;
            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                RectTransform t = UiKit.Rect(row, "Tab" + Tabs[i], 0f, 0f, 10f, TabH);
                v.tabArt[i] = AstralHud.Slice(t, AstralHudArt.FlatChatTabOff, 0.35f, TabCorner, true);
                UiWinKit.MakeButton(v.tabArt[i], () => v.SelectTab(index));
                Text lab = AstralHud.Txt(AstralHudFlat.Edge(t, "Label", Vector2.zero, Vector2.one, new Vector2(2f, 0f), new Vector2(-2f, 0f)), Names[i], 12, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
                lab.resizeTextForBestFit = true; lab.resizeTextMinSize = 8; lab.resizeTextMaxSize = 12;
                lab.horizontalOverflow = HorizontalWrapMode.Wrap;
                v.tabLabels[i] = lab;
            }

            // message area between the tabs and the input row, clipped
            RectTransform area = AstralHudFlat.Edge(v.root, "Lines", Vector2.zero, Vector2.one, new Vector2(10f, Pad + InputH + 3f), new Vector2(-10f, -(TabTop + TabH + 3f)));
            area.gameObject.AddComponent<RectMask2D>();
            v.lines = AstralHud.Txt(UiKit.Fill(area, "Text"), "", 12, AstralHudFlat.Ink, TextAnchor.LowerLeft, false, false);
            v.lines.horizontalOverflow = HorizontalWrapMode.Wrap;
            v.lines.verticalOverflow = VerticalWrapMode.Overflow;
            v.lines.lineSpacing = 1.05f;

            // input row: "..." button, field with the send button inside its right end
            RectTransform inputRow = AstralHudFlat.Edge(v.root, "InputRow", Vector2.zero, new Vector2(1f, 0f), new Vector2(Pad, Pad), new Vector2(-Pad, Pad + InputH));
            RectTransform dots = AstralHudFlat.Edge(inputRow, "Dots", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(DotsW, 0f));
            Image dotsArt = AstralHud.Slice(dots, AstralHudArt.FlatRoundButton, 0.3f, 8f, true);
            AstralHud.Txt(UiKit.Fill(dots, "Dots"), "•••", 10, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            UiWinKit.MakeButton(dotsArt, () => { if (v.input != null && v.input.enabled) v.input.ActivateInputField(); }); // focus the field

            v.field = AstralHudFlat.Edge(inputRow, "Input", Vector2.zero, Vector2.one, new Vector2(DotsW + 4f, 0f), Vector2.zero);
            Image box = AstralHud.Slice(v.field, AstralHudArt.FlatChatInput, 0.3f, 8f, true);
            v.placeholder = RoHud.Label(Inset(v.field, "Placeholder", 10f, 2f, 58f), "Enter message...", 12, RoSoftTheme.InkSoft, TextAnchor.MiddleLeft, false);
            v.placeholder.fontStyle = FontStyle.Italic;
            Text typed = RoHud.Label(Inset(v.field, "Typed", 10f, 2f, 58f), "", 12, AstralHudFlat.Ink, TextAnchor.MiddleLeft, false);
            typed.supportRichText = false;
            v.input = v.field.gameObject.AddComponent<InputField>();
            v.input.targetGraphic = box; v.input.textComponent = typed; v.input.placeholder = v.placeholder;
            v.input.lineType = InputField.LineType.SingleLine; v.input.characterLimit = ChatHub.MaxLength;
            v.input.caretColor = AstralHudFlat.Ink;
            v.input.onValidateInput = (text, pos, c) => c == '\t' ? '\0' : c; // Tab switches the channel, it is never typed
            RectTransform sendRt = AstralHudFlat.Edge(v.field, "Send", new Vector2(1f, 0f), Vector2.one, new Vector2(-53f, 3f), new Vector2(-3f, -3f));
            Image sendArt = AstralHud.Fill(sendRt, "Art", AstralHudArt.FlatChatSend); // whole piece: the plane stays in its right end
            UiWinKit.MakeButton(sendArt, () => send());

            v.ShowTab(0);
            NameTags.Occlude(v.root); // the IMGUI name tags stay off the panel
            return v;
        }

        /// <summary>Child of `parent` inset `px` left, `py` top / bottom and `right` on the right.</summary>
        static RectTransform Inset(RectTransform parent, string name, float px, float py, float right)
        {
            RectTransform rt = UiKit.Fill(parent, name);
            rt.offsetMin = new Vector2(px, py); rt.offsetMax = new Vector2(-right, -py);
            return rt;
        }

        /// <summary>Typing on All (the World tab) or System sends to World; the other tabs send to their own channel.</summary>
        public override ChatChannel SendChannel { get { return tab == ChatChannel.System ? ChatChannel.World : tab; } }

        public override void NextChannel() { SelectTab((Array.IndexOf(Tabs, tab) + 1) % Tabs.Length); }

        public override void Refresh(IList<ChatMessage> history)
        {
            List<ChatMessage> picked = ChatTextFormat.Recent(history, tab, LinesShown);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < picked.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(ChatTextFormat.Line(picked[i], ChatTextFormat.RoSoft));
            }
            lines.text = sb.ToString();
        }

        void SelectTab(int i)
        {
            tab = Tabs[i];
            ShowTab(i);
            changed();
        }

        void ShowTab(int selected)
        {
            Sprite on = AstralCompassArt.Sliced(AstralHudArt.FlatChatTabOn, 0.35f), off = AstralCompassArt.Sliced(AstralHudArt.FlatChatTabOff, 0.35f);
            for (int k = 0; k < Tabs.Length; k++)
            {
                Sprite s = k == selected ? on : off;
                tabArt[k].sprite = s;
                if (s != null) tabArt[k].pixelsPerUnitMultiplier = s.border.x / TabCorner; // both tab arts keep the same corner size
            }
        }
    }
}
