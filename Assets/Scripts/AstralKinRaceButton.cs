using System;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ZenoniaProto
{
    /// <summary>
    /// TEST PATH (14/12/2026, user: "make a switch button"): with `--astral-hero`, a round HUD button cycles the hero's race
    /// lion -> rabbit -> fox in place (AstralKinDemo.SwitchRace: idle figure + walk head / tail layers swap at once). Art: the painted
    /// menu plate `hud-menu-plate` of the HUD menu row (RoHudMenu, same size 56 + 16 caption), the icon is the race's head layer (the
    /// approved idle head, Sprites/astral-kin/walk/heads/warrior-RACE-down), caption "Race", PC key cap "Y" (Y is free in InputAdapter).
    /// Place: top-left under the status plate (canvas units, 640 high), clear of the status ring, menu row, chat and hotbar.
    /// </summary>
    public sealed class AstralKinRaceButton : MonoBehaviour
    {
        const float Plate = RoHud.MenuPlate, CaptionH = 16f, Left = RoHud.Margin + 8f, Top = 150f;
        Image icon;
        Func<string> current;
        Action next;
        string shown;
        float switchAt = -1f; // capture flag `--astral-race-switch-at S`: press the button once S seconds after start (screenshot checks)

        public static AstralKinRaceButton Create(Transform host, Func<string> current, Action next)
        {
            Canvas canvas = UiKit.Canvas(host);
            PaperLayout layout = PaperLayout.CreateSafeArea(canvas.transform, "AstralKinRace");
            var b = layout.Root.gameObject.AddComponent<AstralKinRaceButton>();
            b.current = current; b.next = next;
            RectTransform cell = RoHud.Box(layout.Safe, "RaceButton", RoHud.TopLeft, Left + Plate * 0.5f, -(Top + (Plate + CaptionH) * 0.5f), RoHud.MenuPitch, Plate + CaptionH);
            RectTransform plate = RoHud.Box(cell, "Plate", new Vector2(0.5f, 1f), 0f, -Plate * 0.5f, Plate, Plate);
            Image bg = RoHud.Art(plate, "hud-menu-plate", true);
            b.icon = RoHud.Box(plate, "Icon", RoHud.Mid, 0f, 1f, Plate * 0.78f, Plate * 0.78f).gameObject.AddComponent<Image>();
            b.icon.preserveAspect = true;
            b.icon.raycastTarget = false;
            RoHud.Label(RoHud.Box(cell, "Caption", new Vector2(0.5f, 0f), 0f, CaptionH * 0.5f, RoHud.MenuPitch + 8f, CaptionH), "Race", 13, RoHud.Ink, TextAnchor.MiddleCenter, true, true, true);
            RoHud.KeyCap(plate, RoHud.TopLeft, 5f, -5f, "Y");
            Button btn = plate.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => b.next());
            NameTags.Occlude(cell);
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--astral-race-switch-at");
            float at;
            if (i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out at)) b.switchAt = at;
            b.Refresh();
            return b;
        }

        void Update()
        {
            if (Pressed()) next();
            if (switchAt >= 0f && Time.timeSinceLevelLoad >= switchAt) { switchAt = -1f; next(); }
            if (current() != shown) Refresh();
        }

        void Refresh()
        {
            shown = current();
            Texture2D t = Resources.Load<Texture2D>("Sprites/astral-kin/walk/heads/" + shown + "-down");
            icon.sprite = t != null ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f) : null;
            icon.enabled = icon.sprite != null;
        }

        static bool Pressed()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Y);
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && kb[Key.Y].wasPressedThisFrame;
#else
            return false;
#endif
        }
    }
}
