using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Astral Kin ears + tail of a layered hero (TEST 14/12/2026, HeroLayeredSet.Animal.cs). Ears sit on the frame's head anchor (behind the
    /// hair, or in front of it for a near ear), the tail on the frame's hip anchor (behind or in front of the body) and swings about its root
    /// (code sway, ChatGPT: ±5° over 2.4 s). Only sets with class.json "animal" create these renderers.
    /// </summary>
    public sealed partial class HeroLayeredView
    {
        SpriteRenderer ears, tail;

        void HideAnimal()
        {
            if (ears != null) ears.sprite = null;
            if (tail != null) tail.sprite = null;
        }

        /// <summary>h: the frame's head anchor (painted row `row`); dir8: the facing; mirror: the body row is a mirrored right row.</summary>
        void PlaceAnimal(HeroLayeredSet.HeadAnchor h, string anim, int row, int frame, int dir8, bool mirror, Color tint, int orderBase, float breathY)
        {
            if (!set.HasAnimal) return;
            if (ears == null) { ears = Child(root, "L_AnimalEars", HairZ * 0.25f, false); tail = Child(root, "L_AnimalTail", 0f, false); }
            Vector2 hip;
            PlacePart(ears, set.Ears, h != null, h != null ? new Vector2(h.x, h.y) : Vector2.zero, dir8, mirror, tint, orderBase, breathY, 0f);
            bool hasHip = set.Hip(anim, row, frame, out hip);
            HeroLayeredSet.AnimalPart t = set.Tail;
            float sway = t != null && t.swayDeg > 0f ? t.swayDeg * Mathf.Sin(Time.time * 2f * Mathf.PI / Mathf.Max(0.1f, t.swayPeriod)) : 0f;
            PlacePart(tail, t, hasHip, hip, dir8, mirror, tint, orderBase, breathY, sway);
        }

        void PlacePart(SpriteRenderer r, HeroLayeredSet.AnimalPart part, bool hasAnchor, Vector2 anchor, int dir8, bool mirror, Color tint, int orderBase, float breathY, float swayDeg)
        {
            bool flip;
            HeroLayeredSet.AnimalCell c = hasAnchor ? set.AnimalCellFor(part, dir8, out flip) : null;
            Sprite s = c != null ? set.AnimalSprite(part, c) : null;
            if (s == null) { r.sprite = null; return; }
            flip = dir8 >= 5 && c.dir != dir8; // a left dir drawing the right cell mirrored
            int order = c.order == "front" ? Ord.HeadTop : c.order == "behindBody" ? Ord.Behind : c.order == "frontBody" ? Ord.WingsFront : Ord.OverHand; // behindHair: above the body / fist, under the head (HeadA)
            Draw(r, s, flip, tint, orderBase + order);
            // the anchor is in the painted row's space: a mirrored body row (5-row set) mirrors anchor + offset together in Local; an
            // 8-row set drawing a right cell on a left dir mirrors only the offset
            float ox = !mirror && flip ? -c.ox : c.ox;
            Vector2 p = Local(anchor.x + ox, anchor.y + c.oy, mirror);
            r.transform.localPosition = new Vector3(p.x, p.y * breathY, r.transform.localPosition.z);
            r.transform.localRotation = Quaternion.Euler(0f, 0f, flip ? -swayDeg : swayDeg);
            r.transform.localScale = Vector3.one;
        }
    }
}
