using System;

namespace ZenoniaProto.Rpg
{
    /// <summary>How a mount is got: Free = always owned (boar), Gold = bought once with hero gold, StarGem = bought once with Star Gem (online only, server-api prices).</summary>
    public enum MountCurrency { Free, Gold, StarGem }

    /// <summary>One rideable mount (docs/reference/mounts/mount-designs-chatgpt.txt, concept v4). Folder = Sprites/mounts/&lt;Folder&gt;/run + Data/mounts/&lt;Folder&gt;.</summary>
    public sealed class MountDef
    {
        public readonly string Id, Name, Folder;
        public readonly MountCurrency Currency;
        /// <summary>Gold price (Currency Gold), the Star Gem price (Currency StarGem, StarGemCatalog = the server catalog), 0 when free.</summary>
        public readonly int Price;
        /// <summary>Move speed while riding: +this share of the hero's speed (MountRules.NormalSpeedBonus / PremiumSpeedBonus).</summary>
        public double SpeedBonus { get { return Currency == MountCurrency.StarGem ? MountRules.PremiumSpeedBonus : MountRules.NormalSpeedBonus; } }
        /// <summary>Premium (Star Gem) mounts get the gold / frost aura motes while ridden (HeroRenderer.MountAura) and are a bit faster.</summary>
        public bool IsPremium { get { return Currency == MountCurrency.StarGem; } }

        public MountDef(string id, string name, string folder, MountCurrency currency, int price = 0)
        {
            Id = id; Name = name; Folder = folder; Currency = currency; Price = price;
        }
    }

    /// <summary>
    /// Engine-free mount rules (05/12/2026, user: "pet thì chỉ cần đi 4 hướng thôi 8 hướng phức tạp quá"): the mount table, the speed while riding,
    /// what ends a ride, and the 4-direction view (an 8-way view direction snaps to the nearest of down / right / up / left).
    /// Policy (chosen 05/12): attacking, casting a skill, dashing, getting hit, dying or changing map dismounts; after a forced dismount the
    /// hero cannot remount for RemountCooldownMs. Ownership is ACCOUNT data (AccountState.mounts, AccountMounts); the pick is per hero (SaveData.mountPick).
    /// </summary>
    public static class MountRules
    {
        public const int RemountCooldownMs = 800;

        /// <summary>Speed bonus while riding (user 06/12): normal mounts +30 %, premium Star Gem mounts +40 % (= 7.7 % faster than a normal one, "nhanh hơn một chút").</summary>
        public const double NormalSpeedBonus = 0.30, PremiumSpeedBonus = 0.40;

        /// <summary>Gold price of Galebeak Runner ("gà") and Moonblossom Stag ("hươu"), user 06/12. Needs balancing against gold per hour at Lv25-60.</summary>
        public const int GoldMountPrice = 50000;

        /// <summary>
        /// The boar is free; Galebeak and Stag cost gold (account-bound, bought once); the four premium shop mounts (05/12, ChatGPT "Legendary Premium Collection":
        /// docs/reference/mounts/shop-mounts-lineup4-chatgpt-*.png) cost Star Gem, priced by StarGemCatalog (= server-api gem-shop-catalog.json, the server decides).
        /// </summary>
        /// <summary>
        /// 24/12/2026 user: "bỏ dàn thú hiện tại ra khỏi trong mount và thay con unikorn mới vào": the only mount is the shared Aurora Unicorn,
        /// free and owned by everyone (index 0 = network id 1; the zone server shares this table, rebuild it with the client).
        /// The old lineup stays in <see cref="Legacy"/> (art + data still in Resources), not listed anywhere. server-api keeps its old ids
        /// (accounts that own them stay valid; the client simply drops unknown ids, AccountMounts).
        /// </summary>
        public static readonly MountDef[] All =
        {
            new MountDef("aurora", "Aurora Unicorn", "aurora-unicorn", MountCurrency.Free),
        };

        /// <summary>The mount lineup before 24/12/2026 (boar, gold and Star Gem mounts), kept for reference / rollback only.</summary>
        public static readonly MountDef[] Legacy =
        {
            new MountDef("boar", "Brambleback Boar", "brambleback-boar", MountCurrency.Free),
            new MountDef("galebeak", "Galebeak Runner", "galebeak-runner", MountCurrency.Gold, GoldMountPrice),
            new MountDef("stag", "Moonblossom Stag", "moonblossom-stag", MountCurrency.Gold, GoldMountPrice),
            new MountDef("leon", "Imperius Leon", "imperius-leon", MountCurrency.StarGem, StarGemCatalog.PriceOf("leon")),
            new MountDef("frostfang", "Frostfang Sovereign", "frostfang-sovereign", MountCurrency.StarGem, StarGemCatalog.PriceOf("frostfang")),
            new MountDef("drake", "Stormwing Drake", "stormwing-drake", MountCurrency.StarGem, StarGemCatalog.PriceOf("drake")),
            new MountDef("kirin", "Voidfang Kirin", "voidfang-kirin", MountCurrency.StarGem, StarGemCatalog.PriceOf("kirin")),
        };

        /// <summary>The free mount every hero owns from the start (and rides when nothing else is picked).</summary>
        public const string DefaultId = "aurora";

        /// <summary>The mount with this id, or null.</summary>
        public static MountDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (MountDef m in All) if (m.Id == id) return m;
            return null;
        }

        /// <summary>Index of `id` in All, -1 when unknown.</summary>
        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
            return -1;
        }

        /// <summary>The mount at a (wrapping) index; null when there are none.</summary>
        public static MountDef At(int index)
        {
            if (All.Length == 0) return null;
            return All[((index % All.Length) + All.Length) % All.Length];
        }

        /// <summary>Speed multiplier while riding `m` (1 on foot).</summary>
        public static double SpeedMul(MountDef m) { return m == null ? 1.0 : 1.0 + Math.Max(0.0, m.SpeedBonus); }

        /// <summary>
        /// Dir8 view row (0 down, 1 down-right, 2 right, 3 up-right, 4 up, 5 up-left, 6 left, 7 down-left) -> the nearest cardinal Dir8 row (0, 2, 4, 6).
        /// A diagonal keeps `previous` when that is one of its two cardinals (no flicker while sliding along a wall), else it takes the side view.
        /// </summary>
        public static int SnapDir8(int dir8, int previous)
        {
            int d = ((dir8 % 8) + 8) % 8;
            if ((d & 1) == 0) return d;
            int a = (d + 7) % 8, b = (d + 1) % 8;
            if (previous == a || previous == b) return previous;
            return a == 2 || a == 6 ? a : b;
        }

        /// <summary>Cardinal Dir8 row (0 down, 2 right, 4 up, 6 left) -> the mount sheet row (0 down, 1 up, 2 left, 3 right).</summary>
        public static int SheetRow(int cardinalDir8)
        {
            switch (((cardinalDir8 % 8) + 8) % 8)
            {
                case 4: return 1;
                case 6: return 2;
                case 2: return 3;
                default: return 0;
            }
        }

        /// <summary>Anything in this list happening to a riding hero ends the ride.</summary>
        public static bool BreaksRide(bool attacking, bool casting, bool dashing, bool hurt, bool dead)
        {
            return attacking || casting || dashing || hurt || dead;
        }
    }
}
