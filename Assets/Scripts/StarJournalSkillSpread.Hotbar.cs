using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>Hands the drag gestures of a skill node or a hotbar slot to the Skills spread (the Training Hall's pattern).</summary>
    public sealed class StarJournalSkillDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        StarJournalSkillSpread spread;
        bool node;
        int index;

        public void Init(StarJournalSkillSpread owner, bool isNode, int i) { spread = owner; node = isNode; index = i; }
        public void OnBeginDrag(PointerEventData e) { spread.BeginDrag(node, index, e.position); }
        public void OnDrag(PointerEventData e) { spread.MoveDrag(e.position); }
        public void OnEndDrag(PointerEventData e) { spread.EndDrag(e.position); }
    }

    /// <summary>
    /// The hotbar at the foot of Skill Details (spec 3.5 D): "Drag skills to the hotbar", the gold tray with 8 slots (45 units, key badges
    /// 1-8; Dash stays outside, as in game). Tap = select the skill in it / place the skill in assign mode (slots light up). Drag: a learned
    /// node onto a slot places it, a slot onto another swaps (SkillLoadout.Place), a slot dropped off the tray is cleared; the 52-unit icon
    /// follows the pointer on the journal's top layer. Every drop asks the same ISkillTreeActions.Assign as a tap.
    /// </summary>
    public sealed partial class StarJournalSkillSpread
    {
        const float SlotX = 625f, SlotY = 548f, SlotSize = 45f, SlotStep = 50f, GhostSize = 52f;

        readonly Image[] slotFrames = new Image[SkillLoadout.Slots], slotIcons = new Image[SkillLoadout.Slots];
        readonly float[] slotFlash = new float[SkillLoadout.Slots];
        RectTransform tray;
        Image ghost;
        int dragSkill = -1, dragFrom = -1;

        void BuildHotbar(RectTransform right)
        {
            U.Img(right, "HintRuleL", 640f, 514f, 70f, 4f, "rule-short").preserveAspect = false;
            U.Img(right, "HintRuleR", 958f, 514f, 70f, 4f, "rule-short").preserveAspect = false;
            U.Img(right, "HintStarL", 712f, 506f, 16f, 16f, "heading-star");
            U.Img(right, "HintStarR", 940f, 506f, 16f, 16f, "heading-star");
            U.Txt(right, "Hint", 664f, 503f, 341f, 24f, "Drag skills to the hotbar", 18, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            tray = U.Img(right, "Tray", 608f, 532f, 428f, 69f, "hotbar-tray").rectTransform;
            tray.GetComponent<Image>().preserveAspect = false;
            for (int i = 0; i < slotFrames.Length; i++)
            {
                int slot = i;
                slotFrames[i] = U.Img(right, "Slot" + i, SlotX + i * SlotStep, SlotY, SlotSize, SlotSize, "hotbar-slot", true);
                slotIcons[i] = U.Img(slotFrames[i].transform, "Icon", 2f, 2f, SlotSize - 4f, SlotSize - 4f, null); // 41 units (R1 S07)
                slotIcons[i].preserveAspect = true;
                Image key = U.Img(right, "Key" + i, SlotX + i * SlotStep - 4f, SlotY - 12f, 20f, 20f, "key-badge");
                U.Txt(key.transform, "N", 0f, 0f, 20f, 20f, (i + 1).ToString(), 14, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Clickable(slotFrames[i], () => OnSlot(slot));
                slotFrames[i].gameObject.AddComponent<StarJournalSkillDrag>().Init(this, false, i);
            }
        }

        void RefreshHotbar(PlayerState p, HeroController hero)
        {
            for (int i = 0; i < slotIcons.Length; i++)
            {
                int skill = p.Loadout[i];
                Sprite s = skill >= 0 ? StarJournalSkillIcons.Get(SkillTable.Get(p.ClassId, skill)) : null;
                slotIcons[i].sprite = s; slotIcons[i].enabled = s != null;
                StarJournalArt.Set(slotFrames[i], assignMode || dragSkill >= 0 ? "hotbar-target" : s == null ? "hotbar-empty" : "hotbar-slot");
            }
        }

        void PulseHotbar(float t)
        {
            for (int i = 0; i < slotFrames.Length; i++)
            {
                float flash = Mathf.Clamp01((slotFlash[i] - t) / 0.18f);
                float pulse = assignMode || dragSkill >= 0 ? 0.8f + 0.2f * Mathf.Sin(t * 6f) : 1f;
                slotFrames[i].color = Color.Lerp(new Color(pulse, pulse, pulse, 1f), new Color(1.2f, 1.15f, 0.8f, 1f), flash);
            }
        }

        void FlashSlot(int slot) { if (slot >= 0 && slot < slotFlash.Length) slotFlash[slot] = Time.unscaledTime + 0.18f; }

        // ---- drag ----

        internal void BeginDrag(bool fromNode, int index, Vector2 screen)
        {
            PlayerState p = RpgSession.Player;
            if (p == null || StarJournal.Flipping) return;
            int skill = fromNode ? index : p.Loadout[index];
            if (skill < 0) return;
            if (p.Skills[skill] <= 0) { Say(ActionResult.Fail("Learn the skill first")); Refresh(); return; }
            selected = skill;
            assignMode = false;
            dragSkill = skill;
            dragFrom = fromNode ? -1 : index;
            if (ghost == null)
            {
                ghost = U.Img(StarJournal.Instance.Top, "DragGhost", 0f, 0f, GhostSize, GhostSize, null);
                ghost.preserveAspect = true;
                ghost.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0f, -3f);
            }
            ghost.sprite = StarJournalSkillIcons.Get(SkillTable.Get(p.ClassId, skill));
            ghost.enabled = true;
            ghost.gameObject.SetActive(true);
            ghost.transform.SetAsLastSibling();
            Refresh();
            MoveDrag(screen);
        }

        internal void MoveDrag(Vector2 screen)
        {
            if (dragSkill < 0 || ghost == null) return;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(StarJournal.Instance.Top, screen, null, out local);
            ghost.rectTransform.anchoredPosition = new Vector2(local.x - GhostSize * 0.5f, local.y + GhostSize * 0.5f);
        }

        internal void EndDrag(Vector2 screen)
        {
            if (dragSkill < 0) return;
            int skill = dragSkill, from = dragFrom, over = -1;
            for (int i = 0; i < slotFrames.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(slotFrames[i].rectTransform, screen, null)) over = i;
            bool offTray = !RectTransformUtility.RectangleContainsScreenPoint(tray, screen, null);
            CancelDrag();
            if (over >= 0 && over != from) { Say(SkillTreeActions.Current.Assign(over, skill)); FlashSlot(over); }
            else if (from >= 0 && offTray) Say(SkillTreeActions.Current.Assign(from, -1));
            Refresh();
        }

        void CancelDrag()
        {
            dragSkill = dragFrom = -1;
            if (ghost != null) ghost.gameObject.SetActive(false);
        }

        /// <summary>Capture runs: skill `index` held over the middle of the tray (the drag look, nothing assigned).</summary>
        void TestDragDemo(int index)
        {
            Vector3 c = slotFrames[4].rectTransform.TransformPoint(slotFrames[4].rectTransform.rect.center);
            Vector2 node = RectTransformUtility.WorldToScreenPoint(null, nodes[index].Root.TransformPoint(nodes[index].Root.rect.center));
            BeginDrag(true, index, node);
            MoveDrag(Vector2.Lerp(node, RectTransformUtility.WorldToScreenPoint(null, c), 0.85f));
        }
    }
}
