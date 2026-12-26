#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Temporary A/B test key (24/12/2026, user: "làm chế độ F12 và Shift F12 con mechanic idle ... test thử viền cũ và viền mới cho con thỏ"):
    /// F12 = the new thin "Soft Selective Outline" on the Astral Kin idle ink (global _InkThin = 1, AstralIdleInk.cginc), Shift+F12 = the old thick
    /// brown ink (0, the default). Bloom and the FPS readout moved to Ctrl+F12 meanwhile. Ticked by FeelHotkeys.
    /// </summary>
    public static class InkOutlineTestKey
    {
        static readonly int InkThin = Shader.PropertyToID("_InkThin");
        public static bool Thin { get; private set; }

        static bool F12Down()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F12);
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && kb[Key.F12].wasPressedThisFrame;
#else
            return false;
#endif
        }

        static bool argChecked;

        public static void Tick()
        {
            if (!argChecked)      // captures: --ink-thin starts in the new mode (F12 can't be pressed in a --shots run)
            {
                argChecked = true;
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--ink-thin") >= 0) { Thin = true; Shader.SetGlobalFloat(InkThin, 1f); }
            }
            if (!F12Down() || ShiftKey.CtrlHeld()) return;
            Thin = !ShiftKey.Held();
            Shader.SetGlobalFloat(InkThin, Thin ? 1f : 0f);
            Debug.Log("[ZenoniaProto] idle ink outline: " + (Thin ? "NEW thin (F12)" : "OLD thick (Shift+F12)"));
        }
    }
}
