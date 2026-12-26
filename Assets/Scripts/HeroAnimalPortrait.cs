using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Hero portraits (HUD status, party rows, status badge, bag): the head of the class's Astral Kin animal, a square cut from the top of
    /// its still Sprites/astral-kin/&lt;figure&gt;.png (AstralKinDemo.FigureFor). Replaces the human face / hairstyle portraits removed on
    /// 22/12/2026. Sprites are cached per class.
    /// </summary>
    public sealed class HeroAnimalPortrait
    {
        static readonly Dictionary<HeroClass, Sprite> heads = new Dictionary<HeroClass, Sprite>();
        static readonly Dictionary<HeroClass, Sprite> wholes = new Dictionary<HeroClass, Sprite>();

        /// <summary>Head square of the class's animal (top of the still, centred on its opaque columns), or null without art.</summary>
        public static Sprite HeadOf(HeroClassDef cls)
        {
            if (cls == null) return null;
            Sprite s;
            if (heads.TryGetValue(cls.Id, out s)) return s;
            string fig = AstralKinDemo.FigureFor(cls);
            Texture2D t = Resources.Load<Texture2D>("Sprites/astral-kin/" + fig);
            if (t != null)
            {
                Rect still = AstralKinDemo.StillRect(fig, t, out _, out _); // cleric-deer: its idle-down cell, not the whole pose sheet
                float side = Mathf.Min(still.width, still.height * 0.55f);
                float x = Mathf.Clamp(OpaqueCentreX(t, still) - side * 0.5f, still.x, still.xMax - side);
                s = Sprite.Create(t, new Rect(x, still.yMax - side, side, side), new Vector2(0.5f, 0.5f), 100f);
            }
            heads[cls.Id] = s;
            return s;
        }

        /// <summary>The whole still of the class's animal (feet at the bottom centre), or null without art.</summary>
        public static Sprite WholeOf(HeroClassDef cls)
        {
            if (cls == null) return null;
            Sprite s;
            if (wholes.TryGetValue(cls.Id, out s)) return s;
            string fig = AstralKinDemo.FigureFor(cls);
            Texture2D t = Resources.Load<Texture2D>("Sprites/astral-kin/" + fig);
            if (t != null)
            {
                Rect r = AstralKinDemo.StillRect(fig, t, out Vector2 pivot, out float px);
                s = Sprite.Create(t, r, pivot, 100f / px);
            }
            else s = null;
            wholes[cls.Id] = s;
            return s;
        }

        /// <summary>Centre x of the opaque pixels in the top half (the head), the middle when the texture is not readable.</summary>
        static float OpaqueCentreX(Texture2D t, Rect r)
        {
            float mid = r.x + r.width * 0.5f;
            if (!t.isReadable) return mid;
            Color32[] px = t.GetPixels32();
            int x0 = (int)r.x, x1 = (int)r.xMax, y0 = (int)(r.y + r.height / 2), y1 = (int)r.yMax;
            int minX = x1, maxX = -1;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    if (px[y * t.width + x].a > 20) { if (x < minX) minX = x; if (x > maxX) maxX = x; }
            return maxX >= minX ? (minX + maxX) * 0.5f : mid;
        }

        readonly Image face;
        HeroClass? shown;

        public HeroAnimalPortrait(Image face) { this.face = face; }

        /// <summary>The hero's class animal (null = nothing changes).</summary>
        public void Show(HeroController hero) { if (hero != null) ShowPainted(hero.Class); }

        /// <summary>The class's animal head.</summary>
        public void ShowPainted(HeroClassDef cls)
        {
            if (cls == null || shown == cls.Id) return;
            shown = cls.Id;
            face.sprite = HeadOf(cls);
            face.preserveAspect = true;
            face.enabled = face.sprite != null;
        }

        /// <summary>Tint of the whole portrait (grey for a dead teammate).</summary>
        public void SetTint(Color c) { if (face.color != c) face.color = c; }
    }
}
