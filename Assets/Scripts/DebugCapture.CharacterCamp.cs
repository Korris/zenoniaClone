using System.Collections;
using System.IO;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// --camp-test --shot-path DIR: the Create Character camp (CharacterCampScreen) through real taps (FakeInput): character list -> Create Character ->
    /// the camp; taps every hero (the arrow and the journal follow) with a shot each ("camp-&lt;class&gt;.png"); an empty name is refused; the dice fills a
    /// name; Create spawns the picked hero in the world. Writes DIR/*.png and "camp: PASS/FAIL" lines.
    /// </summary>
    public partial class DebugCapture
    {
        static void Ct(string line) { Debug.Log("[ZenoniaProto] camp: " + line); }

        static readonly HeroClass[] CampOrder = { HeroClass.Warrior, HeroClass.Wizard, HeroClass.Archer, HeroClass.Assassin, HeroClass.Cleric, HeroClass.Mechanic };

        /// <summary>--camp-seq N: N shots 0.25 s apart of the idle camp (the Warrior puppet moving), then the Warrior's pick reaction (another hero
        /// is picked first, since the camp opens on the Warrior) in 8 shots 0.15 s apart. Files camp-seq-NN.png / camp-react-N.png.</summary>
        IEnumerator CampSequence()
        {
            int n;
            if (!int.TryParse(Arg(System.Environment.GetCommandLineArgs(), "--camp-seq") ?? "", out n) || n <= 0) yield break;
            for (int i = 0; i < n; i++) { yield return WaitSeconds(0.25f); yield return Shot("camp-seq-" + i.ToString("00")); }
            yield return Press(CharacterCampScreen.TestHeroPoint(HeroClass.Wizard), false, "tap wizard");
            yield return WaitSeconds(0.6f);
            yield return Press(CharacterCampScreen.TestHeroPoint(HeroClass.Warrior), false, "tap warrior");
            for (int i = 0; i < 8; i++) { yield return WaitSeconds(0.15f); yield return Shot("camp-react-" + i); }
        }

        IEnumerator RunCampTest()
        {
            Directory.CreateDirectory(shotPath);
            while (!CharacterListScreen.IsShown) yield return null;
            yield return WaitSeconds(1f);
            yield return Press(CentreOf("CreateNew"), false, "create new");
            float until = Time.realtimeSinceStartup + 5f;
            while (!CharacterCampScreen.IsShown && Time.realtimeSinceStartup < until) yield return null;
            Ct((CharacterCampScreen.IsShown && !CharacterListScreen.IsShown ? "PASS" : "FAIL") + " Create Character opens the camp");
            yield return WaitSeconds(1f);
            yield return Shot("camp-00-open");
            yield return CampSequence();

            foreach (HeroClass id in CampOrder)
            {
                yield return Press(CharacterCampScreen.TestHeroPoint(id), false, "tap " + id);
                yield return WaitSeconds(0.6f);
                Ct((CharacterCampScreen.TestClass == id ? "PASS" : "FAIL") + " tapping the " + id + " picks it");
                yield return Shot("camp-" + HeroClassDef.Get(id).Title.ToLowerInvariant());
            }

            yield return Press(CentreOf("CampCreate"), false, "create without a name");
            yield return WaitSeconds(0.4f);
            Ct((GameSession.Hero == null && CharacterCampScreen.IsShown ? "PASS" : "FAIL") + " an empty name is refused: " + CharacterCampScreen.TestHint);
            yield return Shot("camp-10-empty-name");
            yield return Press(CentreOf("CampDice"), false, "dice");
            yield return WaitSeconds(0.4f);
            string rolled = CharacterCampScreen.TestName;
            Ct((!string.IsNullOrEmpty(rolled) ? "PASS" : "FAIL") + " the dice fills a name: " + rolled);
            CharacterCampScreen.TestSetName("Willow");
            yield return WaitSeconds(0.4f);
            yield return Shot("camp-11-named");
            HeroClass want = CharacterCampScreen.TestClass;
            yield return Press(CentreOf("CampCreate"), false, "create");
            yield return WaitSeconds(2.5f);
            HeroController h = GameSession.Hero;
            Ct((h != null && h.Class.Id == want && !CharacterCampScreen.IsShown ? "PASS" : "FAIL") + " Create spawned the " + want + " (" + RpgSession.CurrentName + ")");
            if (h != null)
            {
                h.God = true;
                yield return WaitSeconds(1f);
                yield return Shot("camp-12-world");
            }
            Application.Quit();
        }
    }
}
