using System;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Test resources on start, read from Assets/Resources/Data/dev-start.json (edit the numbers, save, press Play).
    /// Player builds read dev-start.json placed next to Zenonia.exe instead (see ReadJson).
    /// Every time a class is loaded or created, its upgrade stones / gold / potions are topped UP to these values (never lowered),
    /// so enhancing can be tested right away. Test builds always read it; release builds never do.
    /// </summary>
    [Serializable]
    public class DevStartConfig
    {
        public bool enabled = true;
        public int upgradeStones, gold, hpPotions, mpPotions;
        public int level; // 0 = keep; otherwise the character is raised to this level (skill tests need SP), never lowered
        public int offhandPlus = -1; // -1 = keep; otherwise the worn offhand is set to this enhance level (second-weapon captures / tests)
        public int skillPointBonus; // extra SP on top of the level (SP is level - ranks, so the level cap alone cannot give more)
        public bool noCooldowns; // skills start no cooldown (the cast lock still applies)
        public bool noMpCost; // skills cost no MP
        public bool allSkills; // learn every skill as far as the SP allow (8 skills x rank 10 = 80 SP: Lv 60 + 20 bonus, or Lv 80+ alone since MaxLevel 90)
        public bool allWeapons; // every art tier of the class's weapon and offhand (epic, +0 so stones stay testable); the best ones are worn on the first grant
        public bool allPets; // every pet unlocked for the (offline) account
        public bool testIdleDownOnly; // TEST (12/12): frostSlime / spectralWolf / Warrior palette-test skin always draw idle-down (DevStartConfig.TestIdleDownOnly); also `--test-idle-down-only`
        public bool freezeMonsters; // TEST (12/12): monsters stand idle facing down (no wander / chase / attack); also `--freeze-monsters`. Art review of idle-down redraws
        public bool allGear; // an epic helmet / armor / gloves / boots of the hero's level, worn (with allWeapons = fully geared)
        public int gearPlus = -1; // -1 = keep; otherwise every worn piece is set to this enhance level
        public float cameraViewHeight; // TEST: world units the camera shows top to bottom (0 = GameConfig.ViewHeightUnits, 216); smaller = closer, bigger hero
        public float heroScale;        // TEST: heroes in the world drawn this much larger, body + gear + enhance effect (0 or 1 = normal); hitboxes unchanged
        public string startClass;      // TEST (13/12): offline start straight into this class's save / a new hero ("warrior"), skipping the character list; "" = normal
        public string startMap;        // TEST (28/11): offline start map like `--map` (e.g. "frost-hollow"; pre-Taurus maps also turn on --legacy-maps); "" = normal start
        public string cryoFistStyle;   // TEST (10/12): Cryo Punch flying fist render "glass" (Absolute Frost painted glass) / "hybrid" (approved V2); "" = glass; `--cryo-fist` wins
        public float timeOfDay = -1f;  // TEST (07/12): day / night start hour 0-24 like `--time` (-1 = the shared real-time hour); DayNightTime
        public float timeSpeed = 1f;   // TEST (07/12): day / night pace like `--time-speed` (1 = normal, 0 = frozen at timeOfDay)

        static DevStartConfig visual;
        static bool visualRead;

        /// <summary>dev-start.json parsed once for the visual test switches (null in release builds or when missing / disabled).</summary>
        static DevStartConfig Visual()
        {
            if (visualRead) return visual;
            visualRead = true;
            try
            {
                string json = ReadJson();
                DevStartConfig c = json != null ? JsonUtility.FromJson<DevStartConfig>(json) : null;
                visual = c != null && c.enabled ? c : null;
            }
            catch (Exception e) { Debug.LogWarning("[ZenoniaProto] dev-start.json ignored: " + e.Message); }
            return visual;
        }

        /// <summary>Camera view height for this test build: dev-start.json cameraViewHeight when set, else GameConfig.ViewHeightUnits.</summary>
        public static float CameraViewHeight()
        {
            DevStartConfig c = Visual();
            return c != null && c.cameraViewHeight > 0f ? Mathf.Clamp(c.cameraViewHeight, 60f, 320f) : MapUnitScale.ViewHeight; // per-map default (Sunshore v2 closer: MapUnitScale)
        }

        /// <summary>True when dev-start.json sets cameraViewHeight: that test zoom owns the camera size (no mouse-wheel zoom).</summary>
        public static bool HasCameraViewHeight() { DevStartConfig c = Visual(); return c != null && c.cameraViewHeight > 0f; }

        /// <summary>Drawing scale of heroes in the world for this test build: dev-start.json heroScale when set, else 1.</summary>
        public static float HeroScale()
        {
            DevStartConfig c = Visual();
            return c != null && c.heroScale > 0f ? Mathf.Clamp(c.heroScale, 0.5f, 2f) : 1f;
        }

        /// <summary>dev-start.json timeOfDay / timeSpeed (-1 / 1 when unset): the day / night test clock when the command line has no --time / --time-speed.</summary>
        public static void DayNightOverride(out float hour, out float speed)
        {
            DevStartConfig c = Visual();
            hour = c != null ? c.timeOfDay : -1f;
            speed = c != null ? c.timeSpeed : 1f;
        }

        /// <summary>dev-start.json startMap (trimmed), or null when unset: Bootstrap treats it as `--map &lt;startMap&gt;` when the command line names no map.</summary>
        public static string StartMap()
        {
            DevStartConfig c = Visual();
            return c != null && !string.IsNullOrEmpty(c.startMap) && c.startMap.Trim().Length > 0 ? c.startMap.Trim() : null;
        }

        /// <summary>dev-start.json startClass ("warrior", "wizard", ... or the class name): offline start goes straight into that class (GameSession), no character list.</summary>
        public static bool StartClass(out HeroClass id)
        {
            id = HeroClass.Warrior;
            DevStartConfig c = Visual();
            string s = c != null && c.startClass != null ? c.startClass.Trim() : "";
            if (s.Length == 0) return false;
            for (int i = 0; i < HeroClassDef.All.Length; i++)
            {
                HeroClassDef d = HeroClassDef.All[i];
                if (string.Equals(d.Name, s, System.StringComparison.OrdinalIgnoreCase) || string.Equals(d.Id.ToString(), s, System.StringComparison.OrdinalIgnoreCase))
                { id = d.Id; return true; }
            }
            Debug.LogWarning("[ZenoniaProto] dev-start startClass '" + s + "' is not a class");
            return false;
        }

        static int idleDownOnlyCached = -1;

        /// <summary>TEST (12/12/2026, idle-down art review): `--test-idle-down-only` or dev-start.json testIdleDownOnly. frostSlime, spectralWolf
        /// and the Warrior palette-test skin always draw their idle-DOWN frame (every state, direction and anim; AI / combat unchanged).
        /// Never in a release build; default off.</summary>
        public static bool TestIdleDownOnly()
        {
            if (idleDownOnlyCached >= 0) return idleDownOnlyCached == 1;
            bool on = !ReleaseBuild.IsRelease && Array.IndexOf(Environment.GetCommandLineArgs(), "--test-idle-down-only") >= 0;
            if (!on) { DevStartConfig c = Visual(); on = c != null && c.testIdleDownOnly; }
            idleDownOnlyCached = on ? 1 : 0;
            return on;
        }

        static int freezeMonstersCached = -1;

        /// <summary>TEST (12/12/2026, idle-down art review): true = every locally simulated monster stands idle facing down (Monster.Think),
        /// from `--freeze-monsters` or dev-start.json freezeMonsters; never in a release build. Default off = normal AI.</summary>
        public static bool FreezeMonsters()
        {
            if (freezeMonstersCached >= 0) return freezeMonstersCached == 1;
            bool on = !ReleaseBuild.IsRelease && Array.IndexOf(Environment.GetCommandLineArgs(), "--freeze-monsters") >= 0;
            if (!on) { DevStartConfig c = Visual(); on = c != null && c.freezeMonsters; }
            freezeMonstersCached = on ? 1 : 0;
            return on;
        }

        static int cryoFistGlass = -1;

        /// <summary>TEST (10/12, user: "cái đấm xài shader glass cho giống skill Absolute Frost thử xem"): true = the Cryo Punch flying fist renders
        /// as Absolute Frost painted glass, false = the approved HYBRID V2. `--cryo-fist glass|hybrid` wins over dev-start.json cryoFistStyle; default glass.</summary>
        public static bool CryoFistGlass()
        {
            if (cryoFistGlass >= 0) return cryoFistGlass == 1;
            string style = null;
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--cryo-fist");
            if (!ReleaseBuild.IsRelease && i >= 0 && i + 1 < a.Length) style = a[i + 1];
            if (string.IsNullOrEmpty(style)) { DevStartConfig c = Visual(); if (c != null) style = c.cryoFistStyle; }
            cryoFistGlass = style != null && style.Trim().ToLowerInvariant() == "hybrid" ? 0 : 1;
            return cryoFistGlass == 1;
        }

        /// <summary>Call before a save is restored: loading trims ranks above the SP budget, so the bonus must already count.</summary>
        public static void ApplySkillBonus()
        {
            string json = ReadJson();
            DevStartConfig c = null;
            try { if (json != null) c = JsonUtility.FromJson<DevStartConfig>(json); }
            catch (Exception e) { Debug.LogWarning("[ZenoniaProto] dev-start.json ignored: " + e.Message); }
            SkillRanks.DevBonus = c != null && c.enabled ? Mathf.Max(0, c.skillPointBonus) : 0;
            SkillRanks.DevUnlockAll = c != null && c.enabled && c.allSkills;
            SkillCooldowns.DevNone = c != null && c.enabled && c.noCooldowns;
            SkillCooldowns.DevFreeMp = c != null && c.enabled && c.noMpCost;
        }

        /// <summary>
        /// A dev-start.json next to the player executable (testers drop it there) wins; otherwise the bundled Resources copy.
        /// Every test build reads it, development or not; only a release build (ReleaseBuild.IsRelease) ignores both.
        /// </summary>
        static string ReadJson()
        {
            if (ReleaseBuild.IsRelease) return null; // neither the bundled copy nor one dropped beside the exe
            try
            {
                string beside = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath) ?? ".", "dev-start.json");
                if (!Application.isEditor && System.IO.File.Exists(beside)) return System.IO.File.ReadAllText(beside);
            }
            catch (Exception e) { Debug.LogWarning("[ZenoniaProto] dev-start.json next to the game unreadable: " + e.Message); }
            var asset = Resources.Load<TextAsset>("Data/dev-start");
            return asset != null ? asset.text : null;
        }

        /// <summary>Spends every free SP through the normal learn path, pass after pass so prerequisites settle. Needs level + skillPointBonus for the ranks wanted.</summary>
        static void LearnAllSkills(PlayerState p)
        {
            bool learned = true;
            while (learned)
            {
                learned = false;
                for (int i = 0; i < SkillDef.PerClass; i++) learned |= p.LearnSkill(i) == LearnResult.Ok;
            }
        }

        /// <summary>One epic per art tier (0-9, item level = tier x 10). Fixed uids, so a reload does not grant them again.</summary>
        static void GrantAllWeapons(PlayerState p)
        {
            const int Tiers = 10;
            foreach (string slot in new[] { Slots.Weapon, Slots.Offhand })
            {
                if (slot == Slots.Offhand && Rpg.RpgClasses.IsTwoHanded(p.ClassId)) continue; // two-handed Warrior: no offhand to grant
                Item best = null;
                for (int tier = 0; tier < Tiers; tier++)
                {
                    string uid = "dev-" + slot + "-" + tier;
                    Item worn = p.GetEquipped(slot);
                    if (p.Inventory.Exists(i => i.uid == uid) || (worn != null && worn.uid == uid)) continue;
                    Item item = ItemFactory.Generate(RpgRandom.Default, Mathf.Max(1, tier * 10), slot, "epic", p.ClassId);
                    item.uid = uid;
                    if (!p.AddToInventory(item)) { Debug.LogWarning("[ZenoniaProto] dev-start: bag full, " + uid + " not granted"); break; }
                    best = item;
                }
                if (best != null) p.Equip(best);
            }
        }

        /// <summary>One epic piece per armor slot at the hero's level, worn. Fixed uids, so a reload does not grant them again.</summary>
        static void GrantAllGear(PlayerState p)
        {
            foreach (string slot in new[] { Slots.Helmet, Slots.Armor, Slots.Gloves, Slots.Boots })
            {
                string uid = "dev-gear-" + slot + "-" + p.Level;
                Item worn = p.GetEquipped(slot);
                if (p.Inventory.Exists(i => i.uid == uid) || (worn != null && worn.uid == uid)) continue;
                Item item = ItemFactory.Generate(RpgRandom.Default, Mathf.Max(1, p.Level), slot, "epic", p.ClassId);
                item.uid = uid;
                ActionResult r = p.Equip(item); // straight onto the hero: the bag is usually full of the allWeapons tiers
                if (!r.Ok) Debug.LogWarning("[ZenoniaProto] dev-start: " + uid + " not worn: " + r.Text);
            }
        }
        static bool allPetsPending;

        /// <summary>dev-start "allPets": unlocks every pet for the account (offline account file) once it is attached. No-op when not asked.</summary>
        public static void GrantPets(PlayerRpg owner)
        {
            if (!allPetsPending || owner == null || owner.Account == null) return;
            allPetsPending = false;
            owner.Account.Run("dev-pets", a =>
            {
                bool any = false;
                foreach (PetDef d in PetConfig.All) if (!a.OwnsPet(d.Id)) { a.pets.Add(new OwnedPet { id = d.Id, stars = 1 }); any = true; }
                return any ? ActionResult.Success("") : ActionResult.Fail("");
            }, r => owner.State.AttachAccount(owner.Account.Live));
        }

        public static void Apply(PlayerState p)
        {
            if (p == null) return;
            string json = ReadJson();
            if (json == null) return;
            DevStartConfig c;
            try { c = JsonUtility.FromJson<DevStartConfig>(json); }
            catch (Exception e) { Debug.LogWarning("[ZenoniaProto] dev-start.json ignored: " + e.Message); return; }
            if (c == null || !c.enabled) return;
            p.UpgradeStone = Mathf.Clamp(Mathf.Max(p.UpgradeStone, c.upgradeStones), 0, PlayerState.MaxStones);
            p.Gold = Mathf.Max(p.Gold, c.gold);
            p.HpPotions = Mathf.Max(p.HpPotions, c.hpPotions);
            p.MpPotions = Mathf.Max(p.MpPotions, c.mpPotions);
            if (c.level > p.Level)
            {
                p.Level = Mathf.Min(c.level, Leveling.MaxLevel);
                p.Exp = 0;
                p.RecomputeStats();
                p.Hp = p.MaxHp; p.Mp = p.MaxMp;
            }
            if (c.allSkills) LearnAllSkills(p);
            if (c.allGear) { GrantAllGear(p); p.Hp = p.MaxHp; p.Mp = p.MaxMp; } // before the weapons: they can fill the bag
            if (c.allWeapons) { GrantAllWeapons(p); p.Hp = p.MaxHp; p.Mp = p.MaxMp; }
            if (c.gearPlus >= 0)
            {
                foreach (string slot in Slots.Generated)
                {
                    Item worn = p.GetEquipped(slot);
                    if (worn != null) worn.enhance = Mathf.Clamp(c.gearPlus, 0, EnhanceConfig.MaxEnhance);
                }
                p.RecomputeStats();
                p.Hp = p.MaxHp; p.Mp = p.MaxMp;
            }
            allPetsPending = c.allPets; // account pets: granted by GrantPets once RpgSession has attached the account
            Item off = p.GetEquipped(Slots.Offhand);
            if (c.offhandPlus >= 0 && off != null) { off.enhance = Mathf.Clamp(c.offhandPlus, 0, EnhanceConfig.MaxEnhance); p.RecomputeStats(); }
            Debug.Log("[ZenoniaProto] dev-start: stones " + p.UpgradeStone + ", gold " + p.Gold + ", potions " + p.HpPotions + "/" + p.MpPotions);
        }
    }
}
