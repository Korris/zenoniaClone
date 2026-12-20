using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Player-build verification helper, active only when a command-line flag is present (normal play is unaffected):
    ///   --class warrior|wizard|mechanic|assassin|cleric|archer   skip the class select
    ///   --tp tx,ty                        put the hero on a tile (and --face down|up|left|right)
    ///   --face8 DIR / --bot walk8 DIR     RO Soft 8 view directions (down-right...), see DebugCapture.Face8.cs; --hero-style classic = old paper doll
    ///   --tier N / --enhanced             gear tier / enhanced art
    ///   --hairstyle N                     hairstyle of the head layer (Lv1 body, idle facing down, any class with heads/ art; 0 = the painted head)
    ///   --hair-dye N                      hair dye preset N (layered heads: HeroHairLayers, Data/classes/<class>/hair-dyes.json)
    ///   --bot fight|attack|attack-once|walk  fight: walk to the nearest monster and attack it; attack: hold attack; attack-once: one press; walk: walk east
    ///   --zoom N                          camera orthographic half-height (default 80) for close-ups
    ///   --shots 2,5,8 --shot-path P       ScreenCapture to P_1.png, P_2.png ... at those seconds, then quit
    ///   --offscreen-capture              render camera/canvas into a texture (for hidden player windows)
    ///   --solids                          start with the collision tint on
    ///   --skill-at 1.5,9                  press the class skill (L) at those seconds after start
    ///   --skill-index N                   with --skill-at: cast tree skill N (0-7) instead of the primary one (VFX captures)
    ///   --skill-aim DX,DY                 with --skill-at: Ground skills land DX,DY tiles from the hero (e.g. Inferno Crash: --skill-aim 3.5,0), instead of the aim-less default
    ///   --dummies N                       spawn N frost slimes in front of the hero (skill / AoE targets)
    ///   --dummy-grid                      lay the dummies out as a 10-wide grid round the hero, all on screen (FPS runs with 70 monsters in view)
    ///   --nobloom                         disable the bloom post effect (A/B for blown-out FX)
    ///   --run-seconds N                   quit after N seconds (no screenshots); with --perf logs every frame slower than 16 ms
    ///   --dummy-dist N                    distance of the first dummy in front of the hero (default 30)
    ///   --dummy-types a,b,c               dummies cycle through these MonsterDef sheet ids (e.g. meadowSlime,hornRabbit) instead of slime / goblin
    ///   --god                             hero ignores damage
    ///   --plus N                          worn weapon + offhand at +N (enhance glow bands)
    ///   --worn-tier N                     wear art tier N of the weapon + offhand from the dev-start bag (allWeapons)
    ///   --wear-tiers A,G,B                wear armour / gloves / boots of these art tiers (armour look, ArmorLooks)
    ///   --level N / --give-stones N       RPG state for screenshots: hero level, upgrade stones (saving is always off in capture runs)
    ///   --drop-loot                       scatter a boss-sized pile of loot (gold, potions, stones, 3 items) in front of the hero
    ///   --open-inventory                  open the inventory window (B) after spawning
    ///   --pet ID / --give-pets ...        account pets, tickets, Pet / gacha windows: see DebugCapture.Pets.cs
    ///   --fill-bag N                      top the bag up to N items with generated gear (bag-size captures)
    ///   --bag-item N / --open-shop NPC    Inventory tab on bag item N (with --open-inventory) / that seller's window
    ///   --select-pet                      Equipment tab on the Pet cell (opens the Pet window)
    ///   --give-hats / --wear-hat / --drop-hat-from / --newbie-quest / --shop-tab hats  cosmetic hats, see DebugCapture.Headgear.cs
    ///   --open-settings / --open-quests   the Settings window (gear button) / the quest list, after spawning
    ///   --hud web|mobile                  HUD layout (HudLayout): web = PC (default on desktop: RO3 hotbar + bottom-left chat), mobile = touch controls
    ///   --chat-demo / --open-chat / --close-chat / --chat-focus  four sample chat lines / chat panel open / collapsed / typing (as Enter), after spawning
    ///   --settings-show on,off            draw the music / sound switches in these states (display only, PlayerPrefs untouched)
    ///   --settings-press ChangeHero       click that button of the open Settings window (not the switches: they save to PlayerPrefs)
    ///   --skill-ui "1=open;2=learn:0;3=slot:2"  skill tree UI script, see DebugCapture.Skills.cs
    ///   --ui new|old / --ui-new bag,skill / --kit-sheet  Adventure Paper rebuild: screen switches and the kit gallery, see DebugCapture.UiRedesign.cs
    ///   --record-combo wizard|mechanic|cleric  scripted basic-attack video: hero holds attack at dummies (3 s lead-in of idle, then ~6 s of combos), same frame dump as below
    ///                                     (--zoom for a close-up)
    ///   --record-ultimate warrior|wizard  scripted video scene (monsters + King nearby, basic combo, then the skill, tail), 60 fps fixed-step,
    ///                                     writes frame_00000.png... to --shot-path (a folder), then quits; encode with ffmpeg
    ///   --record-boss warrior|wizard|mechanic|assassin|cleric  12 s at 60 fps of the hero fighting the Frostfang King (god mode, skill every 4 s),
    ///                                     frames + audio.wav (game sound) to --shot-path
    ///   --record-rig                      bone-rig TEST scene facing camera (idle, walk down, attack), frames to --shot-path; add --hero-rig (cut-out) or --hero-rig-mesh (skinned mesh) for the rig (DebugCapture.Rig.cs)
    ///   --record-party                    same, with all five classes fighting the King together (warrior is the player, the rest are AI)
    /// </summary>
    public partial class DebugCapture : MonoBehaviour
    {
        GameSession session;
        string recordArg, classArg, faceArg, shotPath, botArg, petArg;
        float[] shotTimes, skillTimes;
        Vector2? skillAimTiles; // --skill-aim DX,DY (tiles from the hero): the Ground point of the captured cast
        int skillIndex = -1; // --skill-index N: --skill-at casts tree skill N (0-7) instead of the primary skill
        int dummies;
        string[] dummyTypes; // --dummy-types: MonsterDef.ByType ids cycled by the dummies (RO Soft monster redraw captures)
        float dummyDist = 30f;
        float runSeconds, lastCastTime = -100f;
        bool perf;
        Vector2Int tpTile = new Vector2Int(-1, -1);
        int tier = -1, hairStyle = -1, hairDye = -1;
        string hairColor; // --hair-color RRGGBB: any hair colour (layered hair)
        float zoom;
        bool enhanced, solids, god, dropLoot, openInventory;
        int level, giveStones, plus = -1;

        /// <summary>True when the command line asks for a capture / bot run (these default to Frost Hollow: their tiles and scripts are written for it).</summary>
        public static bool Requested(string[] args)
        {
            if (ReleaseBuild.IsRelease) return false; // bots and captures are test tools: a player must not be able to start them from the command line
            foreach (string flag in new[] { "--class", "--shots", "--record-ultimate", "--record-combo", "--record-walk", "--record-boss", "--record-party", "--record-choreo", "--net-bot", "--record-net", "--hero-select-test", "--record-compare", "--record-rig", "--login-shots", "--appearance-test", "--character-select-test", "--create-face-test", "--character-list-sizes" })
                if (Array.IndexOf(args, flag) >= 0) return true;
            return false;
        }

        public static void AttachIfRequested(GameObject root, GameSession gameSession)
        {
            string[] args = Bootstrap.LaunchArgs ?? Environment.GetCommandLineArgs();
            if (!Requested(args)) return;
            SaveStore.Enabled = false; // capture runs never touch the player's saves
            string saveRoot = Arg(args, "--save-root"); // a throw-away folder of its own: the run may write and delete saves there (--character-select-test)
            if (saveRoot != null) { SaveStore.RootOverride = saveRoot; SaveStore.Enabled = true; }
            var d = root.AddComponent<DebugCapture>();
            d.session = gameSession;
            d.Parse(args);
            d.StartCoroutine(d.Run());
        }

        void Update()
        {
            if (!perf || Time.frameCount < 30) return;
            float ms = Time.unscaledDeltaTime * 1000f;
            if (ms > 16f) Debug.Log("[ZenoniaProto] HITCH " + ms.ToString("F0") + " ms at t=" + Time.realtimeSinceStartup.ToString("F2") + " (" + (Time.realtimeSinceStartup - lastCastTime).ToString("F2") + " s after the last skill cast)");
        }

        static HeroClass ParseClass(string name)
        {
            foreach (HeroClassDef d in HeroClassDef.All) if (string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase)) return d.Id;
            return HeroClass.Warrior;
        }

        static string Arg(string[] a, string key)
        {
            int i = Array.IndexOf(a, key);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        void Parse(string[] a)
        {
            classArg = Arg(a, "--class");
            recordArg = Arg(a, "--record-ultimate");
            comboArg = Arg(a, "--record-combo");
            walkArg = Arg(a, "--record-walk");
            compareArg = Arg(a, "--record-compare");
            bossArg = Arg(a, "--record-boss");
            choreoArg = Arg(a, "--record-choreo");
            party = Array.IndexOf(a, "--record-party") >= 0;
            faceArg = Arg(a, "--face");
            botArg = Arg(a, "--bot");
            shotPath = Arg(a, "--shot-path") ?? Path.Combine(Application.persistentDataPath, "shot");
            string tp = Arg(a, "--tp");
            if (tp != null) { string[] p = tp.Split(','); tpTile = new Vector2Int(int.Parse(p[0]), int.Parse(p[1])); }
            string z = Arg(a, "--zoom");
            if (z != null) zoom = float.Parse(z, System.Globalization.CultureInfo.InvariantCulture);
            string t = Arg(a, "--tier");
            if (t != null) tier = int.Parse(t);
            string hs = Arg(a, "--hairstyle");
            if (hs != null) hairStyle = int.Parse(hs);
            string hd = Arg(a, "--hair-dye");
            if (hd != null) hairDye = int.Parse(hd);
            hairColor = Arg(a, "--hair-color");
            enhanced = Array.IndexOf(a, "--enhanced") >= 0;
            solids = Array.IndexOf(a, "--solids") >= 0;
            god = Array.IndexOf(a, "--god") >= 0;
            string dd = Arg(a, "--dummy-dist");
            if (dd != null) dummyDist = float.Parse(dd, System.Globalization.CultureInfo.InvariantCulture);
            perf = Array.IndexOf(a, "--perf") >= 0;
            string rs = Arg(a, "--run-seconds");
            if (rs != null) runSeconds = float.Parse(rs, System.Globalization.CultureInfo.InvariantCulture);
            string lv = Arg(a, "--level");
            if (lv != null) level = int.Parse(lv);
            string pl = Arg(a, "--plus");
            if (pl != null) plus = int.Parse(pl);
            string gs = Arg(a, "--give-stones");
            if (gs != null) giveStones = int.Parse(gs);
            dropLoot = Array.IndexOf(a, "--drop-loot") >= 0;
            openInventory = Array.IndexOf(a, "--open-inventory") >= 0;
            petArg = Arg(a, "--pet");
            string dm = Arg(a, "--dummies");
            if (dm != null) dummies = int.Parse(dm);
            dummyOnce = Array.IndexOf(a, "--dummy-once") >= 0;
            dummyGrid = Array.IndexOf(a, "--dummy-grid") >= 0;
            string dt = Arg(a, "--dummy-types");
            if (dt != null) dummyTypes = dt.Split(',');
            shotTimes = Times(Arg(a, "--shots"));
            skillTimes = Times(Arg(a, "--skill-at"));
            if (!int.TryParse(Arg(a, "--skill-index") ?? "-1", out skillIndex)) skillIndex = -1;
            string aim = Arg(a, "--skill-aim");
            if (aim != null) { string[] xy = aim.Split(','); float ax, ay; if (xy.Length == 2 && float.TryParse(xy[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ax) && float.TryParse(xy[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ay)) skillAimTiles = new Vector2(ax, ay); }
            skillUi = Arg(a, "--skill-ui");
            UiScreens.ApplyArgs(Arg(a, "--ui"), Arg(a, "--ui-new")); // old / rebuilt look per screen, before anything is built
        }

        static float[] Times(string list)
        {
            if (list == null) return null;
            string[] parts = list.Split(',');
            var t = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) t[i] = float.Parse(parts[i], System.Globalization.CultureInfo.InvariantCulture);
            return t;
        }

        void ApplyRpgFlags(HeroController hero)
        {
            PlayerState p = hero.Rpg;
            if (level > 1) { p.Level = Mathf.Min(level, Leveling.MaxLevel); p.RecomputeStats(); p.Hp = p.MaxHp; p.Mp = p.MaxMp; }
            if (giveStones > 0) p.UpgradeStone = Mathf.Min(PlayerState.MaxStones, giveStones);
            string wornTier = Arg(Environment.GetCommandLineArgs(), "--worn-tier");
            if (wornTier != null) // needs allWeapons in dev-start.json: the granted tiers are in the bag
                foreach (string slot in new[] { Slots.Weapon, Slots.Offhand })
                {
                    Item pick = p.Inventory.Find(i => i.uid == "dev-" + slot + "-" + wornTier);
                    if (pick != null) { p.Inventory.Remove(pick); p.SetEquippedRaw(slot, pick); p.RecomputeStats(); } // capture only: any tier at any level (skips EquipLevel; capture runs never save)
                }
            string wear = Arg(Environment.GetCommandLineArgs(), "--wear-tiers"); // "A,G,B[,N]": wear armour / gloves / boots [/ necklace] of these art tiers (armour look captures)
            if (wear != null)
            {
                string[] t = wear.Split(',');
                string[] wearSlots = { Slots.Armor, Slots.Gloves, Slots.Boots, Slots.Helmet };
                p.Inventory.Clear(); // the dev-start bag is full: room for the pieces taken off (capture runs never save)
                for (int i = 0; i < wearSlots.Length && i < t.Length; i++)
                {
                    p.SetEquippedRaw(wearSlots[i], ItemFactory.Generate(RpgRandom.Default, Mathf.Max(1, int.Parse(t[i]) * 10), wearSlots[i], "common", p.ClassId)); // skips EquipLevel, like --worn-tier
                }
                p.RecomputeStats();
                RpgSession.SyncGear();
            }
            if (plus >= 0) // enhance level of the worn weapon + offhand (glow band screenshots)
            {
                foreach (string slot in new[] { Slots.Weapon, Slots.Offhand }) { Item it = p.GetEquipped(slot); if (it != null) it.enhance = plus; }
                p.RecomputeStats();
                RpgSession.SyncGear();
            }
            DebugPets(p, petArg); // --pet <id>, --give-pets, --pet-stars N, --pet-tickets N (account pets, DebugCapture.Pets.cs)
            string fillBag = Arg(Environment.GetCommandLineArgs(), "--fill-bag"); // capture runs never save, so the extra gear is gone on the next start
            if (fillBag != null)
                for (int i = 0, n = int.Parse(fillBag); p.Inventory.Count < n; i++)
                    if (!p.AddToInventory(ItemFactory.Generate(RpgRandom.Default, 1 + i * 3 % 90, Slots.Generated[i % Slots.Generated.Length], ItemDefs.RarityOrder[i % ItemDefs.RarityOrder.Length], p.ClassId))) break;
            if (dropLoot)
            {
                Rand rand = RpgRandom.Default;
                List<LootEntry> drops = LootTable.RollDrops(LootTable.For("frostfangKing"), rand);
                string[] slots = { Slots.Weapon, Slots.Armor, Slots.Offhand };
                string[] rarities = { "rare", "epic", "uncommon" };
                for (int i = 0; i < slots.Length; i++)
                    drops.Add(new LootEntry { Kind = LootKind.Equipment, Item = ItemFactory.Generate(rand, 3, slots[i], rarities[i], p.ClassId) });
                Vector2[] dirs = { new Vector2(0f, -1f), new Vector2(0f, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f) };
                LootDrop.SpawnAll(GameObject.Find("ZenoniaProto").transform, drops, hero.Position + dirs[hero.Facing] * 34f);
            }
            DebugHeadgear(hero); // --give-hats / --wear-hat / --drop-hat-from / --newbie-quest (DebugCapture.Headgear.cs)
            if (openInventory) UiScreens.Open(UiScreen.Bag); // old bag, or the rebuilt one with --ui-new bag
            string bagItem = Arg(Environment.GetCommandLineArgs(), "--bag-item");
            if (bagItem != null) InventoryPanel.TestSelectBagItem(int.Parse(bagItem));
            string shop = Arg(Environment.GetCommandLineArgs(), "--open-shop");
            if (shop != null) // what TownNpc.Talk passes
            {
                NpcDef seller = NpcDefs.Get(shop);
                if (GearShops.IsSeller(shop)) GearShopWindow.Open(shop, seller.Name, seller.Lines[0]);
                else PotionShopWindow.Open(shop, seller.Name, seller.Lines[0]);
                DebugHeadgearWindows(); // --shop-tab hats
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--select-pet") >= 0) InventoryPanel.TestSelectWorn(Slots.Pet);
            string selectWorn = Arg(Environment.GetCommandLineArgs(), "--select-worn"); // a slot id, e.g. helmet (the Necklace cell): its detail panel
            if (selectWorn != null) InventoryPanel.TestSelectWorn(selectWorn);
            string bagUi = Arg(Environment.GetCommandLineArgs(), "--bag-ui"); // stats | sort | discard | tab:N (RO Soft bag states)
            if (bagUi != null) InventoryPanel.TestUi(bagUi);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--open-settings") >= 0) SettingsWindow.Open(); // what the gear button calls
            string show = Arg(Environment.GetCommandLineArgs(), "--settings-show"); // e.g. on,off: switch art only, PlayerPrefs untouched
            if (show != null) { string[] s = show.Split(','); SettingsWindow.TestShow(s[0] == "on", s.Length > 1 && s[1] == "on"); }
            string press = Arg(Environment.GetCommandLineArgs(), "--settings-press"); // e.g. ChangeHero: clicks that button of the open Settings window
            if (press != null) { GameObject b = GameObject.Find("SettingsWindow/Window/" + press); if (b != null) b.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--open-quests") >= 0) QuestLogWindow.Open();  // a window on the same frame, to compare with
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--chat-demo") >= 0) SeedChat();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--open-chat") >= 0) ChatWindow.SetExpandedState(true);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--close-chat") >= 0) ChatWindow.SetExpandedState(false);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--chat-focus") >= 0) ChatWindow.FocusFromKey(); // what Enter does: open + caret in the field
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--open-world-map") >= 0) WorldMapWindow.Open(); // what M / a tap on the minimap does
            DebugDungeonPoints(hero); // --attune-all / --open-chest <id> / --open-waypoints (Rootburrow V5 chests + warp crystals)
            DebugPetWindows(); // --open-pets / --open-gacha / --gacha-pull (DebugCapture.Pets.cs)
            DebugGemWindow(); // --gem-seed / --open-gems / --gem-press (DebugCapture.GemUi.cs)
            DebugDuel(); // --duel-seed / --duel-open / --duel-bot (DebugCapture.Duel.cs)
            DebugUiRedesign(); // --kit-sheet and the capture hooks of the rebuilt screens (DebugCapture.UiRedesign.cs)
            DebugMountShop(hero, p); // --mount-gold / --mount-own / --open-mounts / --mount-shop-demo (DebugCapture.MountShop.cs)
            DebugBook(); // --book / --book-bag / --book-skill / --book-flip: the Asteria Star Journal (DebugCapture.Book.cs)
            DebugClericAllies(hero); // --dead-allies N / --afflict: Divine Ascension revive and Purification chain captures (DebugCapture.ClericAllies.cs)
        }

        /// <summary>--chat-demo: one line per channel, like the approved chat designs (screenshots of the chat layouts).</summary>
        static void SeedChat()
        {
            ChatHub.Receive(ChatChannel.World, "Rook", "Anyone near Greenvale?");
            ChatHub.Receive(ChatChannel.Party, "Mira", "Meet at the south gate.");
            ChatHub.Receive(ChatChannel.Whisper, "Kai", "Ready for the dungeon?");
            ChatHub.Receive(ChatChannel.Map, "Lina", "The shop is by the well.");
        }

        IEnumerator ToggleHudAt(float start, float[] times)
        {
            foreach (float at in times)
            {
                while (Time.realtimeSinceStartup - start < at) yield return null;
                Hud.ToggleVisibility();
                Debug.Log("[Capture] HUD hidden=" + Hud.Hidden);
            }
        }

        IEnumerator CastSkills(float start)
        {
            foreach (float at in skillTimes)
            {
                while (Time.realtimeSinceStartup - start < at) yield return null;
                HeroController h = GameSession.Hero;
                if (h != null && skillAimTiles.HasValue) { Vector2 off = skillAimTiles.Value * GameConfig.TileUnits; h.InputGroundAim = () => h.Position + off; }
                Debug.Log("[ZenoniaProto] skill cast at " + at + " => " + (h != null && (skillIndex >= 0 ? h.TryCastSkill(skillIndex) : h.TryCastSkill())));
                lastCastTime = Time.realtimeSinceStartup;
            }
        }

        void SpawnDummies(HeroController hero)
        {
            Transform root = GameObject.Find("ZenoniaProto").transform;
            Vector2[] dirs = { new Vector2(0f, -1f), new Vector2(0f, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f) };
            Vector2 fwd = dirs[hero.Facing], side = new Vector2(-fwd.y, fwd.x);
            for (int i = 0; i < dummies; i++)
            {
                Vector2 p = hero.Position + fwd * (dummyDist + (i % 3) * 9f) + side * ((i - dummies * 0.5f) * 9f);
                if (dummyGrid) p = hero.Position + new Vector2((i % 10 - 4.5f) * 26f, (i / 10 - 3f) * 18f + 6f); // 10 x 7: ~260 x 120 units round the hero
                MonsterDef def = dummyTypes != null ? MonsterDef.ByType(dummyTypes[i % dummyTypes.Length]) : null;
                Monster.Create(root, def ?? (i % 3 == 2 ? MonsterDef.IceGoblin : MonsterDef.FrostSlime), p, -1);
            }
        }

        /// <summary>Fixed 60 fps scripted scene: idle, basic combo, skill, then hold until the effect has played out. One PNG per frame.</summary>
        IEnumerator RecordUltimate(string who)
        {
            Time.captureFramerate = 60;
            Directory.CreateDirectory(shotPath);
            session.Spawn(ParseClass(who));
            yield return null;
            HeroController hero = GameSession.Hero;
            hero.God = true;
            hero.Teleport(FrostHollowMap.TileFeet(11, 6, 2f), 2); // facing west: group ahead, Frostfang King beyond
            dummies = 5;
            SpawnDummies(hero);
            int frame = 0, attackFrom = 45, attackTo = 135, castAt = 150, endAt = castAt + 160 + 100;
            InputAdapter.BotPressed = k => k == GameKey.Attack && frame >= attackFrom && frame < attackTo;
            for (; frame < endAt; frame++)
            {
                if (frame == castAt) Debug.Log("[ZenoniaProto] record cast => " + hero.TryCastSkill());
                yield return new WaitForEndOfFrame();
                Save(Path.Combine(shotPath, "frame_" + frame.ToString("D5") + ".png"));
            }
            Debug.Log("[ZenoniaProto] recorded " + frame + " frames");
            Application.Quit();
        }

        IEnumerator Run()
        {
            yield return null;
            if (NetMode.IsClient) { yield return RunNetClient(); yield break; } // online: the server owns the world, the bot only drives the controls
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--hero-select-test") >= 0) { yield return RunHeroSelectTest(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--appearance-test") >= 0) { yield return RunAppearanceTest(); yield break; } // DebugCapture.Appearance.cs
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--create-face-test") >= 0) { yield return RunCreateFaceTest(); yield break; } // DebugCapture.CharacterCreateFace.cs
            if (CharacterListSizesRequested()) { yield return RunCharacterListSizes(); yield break; } // DebugCapture.CharacterListSizes.cs
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--character-select-test") >= 0) { yield return RunCharacterSelectTest(); yield break; } // DebugCapture.CharacterSelect.cs
            if (compareArg == "wing-duel" || compareArg == "wing-duel-skills") { yield return RecordWingDuel(); yield break; }
            if (compareArg != null) { yield return RecordCompare(compareArg); yield break; }
            if (comboArg != null) { yield return RecordCombo(comboArg); yield break; }
            if (walkArg != null) { yield return RecordWalk(walkArg); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--record-rig") >= 0) { yield return RecordRig(); yield break; } // DebugCapture.Rig.cs (bone rig TEST)
            if (bossArg != null) { yield return RecordBoss(bossArg); yield break; }
            if (choreoArg != null) { yield return RecordChoreo(choreoArg); yield break; }
            if (party) { yield return RecordParty(); yield break; }
            string rec = recordArg;
            if (rec != null) { yield return RecordUltimate(rec); yield break; }
            if (classArg != null)
            {
                HeroClass c = ParseClass(classArg);
                session.Spawn(c);
                yield return null;
                HeroController hero = GameSession.Hero;
                if (tpTile.x >= 0) hero.Teleport(FrostHollowMap.TileFeet(tpTile.x, tpTile.y, 2f), faceArg == "up" ? 1 : faceArg == "left" ? 2 : faceArg == "right" ? 3 : 0);
                if (tier >= 0 || enhanced) hero.View.SetGear(Mathf.Max(tier, 0), enhanced);
                int shieldArg; // --shield N: shield art of a baked skin (like Shift+E)
                if (int.TryParse(Arg(Environment.GetCommandLineArgs(), "--shield") ?? "", out shieldArg)) hero.View.ShieldArt = shieldArg;
                if (hero.View.IsLayered && (hairStyle >= 0 || hairDye >= 0)) // layered / RO Fantasy sets read the look, not the head layer: --hair-dye N = palettes.json hair index
                {
                    CharacterAppearanceData look = hero.View.Appearance != null ? hero.View.Appearance.Clone() : CharacterAppearanceData.Unset(c.ToString().ToLowerInvariant());
                    if (hairStyle >= 0) look.hairStyle = hairStyle;
                    if (hairDye >= 0) look.hairColorIndex = hairDye;
                    hero.View.SetAppearance(look, "capture", true, false);
                }
                if (hairStyle >= 0) hero.View.HairStyle = hairStyle;
                if (hairDye >= 0) hero.View.HairDye = hairDye; // --hair-dye N: preset N of hair-dyes.json (layered heads)
                int faceStyleArg; // --face-style N: face layer style of the Trickster modular test skin (like Ctrl+H)
                if (int.TryParse(Arg(Environment.GetCommandLineArgs(), "--face-style") ?? "", out faceStyleArg)) hero.View.FaceStyle = faceStyleArg;
                int eyeColorArg; // --eye-color N: iris colour of the face layer (-1 = the face's own, like Ctrl+Shift+H)
                if (int.TryParse(Arg(Environment.GetCommandLineArgs(), "--eye-color") ?? "", out eyeColorArg)) hero.View.EyeColor = eyeColorArg;
                Color customHair;
                if (hairColor != null && ColorUtility.TryParseHtmlString("#" + hairColor.TrimStart('#'), out customHair)) hero.View.HairColor = (Color32)customHair;
                if (botArg == "fight") EnableFightBot();
                else if (botArg == "fight-boss") EnableFightBot(true, default(Vector2), true); // the map boss first (with skills / potions): dungeon boss checks
                else if (botArg == "attack") InputAdapter.BotPressed = k => k == GameKey.Attack;   // hold attack in place (art / FX close-ups)
                else if (botArg == "attack-once") { int f0 = Time.frameCount + 30; InputAdapter.BotPressed = k => k == GameKey.Attack && Time.frameCount == f0; } // ONE attack press (RO-style auto-attack check)
                else if (botArg == "walk") InputAdapter.BotHeld = k => k == GameKey.Right;          // walk east
                else if (botArg == "walk-down") InputAdapter.BotHeld = k => k == GameKey.Down;      // walk toward the camera (walk-down frames)
                else if (botArg == "walk-left") InputAdapter.BotHeld = k => k == GameKey.Left;      // walk west (Willowbrook's west gate into Oakhaven)
                else if (botArg == "walk-up") InputAdapter.BotHeld = k => k == GameKey.Up;          // walk north (footprint collision checks: stops at an object's base)
                ApplyFace8Flags(hero); // --face8 DIR / --bot walk8 DIR: RO Soft 8-direction captures (DebugCapture.Face8.cs)
                if (Attack8Requested()) { yield return RecordAttack8(); yield break; } // --record-attack8: 8-dir attack frames (DebugCapture.Attack8.cs)
                if (zoom > 0f) Camera.main.orthographicSize = zoom;
                hero.God = god;
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "--nobloom") >= 0) { FeelConfig.BloomOn = false; var b = Camera.main.GetComponent<BloomEffect>(); if (b != null) b.enabled = false; }
                if (dummies > 0) SpawnDummies(hero);
                ApplyRpgFlags(hero);
                if (botArg == "mechanic-duel" && NetMode.IsOffline)
                    StartCoroutine(MechanicPractice(session, hero));
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "--record-layered") >= 0) { yield return RecordLayered(hero); yield break; } // DebugCapture.Layered.cs
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "--record-layered-real") >= 0) { yield return RecordLayeredReal(hero); yield break; } // DebugCapture.LayeredReal.cs
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "--record-layered-farm") >= 0) { yield return RecordLayeredFarm(hero); yield break; } // DebugCapture.LayeredFarm.cs
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "--record-layered-breath") >= 0) { yield return RecordLayeredBreath(hero); yield break; } // DebugCapture.LayeredBreath.cs
                if (DamageNumbersDemoRequested()) StartCoroutine(DamageNumbersDemo()); // --damage-numbers-demo: every number kind on loop
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "--power-slash-check") >= 0)
                { yield return RunPowerSlashCheck(hero); yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "--farm-hold-check") >= 0)
                { yield return RunFarmHoldCheck(hero); yield break; }
            }
            if (solids) WorldBuilder.ToggleSolidOverlay();
            float start = Time.realtimeSinceStartup;
            float[] hudTimes = Times(Arg(Environment.GetCommandLineArgs(), "--hud-toggle-at"));
            if (hudTimes != null) StartCoroutine(ToggleHudAt(start, hudTimes));
            if (skillTimes != null) StartCoroutine(CastSkills(start));
            if (skillUi != null) StartCoroutine(RunSkillUi(start));
            if (RecordFramesRequested()) { yield return RecordFrames(); yield break; } // --record-frames: fixed-step frame dump (DebugCapture.MonsterSwing.cs)
            if (runSeconds > 0f) { while (Time.realtimeSinceStartup - start < runSeconds) yield return null; Application.Quit(); yield break; }
            if (shotTimes == null) yield break;
            bool checkClasses = NetMode.IsOffline && Array.IndexOf(Environment.GetCommandLineArgs(), "--check-human-keys") >= 0;
            GameKey[] classKeys = { GameKey.Switch1, GameKey.Switch2, GameKey.Switch3, GameKey.Switch4, GameKey.Switch5, GameKey.Switch7 };
            for (int i = 0; i < shotTimes.Length; i++)
            {
                while (Time.realtimeSinceStartup - start < shotTimes[i]) yield return null;
                if (checkClasses && i < classKeys.Length)
                {
                    var previous = InputAdapter.BotPressed;
                    InputAdapter.BotPressed = key => key == classKeys[i];
                    yield return null;
                    InputAdapter.BotPressed = previous;
                    for (int wait = 0; wait < 12; wait++) yield return null;
                    var current = GameSession.Hero;
                    Debug.Log($"[ClassKeys] F{i+1} {current.Class.Id} animal={AstralKinDemo.DrawsAnimal(current)}");
                }
                yield return new WaitForEndOfFrame();
                Save(shotPath + "_" + (i + 1) + ".png");
                HeroController h = GameSession.Hero;
                Debug.Log("[ZenoniaProto] shot " + (i + 1) + " t=" + Time.realtimeSinceStartup.ToString("F1") + " dt=" + GameClock.Dt + " hero=" + (h != null ? h.Position + " hp " + h.Hp + " dead " + h.IsDead : "none") + " monsters=" + Monster.All.Count);
                yield return null;
            }
            for (int i = 0; i < 10; i++) yield return null;
            Application.Quit();
        }

        /// <summary>End-of-frame backbuffer grab (includes the IMGUI HUD) written as PNG.</summary>
        static void Save(string path)
        {
            if (InventoryPanel.IsOpen || Array.IndexOf(Environment.GetCommandLineArgs(), "--offscreen-capture") >= 0)
            { SaveInventory(path); return; }
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        // Hidden player windows have no readable swapchain. Render the camera/canvas explicitly for art reviews.
        static void SaveInventory(string path, Stream raw = null)
        {
            Camera camera = Camera.main;
            Canvas canvas = UiKit.Canvas(null);
            RenderMode mode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            float distance = canvas.planeDistance;
            RenderTexture oldTarget = camera.targetTexture, oldActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            try
            {
                var portrait = UnityEngine.Object.FindFirstObjectByType<HeroPortraitView>();
                if (portrait != null) portrait.RenderForCapture();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 1f;
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                texture.Apply();
                if (raw == null) File.WriteAllBytes(path, texture.EncodeToPNG());
                else
                {
                    byte[] bytes = texture.GetRawTextureData();
                    raw.Write(bytes,0,bytes.Length);
                }
            }
            finally
            {
                camera.targetTexture = oldTarget;
                canvas.renderMode = mode;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = distance;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(target);
                Destroy(texture);
            }
        }

        static bool HasLineOfSight(Vector2 a, Vector2 b)
        {
            int n = Mathf.CeilToInt(Vector2.Distance(a, b) / 6f);
            for (int i = 1; i < n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)n);
                if (FrostHollowMap.RectBlocked(p.x - 3f, p.y, 6f, 6f)) return false;
            }
            return true;
        }

        /// <summary>Walks toward the nearest living monster (aligning on one axis first so the facing is right) and attacks in range.</summary>
        void EnableFightBot(bool boss = false, Vector2 offset = default(Vector2), bool extras = false)
        {
            Vector2 move = Vector2.zero;
            bool attack = false;
            float nextSkill = Time.time + 3f + UnityEngine.Random.value * 3f, nextPotion = 0f;
            InputAdapter.BotHeld = k =>
            {
                Think(GameSession.Hero, offset, ref move, ref attack, boss);
                return (k == GameKey.Left && move.x < 0f) || (k == GameKey.Right && move.x > 0f) || (k == GameKey.Down && move.y < 0f) || (k == GameKey.Up && move.y > 0f);
            };
            InputAdapter.BotPressed = k =>
            {
                if (k == GameKey.Attack) return attack;
                if (!extras) return false;
                HeroController h = GameSession.Hero;
                if (k == GameKey.Skill && attack && Time.time >= nextSkill) { nextSkill = Time.time + 4.5f + UnityEngine.Random.value; return true; }   // class skill while fighting
                if (k == GameKey.HpPotion && h != null && h.Hp < h.MaxHp * 0.4f && Time.time >= nextPotion) { nextPotion = Time.time + 2f; return true; } // drink when low
                return false;
            };
        }

        /// <summary>boss = target the Frostfang King while it lives (otherwise the King is skipped); offset = where around the target to stand.</summary>
        static void Think(HeroController hero, Vector2 offset, ref Vector2 move, ref bool attack, bool boss = false, bool wantedBoss = false)
        {
            move = Vector2.zero; attack = false;
            if (hero == null || hero.IsDead) return;
            Monster bossTarget = wantedBoss ? Monster.Wanted : Monster.Boss; // wantedBoss: the daily event boss instead of the map boss
            Monster best = boss && bossTarget != null && !bossTarget.IsDying ? bossTarget : null; float bestD = best != null ? 0f : float.MaxValue;
            if (best == null) foreach (Monster m in Monster.All)
            {
                if (m.IsDying || m.MaxHp > 300f || !HasLineOfSight(hero.Position, m.Center)) continue; // skip the boss and anything behind a cliff
                float d = Vector2.Distance(m.Center, hero.Position);
                if (d < bestD) { bestD = d; best = m; }
            }
            if (best == null) return;
            Vector2 diff = best.Center + offset - hero.Position - new Vector2(0f, 4f);
            float range = hero.Class.Ranged ? 80f : 24f;
            bool horizontal = Mathf.Abs(diff.x) >= Mathf.Abs(diff.y);
            float along = horizontal ? diff.x : diff.y, across = horizontal ? diff.y : diff.x;
            if (Mathf.Abs(across) > 5f) { if (horizontal) move.y = Mathf.Sign(across); else move.x = Mathf.Sign(across); }
            else if (Mathf.Abs(along) > range) { if (horizontal) move.x = Mathf.Sign(along); else move.y = Mathf.Sign(along); }
            else
            {
                attack = true; // keep the direction toward the target held so the hero faces it when the swing starts
                if (horizontal) move.x = Mathf.Sign(along); else move.y = Mathf.Sign(along);
            }
        }
    }
}
