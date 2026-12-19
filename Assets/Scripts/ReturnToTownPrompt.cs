using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// "Return to town" button for the LOCAL dead hero (19/12/2026: a dead player no longer respawns by itself). Shown a moment after the fall, a little below the
    /// middle of the screen, with the same painted gold button + mint RO Soft skin as the Talk prompt (UiWinKit.ArtButton "btn-gold", RoSoftSkin.Light). R does the
    /// same (GameKey.Enhance, which is also the debug look key while alive; HeroController.HandleGearKeys skips it while dead). Offline the hero respawns
    /// at once (-10 % EXP, full HP / MP); online the request goes to the server (NetOp.Revive) and the button hides until the answer comes.
    /// An ally's Divine Ascension standing the hero up hides it as well (CanReturnToTown turns false).
    /// Layout (canvas units, 960 x 640 reference): caption 26 high, 8 gap, button 220 x 48, text centred both ways.
    /// </summary>
    public sealed class ReturnToTownPrompt : MonoBehaviour
    {
        const float ButtonW = 220f, ButtonH = 48f, CaptionH = 26f, Gap = 8f, Lift = -70f; // Lift: centre of the pair below the screen middle
        const float RepeatGuardSeconds = 1.2f;
        static readonly Color CaptionColor = new Color(1f, 0.82f, 0.7f), DarkText = new Color(0.25f, 0.12f, 0.02f);

        GameObject box;
        float hiddenUntil;

        public static void Create(Transform canvas)
        {
            var go = new GameObject("ReturnToTownPrompt");
            go.transform.SetParent(canvas, false);
            go.AddComponent<ReturnToTownPrompt>().Build(canvas);
        }

        void Build(Transform canvas)
        {
            RectTransform pair = UiWinKit.Anchored(canvas, "DeathPrompt", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, Lift, ButtonW, CaptionH + Gap + ButtonH);
            UiKit.Label(pair, "Caption", 0f, 0f, ButtonW, CaptionH, "You have fallen", 20, CaptionColor, TextAnchor.MiddleCenter, true);
            string text = Application.isMobilePlatform ? "Return to town" : "Return to town  [R]";
            UiWinKit.ArtButton(pair, "ReturnToTown", "btn-gold", 0f, CaptionH + Gap, ButtonW, ButtonH, text, 20, DarkText, Return);
            RoSoftSkin.Light(pair);
            box = pair.gameObject;
            box.SetActive(false);
        }

        void Update()
        {
            HeroController h = LocalPlayer.Hero;
            bool show = h != null && h.CanReturnToTown && Time.unscaledTime >= hiddenUntil && !HeroChangeScreen.IsOpen;
            if (box.activeSelf != show) box.SetActive(show);
            if (show && InputAdapter.Pressed(GameKey.Enhance)) Return();
        }

        void Return()
        {
            HeroController h = LocalPlayer.Hero;
            if (h == null || !h.RequestReturnToTown()) return;
            hiddenUntil = Time.unscaledTime + RepeatGuardSeconds; // online: the server's answer needs a round trip, do not send twice
            box.SetActive(false);
        }
    }
}
