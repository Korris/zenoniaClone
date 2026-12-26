using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace ZenoniaProto
{
    /// <summary>Either Shift key held (test key combos: Shift+F11 DevReviveKey vs F11 HUD toggle). Was HeroHeadLayer.ShiftHeld.</summary>
    public static class ShiftKey
    {
        public static bool Held()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#elif ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
#else
            return false;
#endif
        }

        /// <summary>Either Ctrl key held (Ctrl+F12 = bloom / FPS since the F12 outline test, InkOutlineTestKey).</summary>
        public static bool CtrlHeld()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
#elif ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;
#else
            return false;
#endif
        }
    }
}
