using System;
using System.Collections;

namespace ZenoniaProto
{
    public partial class DebugCapture
    {
        /// <summary>
        /// --character-list-sizes --save-root DIR --shot-path SHOTS (01/12/2026, user: males looked bigger than females on "Select Character"):
        /// a fresh offline device with one save per class in the six slots (Warrior, Wizard, Assassin, Cleric, Mechanic, Archer), then the
        /// character list with each card picked in turn (big preview) -> list-0.png .. list-5.png. No login, no server.
        /// </summary>
        IEnumerator RunCharacterListSizes()
        {
            System.IO.Directory.CreateDirectory(shotPath);
            ClearSaveRoot();
            while (!CharacterListScreen.IsShown) yield return null;
            yield return WaitSeconds(1f);
            string[] cls = { "warrior", "wizard", "assassin", "cleric", "mechanic", "archer" };
            for (int i = 0; i < cls.Length; i++) Seed(i, cls[i], 10, 0, 0, 0, char.ToUpper(cls[i][0]) + cls[i].Substring(1));
            CharacterListScreen.TestReload();
            yield return WaitSeconds(1f);
            for (int i = 0; i < cls.Length; i++)
            {
                yield return Press(CentreOf("HeroRow" + i), false, cls[i] + " card");
                yield return WaitSeconds(0.6f);
                yield return Shot("list-" + i);
            }
            UnityEngine.Application.Quit();
        }

        static bool CharacterListSizesRequested() { return Array.IndexOf(Environment.GetCommandLineArgs(), "--character-list-sizes") >= 0; }
    }
}
