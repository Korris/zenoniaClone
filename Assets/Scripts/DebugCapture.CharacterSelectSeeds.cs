using System.Collections;
using System.IO;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>Helpers of --character-select-test: seeded slot saves and a held pointer.</summary>
    public partial class DebugCapture
    {
        /// <summary>Removes every save in the run's own --save-root (never the player's folder: saves are off without it).</summary>
        static string Pf(bool ok) { return ok ? "PASS" : "FAIL"; }
        static void Cs(string line) { Debug.Log("[ZenoniaProto] charselect-e2e: " + line); }

        /// <summary>Waits real seconds (unaffected by the game's pause).</summary>
        static IEnumerator WaitSeconds(float s)
        {
            float until = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        static void ClearSaveRoot()
        {
            if (!SaveStore.Enabled || SaveStore.RootOverride == null || !Directory.Exists(SaveStore.Root)) return;
            foreach (string f in Directory.GetFiles(SaveStore.Root, "zenonia-save-*")) File.Delete(f);
        }

        static SaveData SeedData(string classId, int level)
        {
            PlayerState p = PlayerState.NewGame(classId);
            p.Level = level;
            return SaveSerializer.Capture(p, false, 0f, 0f, false, 0, "frostHollow");
        }

        /// <summary>A named hero saved in a slot, as if played before.</summary>
        static void Seed(int slot, string classId, int level, string name)
        {
            SaveData d = SeedData(classId, level);
            d.name = name;
            SaveStore.Write(d, slot);
        }

        /// <summary>Holds the pointer down at a screen point for `seconds` (the hold-to-delete button). release = let go afterwards; false keeps it down for the next call.</summary>
        IEnumerator PressHold(Vector2 screen, float seconds, string what, bool release)
        {
            if (fakeInput == null)
            {
                fakeInput = UnityEngine.EventSystems.EventSystem.current.gameObject.AddComponent<FakeInput>();
                UnityEngine.EventSystems.EventSystem.current.currentInputModule.inputOverride = fakeInput;
            }
            UnityEngine.EventSystems.EventSystem.current.SendMessage("OnApplicationFocus", true);
            fakeInput.UseTouch = false;
            fakeInput.Pos = screen;
            if (fakeInput.UpFrame != int.MaxValue)
            {
                yield return null;
                fakeInput.DownFrame = Time.frameCount + 1;
                fakeInput.UpFrame = int.MaxValue;
            }
            yield return WaitSeconds(seconds);
            if (release)
            {
                fakeInput.UpFrame = Time.frameCount + 1;
                while (Time.frameCount <= fakeInput.UpFrame + 1) yield return null;
            }
            Cs("hold " + what + " at " + screen);
        }
    }
}
