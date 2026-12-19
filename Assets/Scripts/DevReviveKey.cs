#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Shift+F11 (F11 alone hides the HUD; user picked it 19/12/2026) in the editor and development builds, offline only (user 19/12/2026: "có 1 mình tui sao tui test"): two fallen allies appear next to the
    /// hero (a Warrior and an Archer lying dead, DevHoldDeath so they stay down), to try Divine Ascension's revive + its picture and sound alone.
    /// Pressing again removes the previous dummies first. Temporary test key, like F10 (DevBuffKey).
    /// </summary>
    public static class DevReviveKey
    {
        static readonly HeroController[] dummies = new HeroController[2];

        static bool Pressed()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F11) && HeroHeadLayer.ShiftHeld();
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && kb[Key.F11].wasPressedThisFrame && kb.shiftKey.isPressed;
#else
            return false;
#endif
        }

        public static void Tick(HeroController hero)
        {
            if (ReleaseBuild.IsRelease) return; // every test build (they are not Development builds), never a public one
            if (hero == null || !NetMode.IsOffline || !Pressed() || GameSession.Instance == null) return;
            HeroClass[] classes = { HeroClass.Warrior, HeroClass.Archer };
            for (int i = 0; i < dummies.Length; i++)
            {
                if (dummies[i] != null) Object.Destroy(dummies[i].gameObject);
                Vector2 at = hero.Position + new Vector2(i == 0 ? -28f : 28f, -10f);   // ~1.75 tiles each side: inside Divine Ascension's 5 tiles
                HeroController h = GameSession.Instance.SpawnPartyMember(classes[i], at, i == 0 ? 1 : 3);
                h.AiHeld = k => false;
                h.AiPressed = k => false;
                h.DevHoldDeath = true;
                h.TakeDamage(999999);
                dummies[i] = h;
            }
            RpgHud.Toast("Test: 2 fallen allies next to you, cast Divine Ascension", new Color(0.75f, 1f, 0.7f));
        }
    }
}
