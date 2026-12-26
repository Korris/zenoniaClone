using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Mounts in the Celestial Music Box (ChatGPT mockup docs/reference/ui/hud-redesign-261223/musicbox/page-05-mounts-mockup-chatgpt.png). Left tray "Mount": the picked mount on the zodiac ring
    /// (arrows step through the seven), name, element / tier, the Move Speed ribbon, its aura card and Equip / Buy. Right tray "Mount Collection": owned count, the seven mounts as tiles (picture,
    /// name, Equipped / Owned / price), the key hints and Ride / Dismount. Same fields and actions as the other styles (ownership is account data; MountPick / MountBuy through PetActions.Send;
    /// Star Gem purchases through StarGemConfirmDialog). The mockup's mount stats, mount equipment, filters, pager, stars and Upgrade have no data in the game and are left out.
    /// </summary>
    public sealed partial class StarJournalMountSpread
    {
        Text countText;

        void BuildMusic(RectTransform left, RectTransform right)
        {
            // ---- left tray ----
            Heading(left, "Mount");
            Pic(left, "Zodiac", 292f, 236f, 176f, 176f, "zodiac-character").color = new Color(1f, 0.9f, 0.6f, 0.7f);
            portrait = Pic(left, "Portrait", 296f, 254f, 168f, 124f, null);
            U.Clickable(Pic(left, "Prev", 280f, 298f, 16f, 26f, "arrow-left"), () => Step(-1));
            U.Clickable(Pic(left, "Next", 464f, 298f, 16f, 26f, "arrow-right"), () => Step(1));
            // the picked mount's name + element line sit under the ring (the mockup puts them at the right; the ring is wider here)
            Image plate = Slice(left, "NamePlate", 322f, 390f, 260f, 24f, "e01-20", 0.45f);
            name = Label(plate, "", 13.5f, false);
            U.Fit(name, Mathf.RoundToInt(9f / S), Mathf.RoundToInt(13.5f / S));
            tag = Tx(left, "Tag", 322f, 416f, 260f, 14f, "", 11f, InkSoft, TextAnchor.MiddleCenter);
            U.Fit(tag, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11f / S));
            Image rib = Slice(left, "SpeedRibbon", 322f, 436f, 260f, 22f, "e01-19", 0.45f);
            speed = U.OnButton(rib.transform, "", Mathf.RoundToInt(12.5f / S));
            U.Fit(speed, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(12.5f / S));
            aura = Tx(left, "Aura", 300f, 462f, 320f, 32f, "", 11f, Ink, TextAnchor.UpperCenter);
            aura.horizontalOverflow = HorizontalWrapMode.Wrap;
            U.Fit(aura, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11f / S));
            Vector2 mb = Loc(left, 352f, 498f);
            mainBtn = new U.ArtButton(left, "Equip", mb.x, mb.y, 200f / S, 26f / S, "btn-primary", "btn-primary-disabled", "Equip", Mathf.RoundToInt(13f / S), MainAction);

            // ---- right tray ----
            Heading(right, "Mount Collection", 210f);
            Image count = Slice(right, "Count", 946f, 205f, 54f, 22f, "e01-17", 0.45f);
            countText = Label(count, "", 11.5f, false);
            const float tile = 76f, pitchX = 83f, pitchY = 82f, gx = 669.5f, gy = 240f;
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                Vector2 p = Loc(right, gx + (i % 4) * pitchX, gy + (i / 4) * pitchY);
                rows[i] = U.Img(right, "Row" + i, p.x, p.y, tile / S, tile / S, "slot-item", true);
                thumbs[i] = U.Img(rows[i].transform, "Thumb", 7f / S, 5f / S, 62f / S, 44f / S, null);
                thumbs[i].preserveAspect = true;
                rowName[i] = U.Txt(rows[i].transform, "Name", 2f / S, 50f / S, 72f / S, 12f / S, "", Mathf.RoundToInt(9.5f / S), U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Fit(rowName[i], Mathf.RoundToInt(6.5f / S), Mathf.RoundToInt(9.5f / S));
                rowTag[i] = U.Txt(rows[i].transform, "Tag", 2f / S, 62f / S, 72f / S, 11f / S, "", Mathf.RoundToInt(9f / S), U.TextSoft, TextAnchor.MiddleCenter, RoSoftTheme.Bold);
                U.Fit(rowTag[i], Mathf.RoundToInt(6.5f / S), Mathf.RoundToInt(9f / S));
                U.Clickable(rows[i], () => { selected = MountRules.All[index]; Refresh(); });
            }
            hint = Tx(right, "Hint", 668f, 410f, 328f, 40f, "", 10.5f, InkSoft, TextAnchor.UpperCenter);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            Vector2 rb = Loc(right, 732f, 498f);
            rideBtn = new U.ArtButton(right, "Ride", rb.x, rb.y, 200f / S, 26f / S, "btn-primary", "btn-primary-disabled", "Ride", Mathf.RoundToInt(13f / S), Ride);
        }

        /// <summary>The arrows next to the portrait: the previous / next mount.</summary>
        void Step(int by)
        {
            int n = MountRules.All.Length, at = selected != null ? MountRules.IndexOf(selected.Id) : 0;
            selected = MountRules.All[((at < 0 ? 0 : at) + by + n) % n];
            Refresh();
        }
    }
}
