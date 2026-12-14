#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
using System;
using UnityEngine;

namespace ZenoniaProto
{
    public enum GameKey
    {
        Up, Down, Left, Right, Attack, Dash, TierUp, TierDown, Enhance, Bloom, Fx,
        Class1, Class2, Class3,   // class select screen (1 / 2 / 3)
        Switch1, Switch2, Switch3, // in-game class switch (F1 / F2 / F3)
        SolidDebug,                // F9: tint the solid tiles
        Class4, Class5,            // class select screen (4 / 5)
        Switch4, Switch5,          // in-game class switch (F4 / F5)
        Skill,                     // alias of the primary skill (bots, debug tools); the L key is SlotKey2
        Inventory,                 // B: inventory / equipment panel
        HpPotion, MpPotion,        // 1 / 2 in game (the same keys pick a class on the select screen)
        Close,                     // Esc: close a panel
        TouchToggle,               // F7: show / hide the on-screen D-pad + buttons
        DebugHudToggle,            // F8: show / hide the debug HUD (skill line, FPS, key help)
        Interact,                  // E: talk to a nearby NPC / advance a dialogue (UiWindows)
        Chat,                      // Enter: focus the chat input / confirm a dialogue step (UiWindows)
        SkillPage,                 // Tab: next page of the touch skill magazine
        SkillTree,                 // T: skill tree window
        Skill1, Skill2, Skill3, Skill4, Skill5, Skill6, Skill7, Skill8, // tree skill 1-8 (touch magazine taps, bots, resolved slot keys); no physical key
        SlotKey1, SlotKey2, SlotKey3, // U / I(L) / O: the three visible magazine slots of the current page (Dash or a skill)
        Class6, Switch6,           // Fighter: class select screen (6), in-game class switch (F11)
        PetWindow, PetGacha,       // P: Pet Companion window, G: pet gacha window
        Quests,                    // N: quest list (read by the Adventure Paper HUD only, TouchControls.Paper.cs)
        AutoToggle,                // V: Auto-battle on / off (AutoBattle)
        WorldMap,                  // M: the big map window (WorldMapWindow)
        Class7, Switch7            // Archer: class select screen (7), in-game class switch (F6; the bloom toggle moved to F12, user 01/12/2026)
    }

    /// <summary>
    /// Keyboard abstraction that works whichever Active Input Handling the project ends up with
    /// (legacy Input Manager preferred; falls back to the Input System package when legacy is disabled).
    /// Bot* hooks let the screenshot demo (DebugCapture) drive the hero without a keyboard; the on-screen TouchControls (D-pad + buttons)
    /// feed the same keys.
    /// </summary>
    public static partial class InputAdapter
    {
        public static Func<GameKey, bool> BotHeld, BotPressed;
#if ENABLE_LEGACY_INPUT_MANAGER
        static readonly KeyCode[][] Map =
        {
            new[] { KeyCode.W, KeyCode.UpArrow },
            new[] { KeyCode.S, KeyCode.DownArrow },
            new[] { KeyCode.A, KeyCode.LeftArrow },
            new[] { KeyCode.D, KeyCode.RightArrow },
            new[] { KeyCode.J, KeyCode.Space },
            new[] { KeyCode.K }, // Dash (Shift removed 04/12/2026, user: "bỏ nút shift là dash đi")
            new[] { KeyCode.E, KeyCode.X }, // TierUp (debug gear look: weapon + armour outfit)
            new[] { KeyCode.Q, KeyCode.Z }, // TierDown
            new[] { KeyCode.R },
            new[] { KeyCode.F12 }, // Bloom toggle (F6 is the Archer switch since 01/12/2026)
            new[] { KeyCode.F },
            new[] { KeyCode.Alpha1, KeyCode.Keypad1 },
            new[] { KeyCode.Alpha2, KeyCode.Keypad2 },
            new[] { KeyCode.Alpha3, KeyCode.Keypad3 },
            new[] { KeyCode.F1 },
            new[] { KeyCode.F2 },
            new[] { KeyCode.F3 },
            new[] { KeyCode.F9 },
            new[] { KeyCode.Alpha4, KeyCode.Keypad4 },
            new[] { KeyCode.Alpha5, KeyCode.Keypad5 },
            new[] { KeyCode.F4 },
            new[] { KeyCode.F5 },
            new KeyCode[0],
            new[] { KeyCode.B },
            new[] { KeyCode.Alpha1, KeyCode.Keypad1 },
            new[] { KeyCode.Alpha2, KeyCode.Keypad2 },
            new[] { KeyCode.Escape },
            new[] { KeyCode.F7 },
            new[] { KeyCode.F8 },
            new[] { KeyCode.E },
            new[] { KeyCode.Return, KeyCode.KeypadEnter },
            new[] { KeyCode.Tab },
            new[] { KeyCode.T },
            new KeyCode[0], new KeyCode[0], new KeyCode[0], new KeyCode[0], new KeyCode[0], new KeyCode[0], new KeyCode[0], new KeyCode[0],
            new[] { KeyCode.U },
            new[] { KeyCode.I, KeyCode.L },
            new[] { KeyCode.O },
            new[] { KeyCode.Alpha6, KeyCode.Keypad6 },
            new[] { KeyCode.F11 },
            new[] { KeyCode.P },
            new[] { KeyCode.G },
            new[] { KeyCode.N },
            new[] { KeyCode.V },
            new[] { KeyCode.M },
            new[] { KeyCode.Alpha7, KeyCode.Keypad7 },
            new[] { KeyCode.F6 },
        };

        static bool KeyHeld(GameKey k)
        {
            KeyCode[] keys = Map[(int)k];
            for (int i = 0; i < keys.Length; i++) if (Input.GetKey(keys[i])) return true;
            return false;
        }

        static bool KeyPressed(GameKey k)
        {
            KeyCode[] keys = Map[(int)k];
            for (int i = 0; i < keys.Length; i++) if (Input.GetKeyDown(keys[i])) return true;
            return false;
        }

        /// <summary>Mouse wheel this frame in notches (+ = up / away); 0 without a mouse.</summary>
        public static float MouseScrollDelta() { return Input.mouseScrollDelta.y; }
#elif ENABLE_INPUT_SYSTEM
        static readonly Key[][] Map =
        {
            new[] { Key.W, Key.UpArrow },
            new[] { Key.S, Key.DownArrow },
            new[] { Key.A, Key.LeftArrow },
            new[] { Key.D, Key.RightArrow },
            new[] { Key.J, Key.Space },
            new[] { Key.K }, // Dash (Shift removed 04/12/2026)
            new[] { Key.E, Key.X }, // TierUp (debug gear look: weapon + armour outfit)
            new[] { Key.Q, Key.Z }, // TierDown
            new[] { Key.R },
            new[] { Key.F12 }, // Bloom toggle (F6 is the Archer switch since 01/12/2026)
            new[] { Key.F },
            new[] { Key.Digit1, Key.Numpad1 },
            new[] { Key.Digit2, Key.Numpad2 },
            new[] { Key.Digit3, Key.Numpad3 },
            new[] { Key.F1 },
            new[] { Key.F2 },
            new[] { Key.F3 },
            new[] { Key.F9 },
            new[] { Key.Digit4, Key.Numpad4 },
            new[] { Key.Digit5, Key.Numpad5 },
            new[] { Key.F4 },
            new[] { Key.F5 },
            new Key[0],
            new[] { Key.C },
            new[] { Key.B },
            new[] { Key.Digit1, Key.Numpad1 },
            new[] { Key.Digit2, Key.Numpad2 },
            new[] { Key.Escape },
            new[] { Key.F7 },
            new[] { Key.F8 },
            new[] { Key.E },
            new[] { Key.Enter, Key.NumpadEnter },
            new[] { Key.Tab },
            new[] { Key.T },
            new Key[0], new Key[0], new Key[0], new Key[0], new Key[0], new Key[0], new Key[0], new Key[0],
            new[] { Key.U },
            new[] { Key.I, Key.L },
            new[] { Key.O },
            new[] { Key.Digit6, Key.Numpad6 },
            new[] { Key.F11 },
            new[] { Key.P },
            new[] { Key.G },
            new[] { Key.N },
            new[] { Key.V },
            new[] { Key.M },
            new[] { Key.Digit7, Key.Numpad7 },
            new[] { Key.F6 },
        };

        static bool KeyHeld(GameKey k)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            Key[] keys = Map[(int)k];
            for (int i = 0; i < keys.Length; i++) if (kb[keys[i]].isPressed) return true;
            return false;
        }

        static bool KeyPressed(GameKey k)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            Key[] keys = Map[(int)k];
            for (int i = 0; i < keys.Length; i++) if (kb[keys[i]].wasPressedThisFrame) return true;
            return false;
        }

        /// <summary>Mouse wheel this frame in notches (+ = up / away); the Input System reports 120 per notch on Windows.</summary>
        public static float MouseScrollDelta() { Mouse m = Mouse.current; return m != null ? m.scroll.ReadValue().y / 120f : 0f; }
#else
        static bool KeyHeld(GameKey k) { return false; }
        static bool KeyPressed(GameKey k) { return false; }
        public static float MouseScrollDelta() { return 0f; }
#endif


        /// <summary>Keys that still work while a window owns the keyboard (dialogue, quest offer, chat typing): the window keys themselves.</summary>
        static bool Gated(GameKey k)
        {
            if (CollisionEditor.BlocksKey(k)) return true; // Ctrl+F9 collision edit mode: only the move keys reach the hero
            if (k == GameKey.SkillTree) return UiWindows.ChatTyping || UiWindows.DialogueOpen; // T also closes the tree, but never while typing / in a dialogue
            if (k == GameKey.Inventory && (ArmoryWindow.IsOpen || StarJournal.IsOpen)) return UiWindows.ChatTyping || UiWindows.DialogueOpen; // B also closes the rebuilt bag, which is a modal (the old bag is not)
            return UiWindows.BlocksGameplay && k != GameKey.Close && k != GameKey.Interact && k != GameKey.Chat;
        }

        /// <summary>The player moves by hand (keys, D-pad / joystick, or a click-to-move walk): Auto-battle and the lock walk hand control back (AutoBattle, AttackChase).</summary>
        public static bool ManualMoveHeld() { return KeyMoveHeld() || ClickMove.Walking; }

        /// <summary>A move key or the D-pad / joystick is held (cancels a click-to-move walk).</summary>
        public static bool KeyMoveHeld()
        {
            for (GameKey k = GameKey.Up; k <= GameKey.Right; k++) if (TouchControls.Held(k) || KeyHeld(k)) return true;
            return false;
        }

        public static bool Held(GameKey k)
        {
            if (Gated(k) || WebKeyBlocked(k)) return false;
            return (BotHeld != null && BotHeld(k)) || AutoBattle.Held(k) || AttackChase.Held(k) || ClickMove.Held(k) || TouchControls.Held(k) || KeyHeld(k);
        }

        public static bool Pressed(GameKey k)
        {
            if (k == GameKey.Attack && AttackChase.OwnsAttack) return AttackChase.AttackPressed; // walking to an out-of-reach target (Warrior): the walk presses the slash on arrival
            return PressedNoChase(k);
        }

        /// <summary>Pressed without the walk-to-target layer (AttackChase reads the player's own attack press through it).</summary>
        public static bool PressedNoChase(GameKey k)
        {
            if (Gated(k) || WebKeyBlocked(k) || (k == GameKey.TierUp && UiWindows.InteractPrompt)) return false; // E talks to the NPC instead of changing the weapon tier
            if (k >= GameKey.Skill1 && k <= GameKey.Skill8 && GroundAimInput.IsAimed(k - GameKey.Skill1))
            {
                // Ground skill (26/11): the player's own press (key, hotbar click) opens the aim instead; the confirmed aim presses it (GroundAimInput.Pressed).
                // Auto Battle / bots / a mobile tap go straight through and get the smart point.
                bool human = TouchControls.Pressed(k) || KeyPressed(k) || SlotKeyPressed(k);
                if (human && !GroundAimInput.HumanPress(k - GameKey.Skill1)) return true;
                return (BotPressed != null && BotPressed(k)) || AutoBattle.Pressed(k) || ClickMove.Pressed(k) || GroundAimInput.Pressed(k);
            }
            return (BotPressed != null && BotPressed(k)) || AutoBattle.Pressed(k) || ClickMove.Pressed(k) || TouchControls.Pressed(k) || KeyPressed(k) || SlotKeyPressed(k)
                || (k == GameKey.Attack && (KeyHeld(k) || FarmSkillHeld(GameKey.Skill1)))
                || FarmSkillHeld(k); // repeated requests still go through cooldown / MP checks and the network input sampler
        }
    }
}
