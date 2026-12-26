using System;
using UnityEngine;
using UnityEngine.UI;
using L = ZenoniaProto.StarJournalMusicLayout;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// The painted shell of the Celestial Music Box (e04 kit, layout in StarJournalMusicLayout), bottom to top: Inner (the two paper trays; the chapter pages host is added
    /// to it by StarJournal), the body case with its hollow window, the key bed, the lid, the two gears, the pin cylinder, the seven keys, the close X.
    /// Only pieces of the kit: nothing is drawn in code. Motion: a key tapped is drawn pressed (teal) and sunk, the old one pops up; every chapter change turns both gears
    /// one notch (eased) and nudges the cylinder a few units (StarJournalMusicTurn calls Kick).
    /// </summary>
    public sealed class StarJournalMusicBox
    {
        const float SinkSeconds = 0.07f, NotchDegrees = 38f, GearSeconds = 0.16f, NudgeUnits = 5f, NudgeSeconds = 0.18f;
        static readonly string[] Names = { "Profile", "Bag", "Skills", "Pets", "Mounts", "Quests", "Settings" };

        /// <summary>Frame-sized host scaled onto the hollow: paper trays + the chapter pages (content coordinates of the old two-page book).</summary>
        public readonly RectTransform Inner;
        readonly Image[] keys = new Image[7];
        readonly RectTransform[] keyRects = new RectTransform[7];
        readonly float[] sink = new float[7];
        readonly RectTransform gearLeft, gearRight, cylinder;
        int selected = -1;
        float gearAngle, gearFrom, gearTo, gearT = 1f, nudgeT = 1f, nudgeSign = 1f;

        public StarJournalMusicBox(RectTransform book, Action<JournalTab> onTap, Action onClose)
        {
            Inner = UiKit.Rect(book, "Inner", 0f, 0f, StarJournal.FrameW, StarJournal.FrameH);
            Inner.localScale = Vector3.one * L.Scale;
            Inner.anchoredPosition = new Vector2(L.InnerOrigin.x, -L.InnerOrigin.y);
            // e06-07 (Warm Ivory tray matching the frame, ChatGPT V4.2) has its scroll corners within ~38 % of its short side
            float trayFrac = AstralJournalArt.Cozy6 ? 0.38f : 0.2f, trayCorner = AstralJournalArt.Cozy6 ? 40f : L.TrayCornerUnits;
            StarJournal.SlicedPiece(Inner, "TrayLeft", L.TrayLeft, AstralJournalArt.Paper, trayFrac, trayCorner);
            StarJournal.SlicedPiece(Inner, "TrayRight", L.TrayRight, AstralJournalArt.Paper, trayFrac, trayCorner);

            Image bodyImg = Piece(book, "Body", L.Body, "e04-00");
            // 23/12/2026 user: "cái tờ giấy phải đè lên khung": the trays (and the pages on them) are drawn OVER the body, their bleed lying on the frame's inner rim
            if (AstralJournalArt.Cozy6) Inner.SetSiblingIndex(bodyImg.transform.GetSiblingIndex());
            StarJournal.SlicedPiece(book, "KeyBed", L.KeyBed, "e04-20", 0.49f, 71f * L.KeyBed.height / 145f);
            Piece(book, "Lid", L.Lid, "e04-01");
            if (AstralJournalArt.Cozy6) // white flowers with green leaves on the two top corners (mockup musicbox/cozy-stationery-bag-v3.png)
            {
                Rect fl = L.FlowerLeft, fr = L.FlowerRight;
                Piece(book, "FlowerLeft", fl, "e06-05");
                Piece(book, "FlowerRight", fr, "e06-06");
            }
            float gy = L.CylCenter.y;
            gearLeft = Centered(book, "GearLeft", L.BodyCx - L.GearDx, gy, L.GearSize, L.GearSize, "e04-03");
            gearRight = Centered(book, "GearRight", L.BodyCx + L.GearDx, gy, L.GearSize, L.GearSize, "e04-05");
            cylinder = Centered(book, "Cylinder", L.CylCenter.x, gy, L.CylW, L.CylH, "e04-02");

            for (int i = 0; i < keys.Length; i++)
            {
                int index = i;
                keys[i] = U.Img(book, "Key" + Names[i], L.KeyX(i), L.KeyY, L.KeyW, L.KeyH, "e04-" + (6 + i).ToString("00"), true);
                keyRects[i] = keys[i].rectTransform;
                Button b = keys[i].gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() =>
                {
                    if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                    onTap((JournalTab)index);
                });
            }
            Rect x = L.Close;
            U.Clickable(U.Img(book, "Close", x.x, x.y, x.width, x.height, AstralJournalArt.CloseButton, true), () => onClose(), true);
        }

        static Image Piece(Transform parent, string name, Rect r, string id)
        {
            Image img = U.Img(parent, name, r.x, r.y, r.width, r.height, id);
            img.preserveAspect = true;
            return img;
        }

        /// <summary>A piece placed by its centre (pivot in the middle so it can turn / slide).</summary>
        static RectTransform Centered(Transform parent, string name, float cx, float cy, float w, float h, string id)
        {
            Image img = U.Img(parent, name, 0f, 0f, w, h, id);
            RectTransform rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            return rt;
        }

        /// <summary>Marks chapter `t` as the open one: its key pressed (teal) and sunk, the others normal; `instant` skips the pop.</summary>
        public void Select(JournalTab t, bool instant)
        {
            selected = (int)t;
            for (int i = 0; i < keys.Length; i++)
            {
                bool on = i == selected;
                keys[i].sprite = AstralCompassArt.Get(on && i == 0 && AstralJournalArt.ProfileV43 ? "e07-09" // V4.3: sky-blue Profile key (the pink one clashed)
                    : "e04-" + ((on ? 13 : 6) + i).ToString("00"));
                if (instant) sink[i] = on ? L.KeySink : 0f;
            }
            PlaceKeys();
        }

        /// <summary>One chapter change: both gears turn one notch (opposite ways, eased) and the cylinder nudges.</summary>
        public void Kick()
        {
            gearFrom = gearAngle;
            gearTo = (gearT < 1f ? gearTo : gearAngle) + NotchDegrees;
            gearT = 0f;
            nudgeSign = -nudgeSign;
            nudgeT = 0f;
        }

        /// <summary>Unscaled time.</summary>
        public void Tick(float dt)
        {
            float step = L.KeySink * dt / SinkSeconds;
            for (int i = 0; i < sink.Length; i++) sink[i] = Mathf.MoveTowards(sink[i], i == selected ? L.KeySink : 0f, step);
            PlaceKeys();
            if (gearT < 1f)
            {
                gearT = Mathf.Min(1f, gearT + dt / GearSeconds);
                float e = 1f - Mathf.Pow(1f - gearT, 3f); // OutCubic
                gearAngle = Mathf.Lerp(gearFrom, gearTo, e);
                gearLeft.localRotation = Quaternion.Euler(0f, 0f, -gearAngle);
                gearRight.localRotation = Quaternion.Euler(0f, 0f, gearAngle);
            }
            if (nudgeT < 1f)
            {
                nudgeT = Mathf.Min(1f, nudgeT + dt / NudgeSeconds);
                cylinder.anchoredPosition = new Vector2(L.CylCenter.x + nudgeSign * NudgeUnits * Mathf.Sin(Mathf.PI * nudgeT), -L.CylCenter.y);
            }
        }

        void PlaceKeys()
        {
            for (int i = 0; i < keyRects.Length; i++) keyRects[i].anchoredPosition = new Vector2(L.KeyX(i), -(L.KeyY + sink[i]));
        }
    }
}
