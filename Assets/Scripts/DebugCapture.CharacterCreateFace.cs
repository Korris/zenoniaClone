using System.Collections;
using System.IO;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// --create-face-test --shot-path DIR: the 29/11 creation flow (CharacterCustomizeScreen, ChatGPT design) through real taps (FakeInput):
    /// class pick -> Customize Character (hair style, hair colour, face, eye colour, turn arrows, Random) -> Next -> Name & Create (empty name refused,
    /// then named) -> Create -> the hero in the world wearing the picked face / eye colour / hair, kept by a save round trip. Then a class without face
    /// layers (Wizard) to show the face panel's note. Run with the Warrior "trickster-modular" skin (dev-start warriorTestSkin) to see faces.
    /// Writes DIR/*.png and "create-face: PASS/FAIL" lines.
    /// </summary>
    public partial class DebugCapture
    {
        static void Cf(string line) { Debug.Log("[ZenoniaProto] create-face: " + line); }

        IEnumerator RunCreateFaceTest()
        {
            Directory.CreateDirectory(shotPath);
            while (!CharacterListScreen.IsShown) yield return null;
            yield return WaitSeconds(1f);
            yield return Press(CentreOf("CreateNew"), false, "create new");
            while (!HeroSelectScreen.IsShown) yield return null;
            yield return WaitSeconds(1f);
            yield return Shot("ingame-00-select-class");
            HeroClass first = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--cc-tune-wizard") >= 0 ? HeroClass.Wizard : HeroClass.Warrior; // crop tuning of a class without face layers
            yield return Press(CentreOf("Pick" + (int)first), false, first.ToString());
            yield return Press(CentreOf("StartButton"), false, "start a new " + first);
            yield return WaitSeconds(1.5f);
            int faces = CharacterCustomizeScreen.TestFaceCount, eyes = CharacterCustomizeScreen.TestEyeCount, styles = CharacterCustomizeScreen.TestStyleCount;
            Cf((CharacterCustomizeScreen.IsShown && !CharacterCustomizeScreen.TestNameStep ? "PASS" : "FAIL") + " the class pick opens Customize Character (" + styles + " hairstyles, " + faces + " faces, " + eyes + " eye colours)");
            yield return Shot("ingame-01-customize-random");

            int face = Mathf.Min(3, faces - 1), eye = Mathf.Min(1, eyes - 1), style = Mathf.Min(1, styles - 1);
            yield return Press(CentreOf("CcHairColor3"), false, "hair colour 3");
            yield return Press(CentreOf("CcHairStyle" + style), false, "hairstyle " + style);
            if (faces > 0) { yield return Press(CentreOf("CcFace" + face), false, "face " + face); yield return Press(CentreOf("CcEye" + eye), false, "eye " + eye); }
            yield return WaitSeconds(0.5f);
            CharacterAppearanceData l = CharacterCustomizeScreen.TestLook;
            Cf((l != null && l.hairColorIndex == 3 && l.hairStyle == style && (faces == 0 || l.faceStyle == face && l.eyeColorIndex == eye) ? "PASS" : "FAIL") + " taps picked hair 3, style " + style + ", face " + face + ", eye " + eye + ": " + (l != null ? l.ToOpText() : "null"));
            HeroRenderer pv = CharacterCustomizeScreen.TestPreviewHero;
            Cf((pv != null && (faces == 0 || pv.SkinAppearance.faceStyle == face && pv.SkinAppearance.eyeColorIndex == eye) ? "PASS" : "FAIL") + " the live preview wears the picked face and eye colour");
            yield return Shot("ingame-02-customize-picked");
            yield return Press(CentreOf("TurnRight"), false, "turn right");
            yield return Press(CentreOf("TurnRight"), false, "turn right");
            yield return WaitSeconds(0.4f);
            yield return Shot("ingame-03-customize-turned");
            yield return Press(CentreOf("Random"), false, "random");
            yield return WaitSeconds(0.5f);
            yield return Shot("ingame-04-customize-random-again");

            // the final look: Cheerful (2), Emerald Green (2), Moon Silver hair (3), style 0
            int fFace = Mathf.Min(2, faces - 1), fEye = Mathf.Min(2, eyes - 1);
            yield return Press(CentreOf("CcHairColor3"), false, "hair colour 3");
            yield return Press(CentreOf("CcHairStyle0"), false, "hairstyle 0");
            if (faces > 0) { yield return Press(CentreOf("CcFace" + fFace), false, "face " + fFace); yield return Press(CentreOf("CcEye" + fEye), false, "eye " + fEye); }
            yield return Press(CentreOf("TurnLeft"), false, "turn left");
            yield return Press(CentreOf("TurnLeft"), false, "turn left");
            yield return WaitSeconds(0.5f);
            CharacterAppearanceData want = CharacterCustomizeScreen.TestLook.Clone();
            yield return Shot("ingame-05-customize-final");
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--cc-tune") >= 0) { Application.Quit(); yield break; } // crop tuning runs stop here

            yield return Press(CentreOf("Next"), false, "next");
            yield return WaitSeconds(0.6f);
            Cf((CharacterCustomizeScreen.TestNameStep ? "PASS" : "FAIL") + " Next opens Name & Create");
            yield return Shot("ingame-06-name-empty");
            yield return Press(CentreOf("Create"), false, "create without a name");
            yield return WaitSeconds(0.4f);
            Cf((GameSession.Hero == null && CharacterCustomizeScreen.TestStatus == HeroNameRules.RuleText ? "PASS" : "FAIL") + " an empty name is refused: " + CharacterCustomizeScreen.TestStatus);
            yield return Shot("ingame-07-name-error");
            CharacterCustomizeScreen.TestSetName("Rowan");
            yield return WaitSeconds(0.4f);
            yield return Shot("ingame-08-name-rowan");
            yield return Press(CentreOf("Create"), false, "create");
            yield return WaitSeconds(2f);

            HeroController h = GameSession.Hero;
            PlayerState p = RpgSession.Player;
            Cf((h != null && h.Class.Id == HeroClass.Warrior ? "PASS" : "FAIL") + " Create spawned the warrior");
            Cf((p != null && p.Appearance != null && p.Appearance.faceStyle == want.faceStyle && p.Appearance.eyeColorIndex == want.eyeColorIndex && p.Appearance.hairColorIndex == want.hairColorIndex ? "PASS" : "FAIL") + " the character state stores the look " + (p != null && p.Appearance != null ? p.Appearance.ToOpText() : "null") + " (want " + want.ToOpText() + ")");
            Cf((h != null && (faces == 0 || h.View.SkinAppearance.faceStyle == want.faceStyle && h.View.SkinAppearance.eyeColorIndex == want.eyeColorIndex) ? "PASS" : "FAIL") + " the hero in the world wears the picked face and eye colour");
            PlayerState back = p != null ? SaveSerializer.Restore(SaveSerializer.Parse(SaveSerializer.ToJson(SaveSerializer.Capture(p, false, 0f, 0f, false, 1)))) : null;
            Cf((back != null && want.faceStyle == back.Appearance.faceStyle && want.eyeColorIndex == back.Appearance.eyeColorIndex ? "PASS" : "FAIL") + " a save round trip keeps the face and eye colour");
            if (h != null)
            {
                h.God = true;
                Camera.main.orthographicSize = 15f;
                yield return WaitSeconds(1f);
                yield return Shot("ingame-09-world-closeup");
                Camera.main.orthographicSize = 24f;
                yield return WaitSeconds(0.5f);
                yield return Shot("ingame-10-world");
            }

            // a class without face layers: the face panel shows its note
            HeroChangeScreen.Open();
            yield return WaitSeconds(0.8f);
            yield return Press(CentreOf("CreateNew"), false, "create new over the game");
            yield return WaitSeconds(0.8f);
            yield return Press(CentreOf("Pick" + (int)HeroClass.Wizard), false, "wizard");
            yield return Press(CentreOf("StartButton"), false, "start a new wizard");
            yield return WaitSeconds(1.5f);
            Cf((CharacterCustomizeScreen.IsShown && CharacterCustomizeScreen.TestFaceCount == 0 ? "PASS" : "INFO") + " wizard: " + CharacterCustomizeScreen.TestFaceCount + " faces (0 = the note instead of the face grids)");
            yield return Shot("ingame-11-wizard-no-faces");
            Application.Quit();
        }
    }
}
