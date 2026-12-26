using System.Collections;
using System.IO;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// --select-test --save-root DIR --shot-path SHOTS: the beach Select Character screen (CharacterListScreen.BeachSelect) through real taps (FakeInput).
    /// Empty device (0/6: "Your adventure begins here!", Play reads Create Character); the concept's four heroes (Sol, Maple, Pip, Leo: two Warriors share one
    /// picture); a tap on each card picks it; a short hold on the red button deletes nothing, a 2 s hold deletes the picked hero; all six classes (one shot per
    /// picked card, to check every standing picture and portrait); an empty card opens the Create Character camp and its Back returns; Play enters Sol.
    /// Writes SHOTS/select-*.png and "select: PASS/FAIL" lines. DIR must be a throw-away folder: the run writes and deletes saves there.
    /// </summary>
    public partial class DebugCapture
    {
        static void St(string line) { Debug.Log("[ZenoniaProto] select: " + line); }

        IEnumerator RunSelectTest()
        {
            Directory.CreateDirectory(shotPath);
            if (!SaveStore.Enabled) St("FAIL needs --save-root DIR (saves are off)");
            ClearSaveRoot();
            while (!CharacterListScreen.IsShown) yield return null;
            yield return WaitSeconds(1f);
            CharacterListScreen.TestReload();
            yield return WaitSeconds(0.6f);
            St(Pf(CharacterListScreen.TestHeroes.Count == 0) + " empty device: 0/6");
            yield return Shot("select-00-empty");

            // the concept's account: Sol (Warrior 32), Maple (Archer 24), Pip (Mechanic 18), Leo (Warrior 7)
            Seed(0, "warrior", 32, "Sol");
            Seed(1, "archer", 24, "Maple");
            Seed(2, "mechanic", 18, "Pip");
            Seed(3, "warrior", 7, "Leo");
            CharacterListScreen.TestReload();
            yield return WaitSeconds(1f);
            St(Pf(CharacterListScreen.TestHeroes.Count == 4 && CharacterListScreen.TestSelectedName == "Sol") + " four heroes, Sol picked: " + CharacterListScreen.TestSelectedName);
            yield return Shot("select-01-concept");
            string[] names = { "Sol", "Maple", "Pip", "Leo" };
            for (int i = 1; i < 4; i++)
            {
                yield return Press(CentreOf("SlotCard" + i), false, "card " + i);
                yield return WaitSeconds(0.5f);
                St(Pf(CharacterListScreen.TestSelectedName == names[i]) + " a tap on card " + i + " picks " + CharacterListScreen.TestSelectedName);
                yield return Shot("select-02-picked-" + names[i].ToLowerInvariant());
            }

            // delete: a short hold does nothing, a full hold deletes the picked one (Leo)
            yield return PressHold(CentreOf("DeleteTouch"), 0.6f, "short delete hold", true);
            yield return WaitSeconds(0.4f);
            St(Pf(CharacterListScreen.TestHeroes.Count == 4) + " a short hold deletes nothing");
            yield return PressHold(CentreOf("DeleteTouch"), 1.2f, "delete hold, half way", false);
            yield return Shot("select-03-delete-holding");
            yield return PressHold(CentreOf("DeleteTouch"), 1.2f, "delete hold, the rest", true);
            yield return WaitSeconds(0.8f);
            St(Pf(CharacterListScreen.TestHeroes.Count == 3 && CharacterListScreen.TestSlotOf("Leo") < 0) + " a 2 s hold deletes Leo; picked now " + CharacterListScreen.TestSelectedName);
            yield return Shot("select-04-after-delete");

            // every class: one hero each, each card picked in turn
            ClearSaveRoot();
            string[] classes = { "warrior", "wizard", "archer", "assassin", "cleric", "mechanic" };
            string[] heroNames = { "Sol", "Iris", "Maple", "Shade", "Willow", "Pip" };
            for (int i = 0; i < 6; i++) Seed(i, classes[i], 10 + i * 9, heroNames[i]);
            CharacterListScreen.TestReload();
            yield return WaitSeconds(1f);
            St(Pf(CharacterListScreen.TestHeroes.Count == 6) + " six heroes, 6/6");
            for (int i = 0; i < 6; i++)
            {
                yield return Press(CentreOf("SlotCard" + i), false, "card " + i);
                yield return WaitSeconds(0.5f);
                yield return Shot("select-05-class-" + classes[i]);
            }

            // an empty card opens the camp; its Back returns here
            CharacterListScreen.TestReload();
            ClearSaveRoot();
            Seed(0, "warrior", 32, "Sol");
            CharacterListScreen.TestReload();
            yield return WaitSeconds(0.8f);
            yield return Press(CentreOf("SlotCard3"), false, "empty card");
            float until = Time.realtimeSinceStartup + 5f;
            while (!CharacterCampScreen.IsShown && Time.realtimeSinceStartup < until) yield return null;
            St(Pf(CharacterCampScreen.IsShown && !CharacterListScreen.IsShown) + " an empty card opens the Create Character camp");
            yield return WaitSeconds(0.8f);
            yield return Press(CentreOf("CampBack"), false, "camp back");
            until = Time.realtimeSinceStartup + 5f;
            while (!CharacterListScreen.IsShown && Time.realtimeSinceStartup < until) yield return null;
            St(Pf(CharacterListScreen.IsShown && !CharacterCampScreen.IsShown) + " Back on the camp returns to Select Character");
            yield return WaitSeconds(0.6f);

            yield return Press(CentreOf("SelectPlay"), false, "play");
            yield return WaitSeconds(2.5f);
            St(Pf(GameSession.Hero != null && !CharacterListScreen.IsShown) + " Play enters Sol (" + RpgSession.CurrentName + ")");
            if (GameSession.Hero != null) { GameSession.Hero.God = true; yield return Shot("select-06-world"); }
            ClearSaveRoot();
            Application.Quit();
        }
    }
}
