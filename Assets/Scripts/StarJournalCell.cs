using System;
using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// An item / equipment cell of the Star Journal: the painted cream slot (slot-item or slot-equip, -selected / -empty variants), the
    /// item icon (icon area 58-64 % of the cell per spec 3.4), the quantity badge (badge-qty + dark number, bottom right) or "+N",
    /// the gold selection arrow above when selected, and a faint ghost icon of what belongs in an empty worn slot.
    /// </summary>
    public sealed class StarJournalCell
    {
        public readonly RectTransform Root;
        public readonly Image Back, Icon;
        readonly Image badge, arrow;
        readonly Text count;
        readonly string normal, selected, empty;
        readonly float size;

        /// <summary>`kind` = "slot-item" or "slot-equip"; (x, y) top-left, w x h in design units.</summary>
        public StarJournalCell(Transform parent, string name, float x, float y, float w, float h, string kind, Action onClick)
        {
            normal = kind; selected = kind + "-selected"; empty = kind + "-empty";
            size = Mathf.Min(w, h);
            Root = UiKit.Rect(parent, name, x, y, w, h);
            Root.pivot = new Vector2(0.5f, 0.5f); // scale about the centre (selected state)
            Root.anchoredPosition = new Vector2(x + w * 0.5f, -(y + h * 0.5f));
            Back = U.Img(Root, "Back", 0f, 0f, w, h, kind, onClick != null);
            Back.preserveAspect = false;
            float box = size * 0.8f;
            Icon = UiKit.Rect(Root, "Icon", (w - box) * 0.5f, (h - box) * 0.5f, box, box).gameObject.AddComponent<Image>();
            Icon.preserveAspect = true;
            Icon.raycastTarget = false;
            badge = U.Img(Root, "Badge", w - size * 0.5f, h - size * 0.36f, size * 0.52f, size * 0.36f, "badge-qty");
            badge.preserveAspect = false;
            count = U.Txt(badge.transform, "Count", 0f, 0f, size * 0.52f, size * 0.36f, "", Mathf.RoundToInt(size * 0.24f), U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            arrow = U.Img(Root, "Arrow", w * 0.5f - 11.5f, -15f, 23f, 17f, "select-arrow");
            if (onClick != null) U.Clickable(Back, onClick);
        }

        /// <summary>`emptySlot` = nothing here (empty art); `off` = a slot past the bag's size (faded, no taps matter).</summary>
        public void SetState(bool isSelected, bool emptySlot, bool off = false)
        {
            string piece = isSelected ? selected : emptySlot ? empty : normal;
            Sprite s = StarJournalArt.Get(piece) ?? StarJournalArt.Get(normal);
            Back.sprite = s;
            Back.color = off ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            arrow.enabled = isSelected && arrow.sprite != null;
            Root.localScale = Vector3.one * (isSelected ? 1.07f : 1f); // the selected slot stands out 7 % and draws over its neighbours (R1 B06)
            if (isSelected) Root.SetAsLastSibling();
        }

        /// <summary>`scale` = share of the cell the VISIBLE painting should span (alpha bounds, StarJournalIconFit), capped so it never overflows.</summary>
        public void SetIcon(Sprite sprite, Color tint, float scale = 0.84f)
        {
            Icon.sprite = sprite;
            Icon.enabled = sprite != null;
            Icon.color = tint;
            Vector2 rs = Root.sizeDelta;
            float box = Mathf.Min(size * 1.08f, size * scale / StarJournalIconFit.Fill(sprite));
            Icon.rectTransform.anchoredPosition = new Vector2((rs.x - box) * 0.5f, -(rs.y - box) * 0.5f);
            Icon.rectTransform.sizeDelta = new Vector2(box, box);
        }

        /// <summary>Quantity in the round badge ("" hides it); plain text (e.g. "+3", "Lv30") prints without the badge.</summary>
        public void SetCount(string text, bool withBadge)
        {
            bool shown = !string.IsNullOrEmpty(text);
            badge.enabled = shown && withBadge && badge.sprite != null;
            count.text = shown ? text : "";
            count.color = withBadge ? U.Text : Color.white;
            Outline o = count.GetComponent<Outline>();
            if (!withBadge && shown && o == null) { o = count.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.2f, 0.12f, 0.1f, 0.9f); }
            if (o != null) o.enabled = !withBadge;
        }
    }
}
