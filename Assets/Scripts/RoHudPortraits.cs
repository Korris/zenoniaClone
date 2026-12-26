using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Net;

namespace ZenoniaProto
{
    /// <summary>
    /// Round portrait frames of the RO Soft HUD (RoHudStatus, RoHudParty). The live layered-human bust that was filmed here is gone with the
    /// human heroes (22/12/2026): every portrait is the class's Astral Kin animal head (HeroAnimalPortrait) inside the round mask; the
    /// RawImage slot stays for the callers but never shows (Show returns false, so they draw the painted animal head).
    /// </summary>
    public static class RoHudPortraits
    {
        public const int Slots = 1 + PartyBook.MaxMembers - 1;

        /// <summary>Capture runs (--portrait-crop): no live bust any more, kept so old capture flags still parse.</summary>
        public static void SetCrop(float shoulders, float top, float highest) { }

        /// <summary>
        /// The round inside of a portrait ring: the ChatGPT disc hud-portrait-mask as the clipping Mask, filling `box` exactly like the ring
        /// art does, with an opaque soft sky gradient behind the hero (RoundBackdrop). Children added to the returned rect are clipped to the circle.
        /// </summary>
        public static RectTransform Frame(RectTransform box, bool astral = false)
        {
            RectTransform m = UiKit.Fill(box, "Mask");
            Image mask;
            if (astral) // the Astral kit's plain navy disc over the box (the ring above it hides the rim)
            {
                mask = m.gameObject.AddComponent<Image>();
                mask.sprite = AstralCompassArt.Get(AstralHudArt.PortraitDisc);
                mask.enabled = mask.sprite != null;
                mask.raycastTarget = false;
            }
            else mask = RoHud.Art(m, "hud-portrait-mask");
            mask.color = Color.white;
            m.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            RawImage back = UiKit.Fill(m, "Backdrop").gameObject.AddComponent<RawImage>();
            back.texture = RoundBackdrop.Texture;
            back.raycastTarget = false;
            return m;
        }

        /// <summary>A (never shown) RawImage slot for a portrait, filling `parent` (the mask).</summary>
        public static RawImage Make(RectTransform parent, int slot)
        {
            RawImage raw = UiKit.Fill(parent, "Live").gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.enabled = false;
            return raw;
        }

        /// <summary>No live bust: always false, the caller shows the painted animal head.</summary>
        public static bool Show(RawImage raw, int slot, HeroController hero) { raw.enabled = false; return false; }

        /// <summary>No portrait shows (HUD hidden): nothing to stop.</summary>
        public static void Idle() { }
    }
}
