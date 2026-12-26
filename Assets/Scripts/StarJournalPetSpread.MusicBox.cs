using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Pets in the Celestial Music Box (ChatGPT mockup docs/reference/ui/hud-redesign-261223/musicbox/page-04-pets-mockup-chatgpt.png). Left tray "Pets": the picked pet big on the zodiac ring
    /// (arrows step through the species), name / rarity / level / stars, its passive + skill text, Level up and Star up (the real PetGrowth costs shown). Right tray "Pet Collection": the five team
    /// slots, the collection grid (owned lit, the team marked), how to get the picked pet, the Gacha ("Summon"), Cards and Pet Camp links and Set Active (= Set to team / Remove).
    /// Same fields and actions as the other styles (PetActions.Send: PetEquip / PetLevelUp / PetStarUp); the mockup's elements filter, pet stats, CP, bond, EXP bar, four pet skills and pager
    /// have no data in the game and are left out.
    /// </summary>
    public sealed partial class StarJournalPetSpread
    {
        Text countText, howText;

        void BuildMusic(RectTransform left, RectTransform right)
        {
            // ---- left tray ----
            Heading(left, "Pets");
            Pic(left, "Zodiac", 298f, 234f, 156f, 156f, "zodiac-character").color = new Color(1f, 0.9f, 0.6f, 0.75f);
            icon = Pic(left, "Pet", 311f, 250f, 130f, 130f, null);
            Image prev = Pic(left, "Prev", 284f, 298f, 16f, 26f, "arrow-left");
            Image next = Pic(left, "Next", 452f, 298f, 16f, 26f, "arrow-right");
            U.Clickable(prev, () => Step(-1));
            U.Clickable(next, () => Step(1));
            Image plate = Slice(left, "NamePlate", 472f, 238f, 144f, 24f, "e01-20", 0.45f);
            name = Label(plate, "", 13f, false);
            U.Fit(name, Mathf.RoundToInt(9f / S), Mathf.RoundToInt(13f / S));
            line = Tx(left, "Line", 472f, 266f, 144f, 16f, "", 11f, Ink, TextAnchor.MiddleLeft);
            U.Fit(line, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11f / S));
            passive = Tx(left, "Passive", 472f, 286f, 144f, 40f, "", 11.5f, Good, TextAnchor.UpperLeft);
            U.Fit(passive, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11.5f / S));
            Panel(left, "SkillCard", 294f, 394f, 332f, 66f);
            Ribbon(left, "SkillHeading", 362f, 385f, 196f, 18f, "Pet Skill", 12f);
            skill = Tx(left, "Skill", 306f, 406f, 308f, 52f, "", 11f, InkSoft, TextAnchor.UpperLeft);
            U.Fit(skill, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11f / S));
            levelCost = Tx(left, "LevelCost", 294f, 464f, 160f, 12f, "", 10f, InkSoft, TextAnchor.MiddleCenter);
            starCost = Tx(left, "StarCost", 466f, 464f, 160f, 12f, "", 10f, InkSoft, TextAnchor.MiddleCenter);
            U.Fit(levelCost, Mathf.RoundToInt(7f / S), Mathf.RoundToInt(10f / S));
            U.Fit(starCost, Mathf.RoundToInt(7f / S), Mathf.RoundToInt(10f / S));
            Vector2 lv = Loc(left, 294f, 479f), st = Loc(left, 466f, 479f);
            levelBtn = new U.ArtButton(left, "Level", lv.x, lv.y, 160f / S, 24f / S, "btn-primary", "btn-primary-disabled", "Level up", Mathf.RoundToInt(13f / S), LevelUp);
            starBtn = new U.ArtButton(left, "Star", st.x, st.y, 160f / S, 24f / S, "btn-primary", "btn-primary-disabled", "Star up", Mathf.RoundToInt(13f / S), StarUp);
            msg = Tx(left, "Msg", 294f, 507f, 332f, 26f, "", 11f, U.Warning, TextAnchor.MiddleCenter);
            msg.horizontalOverflow = HorizontalWrapMode.Wrap;
            U.Fit(msg, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11f / S));

            // ---- right tray ----
            Heading(right, "Pet Collection", 200f);
            Image count = Slice(right, "Count", 942f, 205f, 58f, 22f, "e01-17", 0.45f);
            countText = Label(count, "", 11.5f, false);
            Tx(right, "TeamLabel", 668f, 238f, 34f, 28f, "Team", 12f, InkSoft, TextAnchor.MiddleLeft);
            for (int i = 0; i < slots.Length; i++)
            {
                int slot = i;
                Vector2 sp = Loc(right, 704f + i * 34f, 238f);
                slots[i] = U.Img(right, "Slot" + i, sp.x, sp.y, 28f / S, 28f / S, "slot-equip", true);
                slotIcons[i] = U.Img(slots[i].transform, "Icon", 3f / S, 2.5f / S, 22f / S, 22f / S, null);
                slotIcons[i].preserveAspect = true;
                slotLock[i] = U.Txt(slots[i].transform, "Lock", 0f, 0f, 28f / S, 28f / S, "", Mathf.RoundToInt(8.5f / S), U.TextSoft, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Clickable(slots[i], () => { PlayerState p = PetActions.Me; PetDef d = p != null ? PetConfig.Get(p.Team[slot]) : null; if (d != null) { selected = PetConfig.IndexOf(d); Refresh(); } });
            }
            teamCost = Tx(right, "TeamCost", 880f, 238f, 118f, 28f, "", 10f, InkSoft, TextAnchor.MiddleRight);
            teamCost.horizontalOverflow = HorizontalWrapMode.Wrap;
            const float cs = 58f, pitch = 64f, gx = 675f, gy = 276f;
            for (int i = 0; i < cells.Length; i++)
            {
                int index = i;
                Vector2 cp = Loc(right, gx + (i % Cols) * pitch, gy + (i / Cols) * pitch);
                cells[i] = U.Img(right, "Cell" + i, cp.x, cp.y, cs / S, cs / S, "slot-item", true);
                cellIcons[i] = U.Img(cells[i].transform, "Icon", 5f / S, 4f / S, (cs - 10f) / S, (cs - 10f) / S, null);
                cellIcons[i].preserveAspect = true;
                cellStars[i] = U.Txt(cells[i].transform, "Stars", 0f, (cs - 15f) / S, (cs - 4f) / S, 14f / S, "", Mathf.RoundToInt(9.5f / S), Ink, TextAnchor.MiddleRight, RoSoftTheme.ExtraBold);
                U.Clickable(cells[i], () => { selected = index; Refresh(); });
            }
            Panel(right, "HowCard", 668f, 410f, 328f, 50f);
            howText = Tx(right, "How", 678f, 414f, 308f, 42f, "", 11f, InkSoft, TextAnchor.MiddleLeft);
            howText.horizontalOverflow = HorizontalWrapMode.Wrap;
            U.Fit(howText, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11f / S));
            // ways out of the book: Cards, the full Pet Camp (rename, resets, bonds); Summon = the pet Gacha (Lumi's counter)
            Btn(right, "LinkCards", 668f, 466f, 158f, 22f, "e01-20", "Monster Cards", 12f, () => { StarJournal.CloseNow(); UiScreens.Open(UiScreen.Card); });
            Btn(right, "LinkCamp", 838f, 466f, 158f, 22f, "e01-20", "Pet Camp", 12f, () => { StarJournal.CloseNow(); if (PetRoWindow.Wanted) PetRoWindow.Open(); else PetWindow.Open(); });
            Btn(right, "LinkGacha", 668f, 496f, 158f, 26f, "e01-20", "Summon", 13f, () => { StarJournal.CloseNow(); UiScreens.Open(UiScreen.Gacha); });
            Vector2 tb = Loc(right, 838f, 496f);
            teamBtn = new U.ArtButton(right, "Team", tb.x, tb.y, 158f / S, 26f / S, "btn-primary", "btn-primary-disabled", "Set Active", Mathf.RoundToInt(13f / S), SetToTeam);
        }

        /// <summary>The arrows next to the portrait: the previous / next species.</summary>
        void Step(int by)
        {
            int n = PetConfig.All.Length;
            selected = ((selected < 0 ? 0 : selected) + by + n) % n;
            Refresh();
        }

        /// <summary>After every refresh: owned count, "how to get" of the picked pet, the costs on one line each.</summary>
        void RefreshMusic(PetDef d, AccountState a)
        {
            int owned = 0;
            if (a != null) foreach (PetDef c in PetConfig.All) if (a.OwnsPet(c.Id)) owned++;
            countText.text = owned + " / " + PetConfig.All.Length;
            howText.text = PetViewModel.HowToGet(d, a);
            starCost.text = starCost.text.Replace("\n", "  ·  ");
        }
    }
}
