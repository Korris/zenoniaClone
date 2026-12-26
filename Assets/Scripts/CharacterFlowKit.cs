#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// uGUI pieces shared by the character screens (Select Character beach journal CharacterListScreen.Beach*, the Create Character camp
    /// CharacterCampScreen*, the delete confirm): clickable graphics, tap areas, RO Soft kit pieces / text / buttons and the Enter key.
    /// </summary>
    public static class CharacterFlowKit
    {
        /// <summary>Button on any graphic: tint on hover / press / disabled, no keyboard navigation, and Space (attack) never re-presses it.</summary>
        public static Button Clickable(RectTransform rt, Graphic graphic, Action onClick)
        {
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = graphic;
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.75f);
            b.colors = cb;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() =>
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });
            return b;
        }

        /// <summary>Invisible tap area (a hero's column, a tile).</summary>
        public static Button HitArea(Transform parent, string name, float x, float y, float w, float h, Action onClick)
        {
            RectTransform rt = UiKit.Rect(parent, name, x, y, w, h);
            Image img = UiKit.Panel(rt, new Color(0f, 0f, 0f, 0f), true);
            Button b = Clickable(rt, img, onClick);
            b.transition = Selectable.Transition.None;
            return b;
        }

        // ---- RO Soft kit pieces (Sprites/ui/ro-soft, ChatGPT art; never shapes drawn in code) ----

        /// <summary>A 9-sliced RO Soft kit piece (panel, slot, button face ...) at its native corner size.</summary>
        public static Image RoPiece(Transform parent, string name, RoSoftSprites.Shape shape, float x, float y, float w, float h)
        {
            RectTransform rt = UiKit.Rect(parent, name, x, y, w, h);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = RoSoftSprites.Get(shape);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.raycastTarget = true; // a plate stops taps reaching what is behind it
            return img;
        }

        /// <summary>Text in the RO Soft font (Nunito Bold) with a light emboss instead of the dark drop shadow (it reads dirty on the light kit panels).</summary>
        public static Text RoText(Transform parent, string name, float x, float y, float w, float h, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            Text t = UiKit.Label(parent, name, x, y, w, h, text, size, color, align, false);
            if (RoSoftTheme.Bold != null) t.font = RoSoftTheme.Bold;
            Shadow sh = t.GetComponent<Shadow>();
            if (sh != null) sh.effectColor = new Color(1f, 1f, 1f, 0.45f);
            return t;
        }

        /// <summary>An RO Soft button (mint / sky / gold / ivory face or a tab) with a text label; white text on the coloured faces, ink on ivory and tabs.</summary>
        public static Button RoButton(Transform parent, string name, RoSoftSprites.Shape shape, float x, float y, float w, float h, string text, int size, Action onClick, out Text label)
        {
            Image face = RoPiece(parent, name, shape, x, y, w, h);
            Button b = Clickable(face.rectTransform, face, onClick);
            bool light = shape == RoSoftSprites.Shape.Row || shape == RoSoftSprites.Shape.TabOff || shape == RoSoftSprites.Shape.Cell;
            label = UiKit.Label(UiKit.Fill(face.rectTransform, "Label"), text, size, light ? RoSoftTheme.Ink : Color.white, TextAnchor.MiddleCenter, true);
            if (RoSoftTheme.Bold != null) label.font = RoSoftTheme.Bold;
            Shadow sh = label.GetComponent<Shadow>();
            if (sh != null) sh.effectColor = light ? new Color(1f, 1f, 1f, 0.45f) : new Color(0f, 0f, 0f, 0.35f);
            return b;
        }

        /// <summary>Enter / keypad Enter went down this frame (read like the hero head's H key: legacy input or the Input System).</summary>
        public static bool EnterPressed()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
#else
            return false;
#endif
        }
    }
}
