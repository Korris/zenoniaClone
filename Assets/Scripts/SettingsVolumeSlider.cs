using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Volume slider of the Settings window (music, sound effects): grey track, mint fill up to the knob, round knob, and the level in % on the right.
    /// Art: ChatGPT sheet Assets/ArtLibrary/ui/settings-slider/src (Tools/ui-ro-soft-sheets/settings-slider.json) cut to Resources/Sprites/ui/settings/
    /// settings-slider-{track,fill,knob}; track and fill are 9-slice pills (border = half the art height, so both ends stay round at any width).
    /// Input through the EventSystem, so mouse and touch behave the same: press anywhere on the row's control area jumps the knob there (tap to set),
    /// drag moves it; `changed` fires on every move (live preview), `released` once on release (save, sample sound).
    /// </summary>
    public sealed class SettingsVolumeSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public const float TrackW = 172f, TrackH = 16f, KnobSize = 30f, ValueW = 46f, ValueGap = 8f;
        /// <summary>Whole control: knob overhang on both ends + track + gap + "100%" label.</summary>
        public const float Width = (KnobSize - TrackH) + TrackW + ValueGap + ValueW;
        static readonly Color ValueColor = Color.white; // the RO restyle recolours row text like the captions

        RectTransform track, fill, knob;
        Image fillImg;
        Text valueText;
        Action<float> changed;
        Action released;
        float value;

        /// <summary>Builds the slider inside `row` at (x, y) (top-left, row units); the control is Width x rowH.</summary>
        public static SettingsVolumeSlider Create(RectTransform row, float x, float rowH, Action<float> changed, Action released)
        {
            RectTransform area = UiKit.Rect(row, "Slider", x, 0f, Width, rowH);
            Image hit = area.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f); // invisible, but catches the press for the whole control height (easy to grab on touch)
            hit.raycastTarget = true;
            var s = area.gameObject.AddComponent<SettingsVolumeSlider>();
            s.changed = changed;
            s.released = released;
            float pad = (KnobSize - TrackH) * 0.5f, ty = (rowH - TrackH) * 0.5f;
            s.track = UiKit.Rect(area, "Track", pad, ty, TrackW, TrackH);
            Pill(s.track, "settings-slider-track");
            s.fill = UiKit.Rect(area, "Fill", pad, ty, TrackH, TrackH);
            s.fillImg = Pill(s.fill, "settings-slider-fill");
            s.knob = UiKit.Rect(area, "Knob", 0f, (rowH - KnobSize) * 0.5f, KnobSize, KnobSize);
            Image k = s.knob.gameObject.AddComponent<Image>();
            k.sprite = Art("settings-slider-knob", 0f);
            k.preserveAspect = true;
            k.raycastTarget = false;
            s.valueText = UiKit.Label(area, "Value", Width - ValueW, 0f, ValueW, rowH, "", 16, ValueColor, TextAnchor.MiddleRight, true);
            return s;
        }

        static Image Pill(RectTransform rt, string name)
        {
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = Art(name, 0.5f);
            img.raycastTarget = false;
            if (img.sprite != null) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = img.sprite.rect.height / TrackH; } // whole art height = pill height: round ends
            return img;
        }

        /// <summary>Resources/Sprites/ui/settings/{name}; `borderOfHeight` &gt; 0 makes a horizontal 9-slice with left / right borders of that share of the height.</summary>
        static Sprite Art(string name, float borderOfHeight)
        {
            var tex = Resources.Load<Texture2D>("Sprites/ui/settings/" + name);
            if (tex == null) { Debug.LogWarning("[ZenoniaProto] Missing Resources/Sprites/ui/settings/" + name); return null; }
            float b = tex.height * borderOfHeight;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, 0f, b, 0f));
        }

        /// <summary>Shows a level 0..1 without reporting it (the window reads AudioPrefs on open).</summary>
        public void Set(float v)
        {
            value = Mathf.Clamp01(v);
            float x0 = track.anchoredPosition.x, travel = TrackW - TrackH, cx = x0 + TrackH * 0.5f + value * travel; // knob centre runs between the two round ends
            knob.anchoredPosition = new Vector2(cx - KnobSize * 0.5f, knob.anchoredPosition.y);
            fill.sizeDelta = new Vector2(cx - x0 + TrackH * 0.5f, TrackH); // fill ends under the knob, never shorter than one round end
            fillImg.enabled = value > 0f;
            valueText.text = Mathf.RoundToInt(value * 100f) + "%";
        }

        void Move(PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out local)) return;
            float fromLeft = local.x - track.rect.xMin - TrackH * 0.5f; // track pivot is top-left: rect.xMin = 0
            float v = Mathf.Clamp01(fromLeft / (TrackW - TrackH));
            if (v < 0.02f) v = 0f; // easy to reach "off"
            if (Mathf.Approximately(v, value)) return;
            Set(v);
            if (changed != null) changed(value);
        }

        public void OnPointerDown(PointerEventData e) { Move(e); }
        public void OnDrag(PointerEventData e) { Move(e); }
        public void OnPointerUp(PointerEventData e) { if (released != null) released(); }
    }
}
