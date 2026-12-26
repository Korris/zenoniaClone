using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// RoHudChatBar, flat PC kit: the mockup's chat panel (RoHudChatPanelFlat) is always open, so there is no collapsed bar. ChatWindow still
    /// builds one (it needs a ChatFeed), so this is an empty, inactive stand-in with no badge: SetUnread / Refresh do nothing for it.
    /// </summary>
    public sealed partial class RoHudChatBar
    {
        static RoHudChatBar BuildFlatStandIn(Transform layer)
        {
            var v = new RoHudChatBar();
            v.root = UiKit.Fill(layer, "RoChat");
            v.root.gameObject.SetActive(false);
            return v;
        }
    }
}
