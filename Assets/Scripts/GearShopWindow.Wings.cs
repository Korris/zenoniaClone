using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// GearShopWindow: the "Wings" tab after "Hats" (plans/261208-1100-warrior-wings). Every blacksmith sells the wings tiers of the hero's class
    /// (WingsCatalog); T2 / T3 give up the previous tier. Online the row's entry (200 + wings id) goes in InvOp.GearBuy, the zone server decides.
    /// </summary>
    public sealed partial class GearShopWindow
    {
        Button wingsTab;
        Text wingsTabLabel;

        void BuildWingsTab(float x)
        {
            wingsTab = UiWinKit.ArtButton(root, "TabWings", "btn-navy", x, 102f, TabW, 30f, "Wings", 14, Color.white, ShowWings);
            wingsTabLabel = wingsTab.GetComponentInChildren<Text>();
        }

        void PlaceWingsTab(float x) { ((RectTransform)wingsTab.transform).anchoredPosition = new Vector2(x, -102f); }

        void StyleWingsTab(bool on) { if (wingsTab != null) StyleTab(wingsTab, wingsTabLabel, on); }

        void ShowWings()
        {
            for (int t = 0; t < MaxTiersShown; t++) StyleTab(tabs[t], tabLabels[t], false);
            StyleTab(hatTab, hatTabLabel, false);
            StyleWingsTab(true);
            PlayerState p = RpgSession.Player;
            string classId = p != null ? p.ClassId : RpgClasses.Default;
            int n = 0;
            foreach (WingsDef w in WingsCatalog.All)
            {
                if (n >= MaxRows || !w.Fits(classId)) continue;
                Row row = rows[n++];
                row.HatId = 0; row.WingsId = w.Id; row.Entry = WingsCatalog.ShopEntry(w.Id);
                Item preview = WingsCatalog.CreateItem(w, null, "preview");
                row.Icon.sprite = LootSprites.Icon(preview);
                row.Icon.enabled = row.Icon.sprite != null;
                row.Name.text = w.Name;
                row.Stats.text = WingsCatalog.CostLine(w);
                row.ReqLv.text = EquipLevel.Label(preview);
                row.Price.text = w.Price + " G";
                row.Root.gameObject.SetActive(true);
            }
            for (int i = n; i < MaxRows; i++) rows[i].Root.gameObject.SetActive(false);
            for (int i = 0; i < n; i++) rows[i].Root.anchoredPosition = new Vector2(30f, -(RowsY + i * RowH));
            root.sizeDelta = new Vector2(W, RowsY + Mathf.Max(1, n) * RowH + BottomPad);
            shownGold = -1;
        }

        /// <summary>Capture runs (--open-shop NPC --shop-tab wings).</summary>
        public static void TestShowWings() { if (instance != null && instance.open) instance.ShowWings(); }
    }
}
