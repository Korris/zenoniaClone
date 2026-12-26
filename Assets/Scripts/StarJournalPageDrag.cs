using UnityEngine;
using UnityEngine.EventSystems;

namespace ZenoniaProto
{
    /// <summary>
    /// The grab layer of the portrait notebook: an invisible raycast image over the sheet and the page-stack edge, BEHIND the page roots. Anything that already handles a press inside a
    /// page (item cells, skill nodes, buttons, chips, hotbar drags) sits in front of it and wins, so only EMPTY paper (or the stack edge) starts a page turn.
    /// Drag UP from the lower 60 % of the sheet = next page; drag DOWN from the upper half = previous page (StarJournalSheetFlip.BeginDrag / Drag / EndDrag follow the pointer).
    /// Mouse on PC, a finger on mobile (the EventSystem treats both as drags). Mostly sideways drags are ignored.
    /// </summary>
    public sealed class StarJournalPageDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        StarJournalSheetFlip flip;
        RectTransform space;
        int dir;
        bool active;
        float pressY;

        /// <summary>`frame` = the 1280 x 720 design frame: pointer positions are measured in its units, so the turn is the same on every screen size.</summary>
        public void Bind(StarJournalSheetFlip turn, RectTransform frame) { flip = turn; space = frame; }

        /// <summary>Pointer position as design-frame y measured from the top edge (down = larger).</summary>
        bool FrameY(Vector2 screen, Camera cam, out float y)
        {
            Vector2 p;
            bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, cam, out p);
            y = space.rect.yMax - p.y;
            return ok;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            active = false;
            if (flip == null || space == null) return;
            float a, b;
            if (!FrameY(e.pressPosition, e.pressEventCamera, out a) || !FrameY(e.position, e.pressEventCamera, out b)) return;
            Vector2 d = e.position - e.pressPosition;
            if (Mathf.Abs(d.y) < Mathf.Abs(d.x)) return; // a sideways drag is not a page turn
            dir = d.y > 0f ? 1 : -1;
            Rect sheet = StarJournalLayout.Sheet;
            float rel = (a - sheet.y) / sheet.height; // 0 = the hinge edge, 1 = the foot
            if (dir > 0 && rel < 0.4f) return;        // pulling the bottom edge up
            if (dir < 0 && rel > 0.5f) return;        // pulling the top down
            if (!flip.BeginDrag(dir)) return;
            pressY = a;
            active = true;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!active) return;
            float y;
            if (!FrameY(e.position, e.pressEventCamera, out y)) return;
            flip.Drag(dir > 0 ? pressY - y : y - pressY); // frame y grows downward: up = pressY - y
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!active) return;
            active = false;
            flip.EndDrag();
        }
    }
}
