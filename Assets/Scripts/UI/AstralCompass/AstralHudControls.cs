using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// The Astral Compass HUD layer built by RoHudControls when AstralHud.On (replaces the menu row, the More column, the Settings gear,
    /// the PC hotbar and the mobile skill ring): bottom cluster (AstralHudBottom), currency row, minimap furniture (AstralHudMap) + the
    /// Wanted card and the boss bar (classes shared with the old look). Status + party come from RpgHud (RoHudStatus), the compass
    /// minimap itself from Minimap.RoRound.cs, chat from RoHudChatBar. Keys are unchanged: B / T / P / G / M by their own handlers, N by
    /// RoHudControls (UiScreens.Toggle(Quest)); Esc with nothing open opens the journal's Settings chapter (here).
    /// Mounts, Gacha and Cards have no HUD button any more: Mounts + Settings are journal chapters (StarJournal.Open(JournalTab.Mounts /
    /// Settings)), Gacha and Cards are reachable from the Pets chapter / the G key (old menu: RoHudMenu.OpenMounts, More column).
    /// </summary>
    public sealed class AstralHudControls
    {
        readonly AstralHudBottom bottom;
        readonly AstralHudMap map;
        readonly AstralHudCurrency currency;
        // flat PC kit (AstralHudFlat.On): these three replace bottom / map / currency (the others stay null)
        readonly AstralHudFlatBottom flatBottom;
        readonly AstralHudFlatMap flatMap;
        readonly AstralHudFlatCurrency flatCurrency;
        readonly RoHudWanted wanted;
        readonly RoHudBossBar boss;
        bool busyBefore = true; // a window was open last frame: Esc that just closed it must not open Settings

        public AstralHudControls(RectTransform safe)
        {
            if (AstralHudFlat.On)
            {
                flatBottom = new AstralHudFlatBottom(safe);
                flatMap = new AstralHudFlatMap(safe);
                flatCurrency = new AstralHudFlatCurrency(safe);
            }
            else
            {
                bottom = new AstralHudBottom(safe);
                map = new AstralHudMap(safe);
                currency = new AstralHudCurrency(safe);
            }
            wanted = new RoHudWanted(safe);
            boss = new RoHudBossBar(safe);
        }

        /// <summary>Every frame while a hero plays, also behind windows.</summary>
        public void TickBadges(PlayerState p, float dt)
        {
            if (flatBottom != null) flatBottom.TickBadges(p, dt); else bottom.TickBadges(p, dt);
        }

        /// <summary>Every frame the HUD is shown.</summary>
        public void Tick(HeroController hero, PlayerState p, float dt)
        {
            if (flatBottom != null) { flatMap.Tick(dt); flatCurrency.Tick(p); }
            else { map.Tick(dt); currency.Tick(p); }
            wanted.Tick(true);
            boss.Tick(true);
            if (flatBottom != null) flatBottom.Tick(hero, p, dt); else bottom.Tick(hero, p, dt);
            EscToSettings();
        }

        static bool AnyWindowOpen()
        {
            return UiWindows.ModalOpen || UiWindows.ChatTyping || ChatWindow.RecentlyTyping || StarJournal.IsOpen || InventoryPanel.IsOpen
                || HeroChangeScreen.IsOpen || WorldMapWindow.IsOpen || MountShopWindow.IsOpen || SettingsWindow.IsOpen
                || UiScreens.IsOpen(UiScreen.Bag) || UiScreens.IsOpen(UiScreen.Skill) || UiScreens.IsOpen(UiScreen.Pet)
                || UiScreens.IsOpen(UiScreen.Quest) || UiScreens.IsOpen(UiScreen.Gacha) || UiScreens.IsOpen(UiScreen.Card);
        }

        void EscToSettings()
        {
            bool busy = AnyWindowOpen();
            if (InputAdapter.Pressed(GameKey.Close) && !busy && !busyBefore)
            {
                if (StarJournal.Enabled) StarJournal.Open(JournalTab.Settings);
                else SettingsWindow.Open();
            }
            busyBefore = busy;
        }
    }
}
