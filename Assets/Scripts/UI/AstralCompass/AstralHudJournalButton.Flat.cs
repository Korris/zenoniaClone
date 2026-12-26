using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Flat PC kit look of the Star Journal launcher (mockup bottom right): the whole painted plate e09-19 (diamond ends + teal bookmark, 184 x 43
    /// at its own aspect), "B" key cap + "Star Journal" in its body, the closed book (existing e02-22) sticking out of the top-right with the red
    /// badge dot. Same Open / Tick logic as the other look. `x`, `y` = the plate's centre from `corner` of `parent`.
    /// </summary>
    public sealed partial class AstralHudJournalButton
    {
        const float FlatW = 184f, FlatH = 43f;

        public AstralHudJournalButton(RectTransform parent, Vector2 corner, float x, float y)
        {
            Root = RoHud.Box(parent, "StarJournalButton", corner, x, y, FlatW, FlatH);
            TouchControls.Img(Root, null, Color.clear, true); // one touch target over plate + book
            AstralHud.Fill(Root, "Plate", AstralHudArt.FlatJournalPlate);
            float bodyY = FlatH * 0.5f - FlatH * 0.373f; // the plate body is the upper ~75 % of the art (the bookmark hangs under it)
            AstralHud.Txt(RoHud.Box(Root, "Label", RoHud.Mid, 2f, bodyY, 112f, 20f), "Star Journal", 16, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            AstralHudFlat.KeyCap(Root, RoHud.Mid, -62f, bodyY, InputAdapter.KeyLabel(GameKey.Inventory), 18f);
            AstralHud.Put(Root, "Book", AstralHudArt.JournalBook, RoHud.Mid, 76f, FlatH * 0.5f + 12f, 46f, 43f, true); // first capture: at +36.7 the book covered "Journal" -> out on the right cap, poking above
            Image d = AstralHud.Put(Root, "Dot", AstralHudArt.DotRed, RoHud.Mid, 60.5f, FlatH * 0.5f + 25.8f, 16f, 16f);
            dot = d.gameObject;
            dot.SetActive(false);
            PaperHudPress.Tap(Root.gameObject, Open);
            NameTags.Occlude(Root);
        }
    }
}
