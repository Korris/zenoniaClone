using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>Capture hooks of the Mount Shop (DebugCapture.MountShop.cs): the same calls a tap makes, logged.</summary>
    public sealed partial class MountShopWindow
    {
        internal static void TestSelect(string id) { if (IsOpen && MountRules.Get(id) != null) instance.Select(MountRules.Get(id)); }
        internal static void TestPage(bool mine) { if (IsOpen) instance.ShowPage(mine); }

        /// <summary>"buy" / "equip" on the selected card, as the buttons do; logs the result for the capture log.</summary>
        internal static void TestPress(string button)
        {
            if (!IsOpen) return;
            if (button == "buy") instance.Buy(); else if (button == "equip") instance.Equip();
            PlayerState p = RpgSession.Player;
            if (p != null) Debug.Log("[ZenoniaProto] mount-shop " + button + " " + (instance.selected != null ? instance.selected.Id : "-") + " => gold " + p.Gold + " account mounts [" + (p.Account != null ? string.Join(",", p.Account.mounts) : "-") + "] gems " + (p.Account != null ? p.Account.Gems : 0) + " pick " + p.MountPick);
        }
    }
}
