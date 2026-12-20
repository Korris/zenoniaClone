using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Astral Kin animal parts of a layered set (TEST 14/12/2026, Warrior Fox idle-down, ChatGPT plan "phương án B": one body per class,
    /// ears + tail as their own layers). class.json "animal": { "ears": part, "tail": part }, each part = a small cropped atlas + per Dir8
    /// cells (rect in the atlas, pivot, where the pivot sits relative to its anchor, layer order). Ears ride the frame's head anchor, the tail a
    /// per-frame HIP anchor (body.json "hip", same fields as "head"); a frame with no hip anchor takes the head anchor + the idle hip offset
    /// of that dir. body.json "fallbackSheets": anims (and their collar / hand / mask) missing from "sheets" load from that folder, so a test
    /// skin can repaint one anim and borrow the rest. Built by Tools/build-astral-kin-fox-test-skin.py. Sets without "animal" are unchanged.
    /// </summary>
    public sealed partial class HeroLayeredSet
    {
        /// <summary>One Dir8 cell of an animal part. rect x, y, w, h: atlas px (y down); px, py: pivot inside the rect (tail root / ear base);
        /// ox, oy: cell px from the anchor to the pivot (y down); order: "behindHair" | "front" | "behindBody".</summary>
        [Serializable] public class AnimalCell { public int dir; public float x, y, w, h, px, py, ox, oy; public string order; }
        [Serializable] public class AnimalPart { public string sheet; public float swayDeg, swayPeriod = 2.4f; public AnimalCell[] cells; }
        [Serializable] class AnimalFile { public AnimalPart ears, tail; }
        [Serializable] class AnimalClass { public AnimalFile animal; }

        string fallbackSheets;
        readonly Dictionary<string, HeadAnchor> hips = new Dictionary<string, HeadAnchor>();
        readonly Dictionary<string, Sprite> animalSprites = new Dictionary<string, Sprite>();
        AnimalFile animal;

        /// <summary>True when the set has ears or a tail (class.json "animal").</summary>
        public bool HasAnimal { get { return animal != null && (animal.ears != null || animal.tail != null); } }
        public AnimalPart Ears { get { return animal != null ? animal.ears : null; } }
        public AnimalPart Tail { get { return animal != null ? animal.tail : null; } }

        void ReadAnimal(string classText, HeadAnchor[] hip)
        {
            if (hip != null) foreach (HeadAnchor h in hip) hips[Key(h.anim, h.dir, h.f)] = h;
            if (classText.IndexOf("\"animal\"", StringComparison.Ordinal) < 0) return; // every other set: nothing to parse
            AnimalClass a = JsonUtility.FromJson<AnimalClass>(classText);
            animal = a != null ? a.animal : null;
        }

        /// <summary>Folder of an anim's body sheet: the set's own "sheets" when it has that anim there, else "fallbackSheets" (when set).</summary>
        string SheetDir(string anim)
        {
            if (string.IsNullOrEmpty(fallbackSheets) || SpriteSheet.TryLoad(sheets + anim) != null) return sheets;
            return fallbackSheets;
        }

        /// <summary>Hip anchor (x, y cell px) of a frame: its own, else head anchor + (idle hip - idle head) of the same painted row; false = none.</summary>
        public bool Hip(string anim, int row, int f, out Vector2 hip)
        {
            HeadAnchor h;
            if (hips.TryGetValue(Key(anim, row, f), out h)) { hip = new Vector2(h.x, h.y); return true; }
            HeadAnchor ih, head = Head(anim, row, f), idleHead = Head("idle", row, 0);
            if (head != null && idleHead != null && hips.TryGetValue(Key("idle", row, 0), out ih))
            {
                hip = new Vector2(head.x + ih.x - idleHead.x, head.y + ih.y - idleHead.y);
                return true;
            }
            hip = Vector2.zero;
            return false;
        }

        /// <summary>The part's cell for Dir8 `dir8`, or its mirror (left dirs reuse the right cell flipped), or null.</summary>
        public AnimalCell AnimalCellFor(AnimalPart part, int dir8, out bool flip)
        {
            flip = false;
            if (part == null || part.cells == null) return null;
            foreach (AnimalCell c in part.cells) if (c.dir == dir8) return c;
            int m = (8 - dir8) % 8; // 5 <-> 3, 6 <-> 2, 7 <-> 1
            foreach (AnimalCell c in part.cells) if (c.dir == m && m != dir8) { flip = true; return c; }
            return null;
        }

        /// <summary>Sprite of one animal cell, pivot on its root (cached).</summary>
        public Sprite AnimalSprite(AnimalPart part, AnimalCell c)
        {
            string key = part.sheet + "|" + c.dir;
            Sprite s;
            if (animalSprites.TryGetValue(key, out s)) return s;
            Texture2D t = SpriteSheet.TryLoad(part.sheet);
            s = null;
            if (t != null && c.w > 0f && c.h > 0f && c.x + c.w <= t.width && c.y + c.h <= t.height)
                s = Sprite.Create(t, new Rect(c.x, t.height - c.y - c.h, c.w, c.h), new Vector2(c.px / c.w, 1f - c.py / c.h), Ppu);
            animalSprites[key] = s;
            return s;
        }
    }
}
