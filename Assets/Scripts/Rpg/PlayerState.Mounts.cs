using System.Collections.Generic;

namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// Mounts of one hero (Mount Shop). OWNERSHIP is account data (AccountState.mounts, AccountMounts: gold mounts bought once for every hero, premium ones with Star Gem; the free
    /// boar always). Only `MountPick` -- the mount C rides -- belongs to the hero (SaveData.mountPick). Shift+C and the shop only pick OWNED mounts. Buying is an account job
    /// (PlayerRpg.ApplyAccountAction MountBuy for gold, server-api gem-shop/buy for Star Gem); the old per-hero SaveData.mounts of the offline prototype is gone (never released).
    /// </summary>
    public sealed partial class PlayerState
    {
        string mountPick = MountRules.DefaultId;

        /// <summary>Id of the mount C rides (always an owned mount).</summary>
        public string MountPick { get { return mountPick; } }

        /// <summary>The mount C rides (never null while the table has a free mount).</summary>
        public MountDef PickedMount { get { return MountRules.Get(mountPick) ?? MountRules.Get(MountRules.DefaultId); } }

        /// <summary>The free mount always; others once the account owns them (Account null in bare rule tests: free only). Unknown ids: false.</summary>
        public bool OwnsMount(string id) { return AccountMounts.Owns(Account, id); }

        /// <summary>Makes owned mount `id` the one C rides. Refused for an unknown or not-owned mount.</summary>
        public ActionResult SelectMount(string id)
        {
            MountDef m = MountRules.Get(id);
            if (m == null) return ActionResult.Fail("Unknown mount");
            if (!OwnsMount(id)) return ActionResult.Fail("Buy " + m.Name + " first");
            mountPick = id;
            return ActionResult.Success(m.Name + " selected");
        }

        /// <summary>The next OWNED mount after `fromId` in table order (wrapping); the first owned one when `fromId` is unknown.</summary>
        public MountDef NextOwnedMount(string fromId)
        {
            int start = MountRules.IndexOf(fromId), n = MountRules.All.Length;
            for (int k = 1; k <= n; k++)
            {
                MountDef m = MountRules.All[((start + k) % n + n) % n];
                if (OwnsMount(m.Id)) return m;
            }
            return null;
        }

        /// <summary>Shift+C: picks the next owned mount and returns it.</summary>
        public MountDef CycleMount()
        {
            MountDef next = NextOwnedMount(mountPick);
            if (next != null) mountPick = next.Id;
            return next;
        }

        /// <summary>From a save: an unknown id falls back to the free mount. Ownership is checked once the account is attached (AttachAccount -> FixMountPick).</summary>
        public void LoadMountPick(string pick) { mountPick = MountRules.Get(pick) != null ? pick : MountRules.DefaultId; }

        /// <summary>A pick the account does not own (account changed elsewhere, edited save) goes back to the free mount.</summary>
        void FixMountPick() { if (!OwnsMount(mountPick)) mountPick = MountRules.DefaultId; }
    }
}
