using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// The All / Standard / Legendary tabs above the cards (Star Gem phase 03 mockup 2): the active tab mint (btn-mint, white text), the others ivory (ink).
    /// Standard = the free boar and the gold mounts, Legendary = the Star Gem mounts. Applies to both pages (Mount Shop and My Mounts).
    /// </summary>
    public sealed partial class MountShopWindow
    {
        const int FilterAll = 0, FilterStandard = 1, FilterLegendary = 2;
        static readonly string[] FilterNames = { "All", "Standard", "Legendary" };
        static readonly float[] FilterX = { 295f, 507f, 715f };

        int filter;
        readonly Image[] filterTabs = new Image[3];
        readonly Text[] filterTexts = new Text[3];

        void BuildFilters()
        {
            for (int i = 0; i < FilterNames.Length; i++)
            {
                int f = i;
                Image img;
                filterTexts[i] = StarGemUi.LabelButton(window, "Filter" + FilterNames[i], X(FilterX[i]), Y(126f), D(202f), D(54f), "btn-ivory", null, FilterNames[i], 18, W.Ink, () => SetFilter(f), out img);
                filterTabs[i] = img;
            }
            ShowFilter();
        }

        void SetFilter(int f)
        {
            filter = f;
            ShowFilter();
            if (selected != null && !Passes(selected)) // keep a visible card selected
                foreach (MountDef m in MountRules.All) if (Passes(m) && (!minePage || RpgSession.Player == null || RpgSession.Player.OwnsMount(m.Id))) { selected = m; break; }
            shownState = -1;
            Refresh();
        }

        void ShowFilter()
        {
            for (int i = 0; i < filterTabs.Length; i++)
            {
                bool on = i == filter;
                W.SetArt(filterTabs[i], on ? "btn-mint" : "btn-ivory");
                filterTexts[i].color = on ? Color.white : W.Ink;
            }
        }

        bool Passes(MountDef m)
        {
            if (m == null) return false;
            if (filter == FilterLegendary) return m.IsPremium;
            if (filter == FilterStandard) return !m.IsPremium;
            return true;
        }

        internal static void TestFilter(int f) { if (IsOpen) instance.SetFilter(Mathf.Clamp(f, 0, 2)); }
    }
}
