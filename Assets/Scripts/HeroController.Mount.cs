using UnityEngine;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace ZenoniaProto
{
    /// <summary>
    /// Rideable mounts (05/12/2026, MountRules): C = mount / dismount the PICKED mount, Shift+C = next OWNED mount (PlayerState.Mounts, 06/12: the boar is free, Galebeak / Stag cost gold, the 4 premium ones Star Gem; ownership is
    /// account data, bought in the Mount Shop, MountShopWindow; the pick is saved with the character), on the local offline hero. While riding: seated rider (painted "ride" body) on the seat (HeroRenderer.Mount.cs), 4-direction view (the 8-way view snaps to the nearest cardinal),
    /// +MountDef.SpeedBonus move speed. Attacking, casting, dashing, getting hit, dying or a portal ends the ride (MountRules.BreaksRide).
    /// Online (protocol 41): C sets MountWanted, which InputSampler sends as InputBits.Mounted in every frame; the predicted hero and the server's hero both ride in StepMount
    /// (ownership checked against the account, same speed and break rules), and the server tells the others with NetAppearance.MountId (ProxyMount).
    /// </summary>
    public partial class HeroController
    {
        MountDef riding;
        float remountMs;
        int mountDir8 = 0;
        bool mountArgRead;

        /// <summary>The mount ridden now, or null on foot.</summary>
        public MountDef Riding { get { return riding; } }
        float MountSpeedFactor { get { return (float)MountRules.SpeedMul(riding); } }

        /// <summary>Local hero online: the player asks to ride; InputSampler puts it in every input frame as InputBits.Mounted (held).</summary>
        public bool MountWanted;
        /// <summary>Server side: what this hero rides, for everyone else (NetAppearance.MountId = MountRules.All index + 1, 0 = on foot).</summary>
        [System.NonSerialized] public byte NetMountId;

        /// <summary>Starts riding mount `index` (wrapping) or gets off (index &lt; 0). Screenshot / debug tooling (`--mount N`) and the key.</summary>
        public void SetMount(int index)
        {
            if (index < 0) { Dismount(false); return; }
            Ride(MountRules.At(index));
        }

        /// <summary>
        /// Starts riding `m` (no ownership check: the caller picked an owned mount, or a capture run forces one). The server's hero has no view: only the rules (speed) apply there.
        /// False = refused (no seated art for this class).
        /// </summary>
        bool Ride(MountDef m)
        {
            if (m == null) return false;
            if (view != null)
            {
                if (MountSet.For(m) == null) return false;
                if (!view.CanRide) { if (this == Instance) NotificationToast.ShowLine("Mount: no seated art for this class yet", new Color(1f, 0.85f, 0.5f)); return false; }
            }
            if (riding != m) combo.Reset();
            riding = m;
            mountDir8 = MountRules.SnapDir8(Dir8Util.FromCardinal(facing), mountDir8);
            PublishMount();
            return true;
        }

        /// <summary>Mount Shop "Equip" / buy: a riding local hero swaps straight to the newly picked mount.</summary>
        public void OnMountPicked(MountDef m)
        {
            if (riding != null && m != null && m != riding) Ride(m);
        }

        void Dismount(bool forced)
        {
            MountWanted = false;
            if (riding == null) return;
            riding = null;
            if (forced) remountMs = MountRules.RemountCooldownMs;
            if (view != null) { view.HideMount(); view.HideHeldGear = false; view.ForceScreenRow = -1; }
            PublishMount();
        }

        /// <summary>The server tells everyone nearby which mount this hero rides (appearance event) when it changes.</summary>
        void PublishMount()
        {
            if (!NetMode.IsServerSide) return;
            byte id = riding == null ? (byte)0 : (byte)(MountRules.IndexOf(riding.Id) + 1);
            if (id == NetMountId) return;
            NetMountId = id;
            NetEventBus.Appearance(this);
        }

        /// <summary>Client: a replicated hero (proxy) shows what the server says it rides. No rules here, the server breaks rides.</summary>
        public void ProxyMount(byte mountId)
        {
            MountDef m = mountId == 0 ? null : MountRules.At(mountId - 1);
            if (m == riding) return;
            if (m == null) { Dismount(false); return; }
            if (view != null && (!view.CanRide || MountSet.For(m) == null)) return;
            riding = m;
            mountDir8 = MountRules.SnapDir8(Dir8Util.FromCardinal(facing), mountDir8);
        }

        /// <summary>
        /// Online, once per fixed input step on the client's predicted hero AND on the server's hero: the frame's Mounted bit says whether to ride. The mount is the hero's own pick,
        /// ridden only when the ACCOUNT owns it (a client cannot ride a mount it never bought); the ride-breaking events and the remount cooldown are the same rules as offline.
        /// </summary>
        void StepMount(bool want)
        {
            if (riding != null && MountRules.BreaksRide(combo.IsAttacking, castLeft > 0f, dashLeft > 0f, hurt > 0f, dead)) Dismount(true);
            PlayerState p = rpg;
            MountDef pick = p != null && p.OwnsMount(p.MountPick) ? p.PickedMount : null;
            if (!want || pick == null) { if (riding != null) Dismount(false); return; }
            if (riding == pick) return;
            if (riding != null) { Ride(pick); return; } // the pick changed meanwhile (shop / Shift+C): swap without getting off
            if (dead || remountMs > 0f || combo.IsAttacking || castLeft > 0f || dashLeft > 0f) return;
            if (!Ride(pick) && this == Instance) MountWanted = false; // no seated art: stop asking every step
        }

        /// <summary>Every frame before Render: the mount keys (local hero), the ride-breaking events, the remount cooldown.</summary>
        void TickMount(float dtMs)
        {
            remountMs = Mathf.Max(0f, remountMs - dtMs);
            if (proxy) return; // a replicated hero follows the server (ProxyMount)
            if (riding != null && AiMounted == null && MountRules.BreaksRide(combo.IsAttacking, castLeft > 0f, dashLeft > 0f, hurt > 0f, dead)) Dismount(true);
            if (view == null || (AiPressed != null && !predicted) || this != Instance) return;
            if (!mountArgRead) { mountArgRead = true; int n = MountArg(); if (n >= 0 && NetMode.IsOffline) SetMount(n); } // capture runs: --mount N starts riding
            int key = MountKey();
            if (key == 0 || UiWindows.BlocksGameplay) return; // not while a window (the Mount Shop...) or the chat has the keyboard
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            if (!NetMode.IsOffline) { OnlineMountKey(key, p); return; }
            if (key == 2) { MountDef next = p.CycleMount(); if (riding != null) Ride(next); ToastMount(next); return; }
            if (riding != null) { Dismount(false); return; }
            if (dead || remountMs > 0f || combo.IsAttacking || castLeft > 0f || dashLeft > 0f) return;
            Ride(p.PickedMount);
            ToastMount(riding);
        }

        /// <summary>Online: C asks the zone to ride / get off (the Mounted bit of the next frames); Shift+C picks the next owned mount with InvOp.MountPick (the zone stores it).</summary>
        void OnlineMountKey(int key, PlayerState p)
        {
            if (key == 2)
            {
                MountDef next = p.NextOwnedMount(p.MountPick);
                if (next != null && next.Id != p.MountPick) PetActions.Send(InvOp.MountPick, (byte)MountRules.IndexOf(next.Id));
                ToastMount(next);
                return;
            }
            if (MountWanted || riding != null) { MountWanted = false; return; }
            if (dead || remountMs > 0f) return;
            MountWanted = true;
            ToastMount(p.PickedMount);
        }

        static void ToastMount(MountDef m)
        {
            if (m != null) NotificationToast.ShowLine("Mount: " + m.Name + "  (+" + Mathf.RoundToInt((float)m.SpeedBonus * 100f) + "% speed)  [C ride, Shift+C next owned, More > Mounts shop]", new Color(0.75f, 1f, 0.7f));
        }

        /// <summary>Riding: draws the seated rider on the mount in the 4-direction view. Returns false on foot (Render draws as usual).</summary>
        bool RenderMounted(int orderBase, float alpha)
        {
            if (riding == null) return false;
            MountSet set = MountSet.For(riding);
            if (set == null) { Dismount(false); return false; }
            int screen = View25D.ScreenDir8(Dir8Util.FromCardinal(facing), View25D.YawDeg);
            int was = mountDir8;
            mountDir8 = MountRules.SnapDir8(screen, mountDir8);
            int row = MountRules.SheetRow(mountDir8);
            if (mountDir8 != was && MountArg() >= 0) Debug.Log("[ZenoniaProto] mount view: facing " + facing + " screen " + screen + " -> dir8 " + mountDir8 + " row " + row); // capture runs only
            int n = Mathf.Max(1, set.Frames(row));
            bool run = moving || MountRunInPlace();
            int frame = run ? Mathf.FloorToInt((moving ? animTimer : Time.time * 1000f) / (MountRunCycleMs / n)) % n : set.IdleFrame(row);
            view.HideHeldGear = true;
            view.ForceScreenRow = mountDir8;
            view.Show("ride", facing, 0, orderBase, alpha); // the seated body (legs astride), head / hair layers as usual
            view.Lean(false, facing, GameClock.Dt);
            view.ShowMount(set, row, frame, mountDir8, orderBase, alpha);
            if (riding.IsPremium) MountAura(set, row, frame, run, orderBase, alpha);
            return true;
        }

        const float MountRunCycleMs = 480f;   // one 4-frame run loop

        /// <summary>Premium shop mount aura: element shape (MountAuraKind) + colours (body, core): solar gold-red embers, frost cobalt shards, storm electric-blue bolts, void purple swirls.</summary>
        void MountAura(MountSet set, int row, int frame, bool run, int orderBase, float alpha)
        {
            Color tint, core;
            MountAuraKind kind;
            switch (riding.Id)
            {
                case "frostfang": kind = MountAuraKind.Frost; tint = new Color32(0x4E, 0x9C, 0xF0, 0xFF); core = new Color32(0xF2, 0xFB, 0xFF, 0xFF); break;
                case "drake": kind = MountAuraKind.Storm; tint = new Color32(0x5C, 0xA8, 0xFF, 0xFF); core = new Color32(0xE6, 0xF6, 0xFF, 0xFF); break;
                case "kirin": kind = MountAuraKind.Void; tint = new Color32(0xB0, 0x7C, 0xF0, 0xFF); core = new Color32(0xF4, 0xE6, 0xFF, 0xFF); break;
                default: kind = MountAuraKind.Solar; tint = new Color32(0xE8, 0x50, 0x24, 0xFF); core = new Color32(0xFF, 0xC4, 0x4A, 0xFF); break; // leon: solar ember
            }
            float rate = (object)this == (object)LocalPlayer.Hero ? 1f : 0.3f;
            view.MountAura(set, row, frame, kind, core, tint, run, rate, orderBase, alpha);
        }

        static int runInPlace = -1;
        /// <summary>`--mount-moving` (test builds, aura captures): the ridden mount plays its run cycle and moving aura while standing.</summary>
        static bool MountRunInPlace()
        {
            if (runInPlace < 0) runInPlace = !ReleaseBuild.IsRelease && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--mount-moving") >= 0 ? 1 : 0;
            return runInPlace == 1;
        }

        /// <summary>`--mount N` on the command line (test builds): ride mount N from the start; -1 when absent.</summary>
        static int MountArg()
        {
            if (ReleaseBuild.IsRelease) return -1;
            string[] a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "--mount"), n;
            return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out n) ? n : -1;
        }

        /// <summary>1 = C (ride / get off), 2 = Shift+C (next mount), 0 = none. Test-build key like H / X: off in a release.</summary>
        static int MountKey()
        {
            if (ReleaseBuild.IsRelease) return 0;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!Input.GetKeyDown(KeyCode.C)) return 0;
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 2 : 1;
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null || !kb[Key.C].wasPressedThisFrame) return 0;
            return kb.shiftKey.isPressed ? 2 : 1;
#else
            return 0;
#endif
        }
    }
}
