using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Offline adapter around one PlayerRpg: loads / creates the PlayerState of the chosen class, autosaves (every 30 s, on respawn, on level-up,
    /// on boss kill, on class switch and on quit), turns the PlayerRpg events (EXP, pickups, death penalty) into toasts / floating text / FX,
    /// handles the potion keys (1 / 2) and the inventory key (B), and keeps the hero's held gear in sync with the equipment.
    /// Kill rewards themselves are computed by the Zone (KillRewards); online there is no RpgSession, the server owns the PlayerRpg.
    /// </summary>
    public class RpgSession : MonoBehaviour
    {
        const float AutosaveSeconds = 30f;
        static readonly Color ExpColor = new Color(0.75f, 0.6f, 1f);

        public static RpgSession Instance { get; private set; }
        /// <summary>The live RPG state of the current hero, or null on the class select screen.</summary>
        public static PlayerState Player { get { return Instance != null ? Instance.player : null; } }
        /// <summary>Offline: the save slot of the hero being played (SaveStore), -1 = not saved (saves off, online, or no free slot).</summary>
        public static int CurrentSlot { get { return Instance != null && Instance.player != null ? Instance.slot : -1; } }
        /// <summary>Offline: the name of the hero being played (its save's, or the class name for older saves); empty online.</summary>
        public static string CurrentName { get { return Instance != null && Instance.player != null ? Instance.heroName : ""; } }

        /// <summary>
        /// This save already killed the boss of `mapId` (offline a boss does not return): MapTransfer removes it when the map is rebuilt. A boss gate map opens its forward portal on this
        /// too. Maps with a boss of their own are listed by id, every other map shares the Frostfang King's flag.
        /// </summary>
        public static bool BossDefeatedOn(string mapId)
        {
            if (Instance == null || MapSpawnTable.BossAlwaysRespawns(mapId)) return false;
            return MapSpawnTable.HasOwnBoss(mapId) ? Instance.defeatedBossMaps.Contains(mapId) : Instance.bossDefeated;
        }

        Transform root;
        PlayerState player;
        int slot = -1;
        string heroName = "";
        PlayerRpg owner;
        bool bossDefeated;
        List<string> defeatedBossMaps = new List<string>();
        float saveTimer;
        int beganFrame = -1; // keys 1 / 2 that picked the class on the select screen must not also drink a potion

        public static RpgSession Create(Transform parent)
        {
            var s = parent.gameObject.AddComponent<RpgSession>();
            s.root = parent;
            Instance = s;
            return s;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>RPG class id ("warrior" ...) of a playable class.</summary>
        public static string ClassId(HeroClass id) { return id.ToString().ToLowerInvariant(); }

        /// <summary>
        /// Saves the current hero (if any), then loads the save in `saveSlot` or starts a new game of `id` there (named `newName`). Returns the state for HeroController.Init.
        /// saveSlot -1 = play without a save. A slot holding a hero of another class is never overwritten: that hero is played unsaved instead.
        /// </summary>
        public PlayerState Begin(HeroClass id, int saveSlot, string newName, out SaveData save)
        {
            SaveNow();
            string cid = ClassId(id);
            save = SaveStore.Load(saveSlot);
            if (save != null && save.classId != cid)
            {
                Debug.LogWarning("[ZenoniaProto] slot " + saveSlot + " holds a " + save.classId + ", not a " + cid + ": playing unsaved");
                save = null; saveSlot = -1;
            }
            slot = SaveStore.IsSlot(saveSlot) ? saveSlot : -1;
            heroName = save != null ? SaveStore.DisplayName(save) : !string.IsNullOrEmpty(newName) ? newName : RpgClasses.Get(cid).Name;
            DevStartConfig.ApplySkillBonus();
            player = save != null ? SaveSerializer.Restore(save) : PlayerState.NewGame(cid);
            DevStartConfig.Apply(player); // Resources/Data/dev-start.json: test stones / gold / potions (editor + dev builds)
            bossDefeated = save != null && save.bossDefeated;
            defeatedBossMaps = save != null ? new List<string>(save.defeatedBossMaps) : new List<string>();
            saveTimer = 0f;
            beganFrame = Time.frameCount;
            owner = new PlayerRpg(player);
            owner.ExpGained += OnExpGained;
            owner.LootPicked += OnLootPicked;
            owner.Revived += OnRevived;
            owner.BossKilled += OnBossKilled;
            QuestTracker.Observe(player.Quests, false);
            owner.QuestChanged += () => QuestTracker.Observe(player.Quests, true);
            owner.CardDropped += (id, first) => { CardToast.Show(CardTable.Index(id), first); CardDef cd = CardTable.Get(id); if (cd != null && cd.Rarity >= CardRarity.SR) SaveNow(); };
            owner.CardOverflowed += (id, gold) => CardToast.Show(CardTable.Index(id), false, true, gold == 0);
            owner.AccountNews += (text, good) => RpgHud.Toast(text, good ? new Color(0.75f, 1f, 0.6f) : new Color(1f, 0.7f, 0.5f));
            owner.AccountChanged += () => { SyncGear(); InventoryPanel.RefreshIfOpen(); StarJournal.RefreshIfOpen(); SaveNow(); };
            if (NetMode.IsAuthority) owner.AttachAccount(AccountLink.Local(NetMode.IsOffline)); // offline: zenonia-account.json, shared by every class save (pets, tickets, pity); host: RAM. A client mirrors the server's
            DevStartConfig.GrantPets(owner);
            return player;
        }

        /// <summary>After the hero exists: bind its PlayerRpg, restore the saved spot (when still walkable), remove a boss this save already killed, sync gear.</summary>
        public void Attach(HeroController hero, SaveData save)
        {
            hero.Owner = owner;
            RestoreMapAndPosition(hero, save);
            string here = MapRegistry.Current.Id;
            if (BossDefeatedOn(here) && NetMode.IsOffline && Monster.Boss != null && Application.isPlaying) Destroy(Monster.Boss.gameObject);
            // F1..F5 on the same map: another class's save may still owe this boss, and its gate stays shut until the boss can be killed.
            else if (!BossDefeatedOn(here) && MapSpawnTable.HasOwnBoss(here) && NetMode.IsOffline && Application.isPlaying && Zone.Main != null && Zone.Main.Spawner != null) Zone.Main.Spawner.SpawnBoss();
            SyncGear();
            if (save == null) SaveNow(); // a new character gets its file right away
        }

        /// <summary>
        /// Offline: a saved hero resumes on the map it was saved on (an unknown / switched-off map = no saved spot), a new character starts on MapRegistry.StartMapId; `--map` and online play keep the current map. The saved spot is used only on its own map and only while still walkable.
        /// </summary>
        void RestoreMapAndPosition(HeroController hero, SaveData save)
        {
            string savedMap = save != null && save.hasPosition && MapRegistry.Get(save.mapId) != null ? save.mapId : null; // a map that is off (pre-Taurus) counts as no saved spot
            string want = NetMode.IsOffline && !MapRegistry.Forced ? (savedMap ?? MapRegistry.StartMapId) : MapRegistry.Current.Id;
            bool switched = want != MapRegistry.Current.Id;
            if (switched) MapTransfer.Instant(want);
            if (savedMap == MapRegistry.Current.Id && !FrostHollowMap.RectBlocked(save.x - 5f, save.y, 10f, 8f)) hero.Teleport(new Vector2(save.x, save.y), 0);
            else if (switched) hero.Teleport(GameConfig.HeroStart, 0);
        }

        /// <summary>Online client: adopts the mirrored state the server pushed (the bag, equipment and HUD all read Player), re-binds the hero's owner and refreshes its gear.</summary>
        public void AttachRemote(PlayerState state, HeroController hero)
        {
            player = state;
            owner = new PlayerRpg(state);
            hero.ProxyReplaceState(state);
            hero.Owner = owner;
            beganFrame = Time.frameCount;
            SyncGear();
            InventoryPanel.RefreshIfOpen(); StarJournal.RefreshIfOpen();
        }

        /// <summary>Online client: this hero's boss flags from the server's RpgState (what BossDefeatedOn answers; kept for reward / respawn checks now no portal depends on it).</summary>
        public void ApplyRemoteBossFlags(SaveData save)
        {
            bossDefeated = save.bossDefeated;
            defeatedBossMaps = new List<string>(save.defeatedBossMaps);
        }

        /// <summary>Writes the current hero to its class save (no-op without a hero, while dead, or when saving is disabled).</summary>
        public void SaveNow()
        {
            HeroController hero = GameSession.Hero;
            if (player == null || hero == null || hero.Rpg != player || hero.IsDead) return;
            if (slot < 0) return;
            Vector2 p = hero.Position;
            SaveData d = SaveSerializer.Capture(player, true, p.x, p.y, bossDefeated, 0, MapRegistry.Current.Id, defeatedBossMaps);
            d.name = heroName;
            SaveStore.Write(d, slot);
            saveTimer = 0f;
        }

        /// <summary>Pushes the equipped weapon / offhand to the hero's paper doll (tier from item level, enhanced art from +7).</summary>
        public static void SyncGear()
        {
            HeroController hero = GameSession.Hero;
            PlayerState p = Player;
            if (hero == null || p == null || hero.View == null) return;
            hero.View.SetEquipmentGear(p.GetEquipped(Slots.Weapon), p.GetEquipped(Slots.Offhand));
            ArmorLooks.FromWorn(hero.View, p);
            hero.View.SetPet(p.PetId);
            hero.RefreshGearLabel();
        }

        void Update()
        {
            HeroController hero = GameSession.Hero;
            if (hero == null || player == null || hero.Rpg != player)
            {
                if (UiScreens.IsOpen(UiScreen.Bag)) UiScreens.Close(UiScreen.Bag);
                return;
            }
            if (Time.frameCount == beganFrame) return;
            if (InputAdapter.Pressed(GameKey.Inventory) || (UiScreens.IsOpen(UiScreen.Bag) && InputAdapter.Pressed(GameKey.Close))) UiScreens.Toggle(UiScreen.Bag); // old bag or its rebuild (UiScreens)
            AutoBattle.Tick(hero); // V toggles Auto-battle; it stops itself on manual moves, death and map changes
            if (!hero.IsDead && NetMode.IsAuthority) // online clients send the potion keys to the server instead (NetInputSender)
            {
                if (InputAdapter.Pressed(GameKey.HpPotion)) Drink(hero, true);
                if (InputAdapter.Pressed(GameKey.MpPotion)) Drink(hero, false);
            }
            LocalDuelHost.Tick(); // offline: Orin's reply in the tutorial / practice duel (does nothing online)
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer >= AutosaveSeconds) SaveNow();
        }

        void OnGUI() { AutoBattle.DrawBadge(); }

        void Drink(HeroController hero, bool hp)
        {
            int size = owner.State.QuickPotionSize(hp);
            ActionResult r = owner.UsePotion(hp);
            if (!r.Ok) { RpgHud.Toast(r.Text, new Color(1f, 0.7f, 0.5f)); return; }
            HeroFx.Potion(hero.Position, hp, r.Text);
            NetEventBus.Potion(hero, hp, size); // host: the other players see the drink too
        }

        void OnApplicationQuit() { ReturnFallenHeroToTown(); SaveNow(); }
        void OnApplicationPause(bool paused) { if (paused) { ReturnFallenHeroToTown(); SaveNow(); } }

        /// <summary>A dead hero no longer respawns by itself (19/12/2026): leaving while down = Return to town (-10 % EXP, saved at the map start), not a free revive from the last autosave.</summary>
        void ReturnFallenHeroToTown()
        {
            HeroController hero = GameSession.Hero;
            if (hero != null && hero.IsDead && hero.Rpg == player && NetMode.IsAuthority) hero.ForceReturnToTown();
        }

        // ---- PlayerRpg events -> presentation ----

        /// <summary>Kill EXP: floating "+N EXP", level-up celebration (which also saves).</summary>
        void OnExpGained(int exp, int levels, Vector2 at)
        {
            DamageNumber.Spawn(at.x + 6f, at.y + 20f, "+" + exp + " EXP", ExpColor, false);
            if (levels <= 0) return;
            HeroController hero = GameSession.Hero;
            if (hero != null) { HeroFx.LevelUp(hero, player.Level); NetEventBus.LevelUp(hero, player.Level); }
            SaveNow();
        }

        /// <summary>LootDrop touched by the hero: no floating text over the hero (user 2026-11-15: it cluttered the damage numbers);
        /// equipment still gets its toast. A failed pickup (full bag) is silent here; LootDrop toasts it.</summary>
        void OnLootPicked(LootEntry e, ActionResult r)
        {
            if (!r.Ok || GameSession.Hero == null || e.Kind != LootKind.Equipment) return;
            Color c = LootSprites.RarityColor(e.Item);
            string note = player.CanEquip(e.Item) ? "" : "  (" + RpgClasses.Get(e.Item.classId).Name + " gear)";
            RpgHud.Toast("Got " + EnhanceStats.DisplayName(e.Item) + note + "  [B] inventory", c);
        }

        /// <summary>Respawn after death: shows the EXP penalty and saves the revived hero.</summary>
        void OnRevived(int expLost)
        {
            if (expLost > 0) RpgHud.Toast("You were defeated: -" + expLost + " EXP", new Color(1f, 0.5f, 0.45f));
            SaveNow();
        }

        /// <summary>Offline a boss never returns for this save: remember the kill right away (for its own rewards; no portal is gated on it any more, World Map 2.0 step 1).</summary>
        void OnBossKilled()
        {
            string map = MapRegistry.Current.Id;
            if (!MapSpawnTable.HasOwnBoss(map)) bossDefeated = true;
            else if (!defeatedBossMaps.Contains(map)) defeatedBossMaps.Add(map);
            SaveNow();
        }

        // ---- compat for existing call sites ----

        /// <summary>The current hero's PlayerRpg (offline / host: what the pet and gacha windows act through).</summary>
        public static PlayerRpg Owner { get { return Instance != null ? Instance.owner : null; } }

        /// <summary>Applies a pickup to the current hero's RPG state (used by tools / tests; LootDrop goes through the hero's PlayerRpg).</summary>
        public static ActionResult Pickup(LootEntry e)
        {
            RpgSession s = Instance;
            return s != null && s.owner != null ? s.owner.Pickup(e) : ActionResult.Fail("");
        }
    }
}
