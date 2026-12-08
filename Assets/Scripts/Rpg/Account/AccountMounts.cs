using System.Collections.Generic;
using System.Globalization;

namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// Account-side mount ownership (phase 00 of plans/261206-1545-star-gem-premium-currency-mount-shop), engine-free. Mounts belong to the ACCOUNT: one buy serves every hero.
    /// Gold mounts (galebeak, stag) are bought with the hero's gold like a pet (Buy; GoldDelta tells PlayerRpg what to take once the account is stored). Premium mounts are NOT
    /// bought here: only server-api's gem-shop/buy adds them (it takes the Star Gem in the same transaction); `Owns` just reads the list. The free boar is never listed.
    /// </summary>
    public static class AccountMounts
    {
        public const int MaxMounts = 8; // far above the table

        /// <summary>The free mount, or any id in the account list.</summary>
        public static bool Owns(AccountState a, string id)
        {
            MountDef m = MountRules.Get(id);
            if (m == null) return false;
            return m.Currency == MountCurrency.Free || (a != null && a.mounts != null && a.mounts.Contains(id));
        }

        /// <summary>Buys a GOLD mount once per account. Refused (nothing changes) for an unknown, free or premium mount, one already owned, or too little gold.</summary>
        public static AccountPets.Outcome Buy(AccountState a, MountDef m, int gold)
        {
            if (m == null) return AccountPets.Outcome.Fail("Unknown mount");
            if (m.Currency == MountCurrency.Free) return AccountPets.Outcome.Fail(m.Name + " is free and already yours");
            if (m.Currency == MountCurrency.StarGem) return AccountPets.Outcome.Fail(m.Name + " is sold for Star Gem");
            if (Owns(a, m.Id)) return AccountPets.Outcome.Fail("You already own " + m.Name);
            if (gold < m.Price) return AccountPets.Outcome.Fail("Not enough gold: " + m.Name + " costs " + m.Price.ToString("N0", CultureInfo.InvariantCulture) + " G (you have " + gold.ToString("N0", CultureInfo.InvariantCulture) + " G)");
            if (a.mounts.Count >= MaxMounts) return AccountPets.Outcome.Fail("Too many mounts");
            a.mounts.Add(m.Id);
            return AccountPets.Outcome.Ok(m.Name + " unlocked for every hero. Press C to ride", -m.Price);
        }

        /// <summary>Never trust raw JSON: keeps known NON-free mount ids once each, at most MaxMounts.</summary>
        public static List<string> Sanitize(List<string> raw)
        {
            var list = new List<string>();
            if (raw == null) return list;
            foreach (string id in raw)
            {
                MountDef m = MountRules.Get(id);
                if (m != null && m.Currency != MountCurrency.Free && !list.Contains(id) && list.Count < MaxMounts) list.Add(id);
            }
            return list;
        }
    }
}
