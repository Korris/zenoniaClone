using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// "Try Mount" (Star Gem phase 03 mockup 2, sky-blue button next to Purchase): plays the selected mount's real run cycle (its in-game sheet, right-facing row,
    /// whole cells: back + front part) on the plaza stage instead of the still portrait. It never buys or unlocks anything; tap again (or pick another card) to stop.
    /// </summary>
    public sealed partial class MountShopWindow
    {
        const int RightRow = 3; // mount sheet rows: down, up, left, right
        const float PreviewFps = 10f;
        static readonly Dictionary<string, Sprite[]> RunCells = new Dictionary<string, Sprite[]>();

        Image tryBtn;
        Text tryCaption;
        MountDef trying;
        float tryClock;

        void BuildTryButton(Transform panel, float x, float y, float w, float h)
        {
            tryCaption = StarGemUi.LabelButton(panel, "TryMount", x, y, w, h, "btn-sky", "star-gem-play", "Try Mount", 19, Color.white, ToggleTry, out tryBtn);
            StarGemUi.ButtonRim(tryCaption, new Color(0.08f, 0.25f, 0.55f, 0.6f));
        }

        void ToggleTry()
        {
            MountDef m = selected;
            trying = trying == m ? null : m;
            tryClock = 0f;
            tryCaption.text = trying != null ? "Stop" : "Try Mount";
            if (trying == null) ShowStill(m);
        }

        /// <summary>The still portrait of `m`, unless its run preview is playing.</summary>
        void ShowStill(MountDef m)
        {
            if (trying != null && trying != m) { trying = null; tryCaption.text = "Try Mount"; }
            if (trying != null) return;
            stagePortrait.sprite = MountShopArt.Portrait(m);
            stagePortrait.enabled = stagePortrait.sprite != null;
        }

        void TickPreview()
        {
            if (trying == null) return;
            Sprite[] cells = Cells(trying);
            if (cells == null || cells.Length == 0) { trying = null; tryCaption.text = "Try Mount"; Toast("No run preview for " + selected.Name, false); return; }
            tryClock += Time.unscaledDeltaTime;
            stagePortrait.sprite = cells[(int)(tryClock * PreviewFps) % cells.Length];
            stagePortrait.enabled = true;
        }

        /// <summary>Whole cells of the right-facing run row of `m` (MountSet splits each cell into back / front parts around the rider; the preview has no rider).</summary>
        static Sprite[] Cells(MountDef m)
        {
            Sprite[] cells;
            if (RunCells.TryGetValue(m.Id, out cells)) return cells;
            MountSet set = MountSet.For(m);
            var list = new List<Sprite>();
            for (int k = 0; set != null && k < set.Frames(RightRow); k++)
            {
                Sprite back = set.Back[RightRow][k], front = set.Front[RightRow][k], any = front != null ? front : back;
                if (any == null) continue;
                float c = any.rect.width, y0 = front != null ? front.rect.y : back.rect.yMax - c;
                list.Add(Sprite.Create(any.texture, new Rect(any.rect.x, y0, c, c), new Vector2(0.5f, 0f), 100f, 0, SpriteMeshType.FullRect));
            }
            RunCells[m.Id] = cells = list.ToArray();
            return cells;
        }

        internal static void TestTry() { if (IsOpen) instance.ToggleTry(); }
    }
}
