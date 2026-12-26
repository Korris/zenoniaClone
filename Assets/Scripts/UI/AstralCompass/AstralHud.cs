using System;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Astral Compass HUD (23/12/2026, ChatGPT design docs/reference/ui/hud-redesign-261223/, plan plans/261223-1000-astral-compass-hud):
    /// the switch, the shared geometry (canvas units, 640 high, mockup 1672x941 ~ 0.68 unit per px) and the small builders every piece uses.
    /// The HUD runs inside the RO Soft HUD classes (RoHud.Active): On just changes their skin + layout. `--hud-style ro` keeps the old
    /// RO Soft look; the kit missing (AstralCompassArt.Ready false) also keeps it. Art: only painted kit pieces through AstralHudArt.
    /// </summary>
    public static class AstralHud
    {
        static int state; // 0 = not decided yet, 1 = on, 2 = off

        public static bool On
        {
            get { if (state == 0) state = Decide(); return state == 1; }
        }

        static int Decide()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++)
                if (a[i] == "--hud-style" && a[i + 1].ToLowerInvariant() == "ro") return 2;
            return AstralCompassArt.Ready ? 1 : 2;
        }

        // ---- shared geometry ----
        public const float Margin = 6f;
        /// <summary>Minimap box (the compass ring art fits it by width); top below the currency row; the visible round hole is MapHole of it.</summary>
        public const float MapBox = 160f, MapTop = 46f, MapHole = 0.64f, MapMaskFrac = 0.68f;
        /// <summary>Plaque (region name) centre below the box top, and the Wanted card top (under the plaque + ping line).</summary>
        public const float PlaqueY = 146f, PlaqueH = 30f, WantedTop = MapTop + 182f;
        /// <summary>Status block: right edge of the plate from the safe area's left, height of the block incl. the buff icon row.</summary>
        public const float StatusRight = Margin + 360f, StatusHeight = 140f;

        // Explorer's Chronicle kit: the plates are cream paper, so words ON them are dark brown (#563522) and outlines warm brown, not navy.
        public static readonly Color Ink = AstralHudArt.Explorer ? RoSoftTheme.Hex("#563522") : RoSoftTheme.Hex("#1E3562");
        /// <summary>Captions printed on a plate (HP / MP / EXP, Lv, currency amounts, the journal label).</summary>
        public static readonly Color Cream = AstralHudArt.Explorer ? RoSoftTheme.Hex("#563522") : RoSoftTheme.Hex("#FFF1CF");
        public static readonly Color OutlineInk = AstralHudArt.Explorer ? new Color(0.24f, 0.13f, 0.08f, 0.95f) : new Color(0.07f, 0.1f, 0.24f, 0.95f);
        /// <summary>Words on a plate that used to be white on navy: brown on cream in the explorer kit (no outline needed, see PlateOutline).</summary>
        public static readonly Color PlateText = AstralHudArt.Explorer ? RoSoftTheme.Hex("#563522") : Color.white;
        public static readonly bool PlateOutline = !AstralHudArt.Explorer;

        public static float Aspect(string id)
        {
            Sprite s = AstralCompassArt.Get(id);
            return s == null ? 1f : s.rect.width / s.rect.height;
        }

        /// <summary>A plain piece (preserveAspect) in a box of (w, h) centred at (x, y) from `corner` of `parent`.</summary>
        public static Image Put(RectTransform parent, string name, string id, Vector2 corner, float x, float y, float w, float h, bool raycast = false)
        {
            RectTransform rt = RoHud.Box(parent, name, corner, x, y, w, h);
            Image i = rt.gameObject.AddComponent<Image>();
            i.sprite = AstralCompassArt.Get(id);
            i.preserveAspect = true;
            i.raycastTarget = raycast;
            i.enabled = i.sprite != null;
            return i;
        }

        /// <summary>A piece filling `parent` (preserveAspect, so it stays whole whatever the box).</summary>
        public static Image Fill(RectTransform parent, string name, string id, float inset = 0f)
        {
            Image i = UiKit.Fill(parent, name, inset).gameObject.AddComponent<Image>();
            i.sprite = AstralCompassArt.Get(id);
            i.preserveAspect = true;
            i.raycastTarget = false;
            i.enabled = i.sprite != null;
            return i;
        }

        /// <summary>
        /// 9-slice skin on `rt`: the border is `frac` of the piece's short side (art px) and is drawn `corner` canvas units wide, so the
        /// rounded ends / ornaments keep their shape at any box size (a capsule: frac 0.45, corner = half the height).
        /// </summary>
        public static Image Slice(RectTransform rt, string id, float frac, float corner, bool raycast = false)
        {
            Image i = rt.GetComponent<Image>();
            if (i == null) i = rt.gameObject.AddComponent<Image>();
            Sprite s = AstralCompassArt.Sliced(id, frac);
            i.sprite = s;
            i.raycastTarget = raycast;
            i.enabled = s != null;
            if (s != null)
            {
                i.type = Image.Type.Sliced;
                i.pixelsPerUnitMultiplier = Mathf.Max(0.01f, s.border.x / Mathf.Max(1f, corner));
            }
            return i;
        }

        /// <summary>HUD text: Nunito (ExtraBold when `heavy`), `color` with a dark navy outline so it reads on bars, plates and the world.</summary>
        public static Text Txt(RectTransform rt, string text, int size, Color color, TextAnchor align, bool heavy = true, bool outline = true)
        {
            Text t = RoHud.Label(rt, text, size, color, align, true, false);
            if (heavy) RoHud.Heavy(t, 0.5f);
            if (outline)
            {
                Outline o = t.gameObject.AddComponent<Outline>();
                o.effectColor = OutlineInk;
                o.effectDistance = new Vector2(0.9f, -0.9f);
            }
            return t;
        }

        /// <summary>PC key cap ("Q", "B"): the cream rounded square with the key's name in navy, centred at (x, y) from `corner`. Nothing on mobile.</summary>
        public static void KeyCap(Transform parent, Vector2 corner, float x, float y, string key, float size = 20f)
        {
            if (!RoHud.Pc || string.IsNullOrEmpty(key)) return;
            Image cap = Put((RectTransform)parent, "Key", AstralHudArt.KeyCap, corner, x, y, size, size);
            Txt(UiKit.Fill(cap.transform, "Label"), key, key.Length > 1 ? 9 : 12, Ink, TextAnchor.MiddleCenter, true, false);
        }

        /// <summary>
        /// PC bottom row for a safe area `safeW` wide (mockup 1672x941): the centre cluster (potions, Star Journal, AUTO: 252 left of the
        /// centre, 190 right) and the skill block (276 from the right edge) scale together by `scale` so they never meet, and the chat bar
        /// (left) takes what is left of the centre cluster. Returns the chat bar width.
        /// </summary>
        public static float PcRow(float safeW, out float scale)
        {
            scale = Mathf.Clamp((safeW * 0.5f - 12f) / 466f, 0.7f, 1f);
            float room = safeW * 0.5f - 252f * scale - 12f - Margin - 48f;
            return Mathf.Clamp(room, 110f, 250f);
        }
    }
}
