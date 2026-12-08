using System.Collections;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Capture flags of the Mount Shop (06/12/2026; offline capture runs never save, so purchases are thrown away):
    ///   --mount-gold N          the hero's gold before anything else
    ///   --mount-own a,b         the account owns these mounts already (capture only, not stored);  --mount-pick id   the equipped mount
    ///   --open-mounts [mine]    the Mount Shop (on My Mounts with "mine");  --mount-select id   the card it shows
    ///   --mount-shop-demo       timed run: shop open on Galebeak Runner (2 s), Purchase refused for lack of gold (4 s), gold +60,000 and Purchase (6 s),
    ///                           Voidfang Kirin refused offline (Star Gem is online only, 8 s), My Mounts page (10 s), close and ride the pick (12 s); pair it with --shots 3,5,7,9,11,14
    ///   --mount-face dir        turn the hero (down / up / left / right) where it stands
    ///   --mount-moving          the ridden mount runs in place (its run cycle + moving aura) for aura captures
    /// Star Gem UI (phase 03): --gems N (account balance, capture only), --star-gem-online (online look offline), --mount-filter 0|1|2 (All / Standard / Legendary),
    ///   --mount-try (Try Mount on the selected card), --star-gem-confirm id (the Purchase Confirm dialog of that mount over the shop), --open-star-gem-center
    /// </summary>
    public partial class DebugCapture
    {
        void DebugMountShop(HeroController hero, PlayerState p)
        {
            string face = Val("--mount-face"); // down | up | left | right: turn the hero where it stands (aura captures in 4 directions)
            if (face != null) hero.Teleport(hero.Position, face == "up" ? 1 : face == "left" ? 2 : face == "right" ? 3 : 0);
            string gold = Val("--mount-gold"), own = Val("--mount-own"), pick = Val("--mount-pick");
            if (gold != null) p.Gold = int.Parse(gold);
            if (own != null && p.Account != null) { p.Account.mounts = AccountMounts.Sanitize(new System.Collections.Generic.List<string>(own.Split(','))); p.LoadMountPick(pick ?? p.MountPick); }
            else if (pick != null) p.SelectMount(pick);
            if (Flag("--open-mounts"))
            {
                MountShopWindow.Open();
                if (Val("--open-mounts") == "mine") MountShopWindow.TestPage(true);
                string sel = Val("--mount-select");
                if (sel != null) MountShopWindow.TestSelect(sel);
            }
            if (Flag("--mount-shop-demo")) StartCoroutine(MountShopDemo(p));
            DebugStarGem(p);
        }

        void DebugStarGem(PlayerState p)
        {
            string gems = Val("--gems");
            if (gems != null && p.Account != null) { p.Account.gemFree = int.Parse(gems); p.Account.gemPaid = 0; }
            if (Flag("--star-gem-online")) StarGemUi.ForceOnline = true;
            string filter = Val("--mount-filter");
            if (filter != null) MountShopWindow.TestFilter(int.Parse(filter));
            if (Flag("--mount-try")) MountShopWindow.TestTry();
            string confirm = Val("--star-gem-confirm");
            if (confirm != null) { if (!MountShopWindow.IsOpen) MountShopWindow.Open(); MountShopWindow.TestSelect(confirm); StarGemConfirmDialog.Show(MountRules.Get(confirm)); }
            if (Flag("--open-star-gem-center")) StarGemCenterWindow.Open();
        }

        IEnumerator MountShopDemo(PlayerState p)
        {
            yield return new WaitForSeconds(1f);
            p.Gold = 0;
            MountShopWindow.Open(); MountShopWindow.TestSelect("galebeak");
            yield return new WaitForSeconds(3f);
            MountShopWindow.TestPress("buy");                       // refused: not enough gold
            yield return new WaitForSeconds(2f);
            p.Gold += 60000; MountShopWindow.TestPress("buy");      // bought for 50,000 G + equipped
            yield return new WaitForSeconds(2f);
            MountShopWindow.TestSelect("kirin"); MountShopWindow.TestPress("buy"); // refused offline: Star Gem works online only
            yield return new WaitForSeconds(2f);
            MountShopWindow.TestPage(true);
            yield return new WaitForSeconds(2f);
            MountShopWindow.Close();
            HeroController h = HeroController.Instance;
            if (h != null) h.SetMount(MountRules.IndexOf(p.MountPick));
        }
    }
}
