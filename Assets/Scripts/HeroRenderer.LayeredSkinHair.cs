using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// TEST (28/11, Paper Doll V3 29/11): the look of a layered set that has its own hair colour (class.json hairRamp: the Warrior
    /// "trickster-modular" test skin, Tools/build-warrior-trickster-modular-skin.py). The player's appearance is 4 independent picks
    /// (user 29/11: hair, hair colour, face = eyes + brows + mouth, eye colour), held in one CharacterAppearanceData (hairStyle,
    /// hairColorIndex: -1 = the skin's own blond / palettes.json index, faceStyle, eyeColorIndex: -1 = the face's own iris / class.json
    /// eyeRamps index) so a character-creation UI, the save and the net sync can carry it later (SkinAppearance). Today it comes from
    /// dev-start.json (warriorTestHairStyle, warriorTestHairColor: "" / "0".."8" / "#RRGGBB" (dev only), warriorTestFaceStyle,
    /// warriorTestEyeColor) and the test keys: H = next hairstyle, Shift+H = next hair colour, Ctrl+H = next face, Ctrl+Shift+H = next eye
    /// colour. Local look only, not saved; other sets ignore all of this (HairStyle / HairDye stay 0 / -1).
    /// </summary>
    public partial class HeroRenderer
    {
        CharacterAppearanceData skinLook; // null = not read yet: dev-start
        Color? skinHairCustom;            // dev-start "#RRGGBB" until the first Shift+H (dev only, not part of the saved look)

        bool HasSkinHair { get { return layered != null && layered.Set.OwnHairRamp != null; } }

        void ReadSkinHairStart()
        {
            if (skinLook != null) return;
            skinLook = new CharacterAppearanceData
            {
                stored = true, hairStyle = DevStartConfig.WarriorTestHairStyle(), faceStyle = DevStartConfig.WarriorTestFaceStyle(),
                eyeColorIndex = DevStartConfig.WarriorTestEyeColor(), hairColorIndex = -1,
            };
            string c = DevStartConfig.WarriorTestHairColor();
            int idx;
            Color custom;
            if (c == null) return;
            if (int.TryParse(c, out idx)) skinLook.hairColorIndex = Mathf.Clamp(idx, 0, HeroPalettes.HairCount - 1);
            else if (ColorUtility.TryParseHtmlString(c.StartsWith("#") ? c : "#" + c, out custom)) skinHairCustom = custom;
        }

        /// <summary>29/11: the character's chosen look (SetAppearance with stored = true: the creation screen preview, a save, another player's
        /// NetAppearance) replaces the dev-start test look: hairstyle, hair colour (-1 = the skin's own), face, eye colour. Heroes with nothing
        /// stored keep the dev-start look, and the H keys still change it locally.</summary>
        void SkinLookFromSaved(CharacterAppearanceData raw)
        {
            skinLook = new CharacterAppearanceData { stored = true, hairStyle = raw.hairStyle, hairColorIndex = raw.hairColorIndex, faceStyle = raw.faceStyle, eyeColorIndex = raw.eyeColorIndex };
            skinHairCustom = null;
        }

        /// <summary>The 4-pick appearance of the skin test hero (a copy). Setting it applies it at once (character creation / a loaded save later).</summary>
        public CharacterAppearanceData SkinAppearance
        {
            get { ReadSkinHairStart(); return skinLook.Clone(); }
            set { if (value == null) return; skinLook = value.Clone(); skinHairCustom = null; if (HasSkinHair) ApplyLookToLayers(); }
        }

        /// <summary>Overrides the look's hair colour / ramp / style with the skin test look.</summary>
        void SkinHairLook(ref Color hairC, ref Color32[] ramp, ref int style)
        {
            ReadSkinHairStart();
            int faces = Mathf.Max(1, layered.Set.FaceStyleCount);
            int pick = skinLook.faceStyle == 0 && layered.Set.DefaultFace > 0 ? layered.Set.DefaultFace : skinLook.faceStyle; // 0 = the class default face
            int faceStyle = ((pick % faces) + faces) % faces;
            layered.SetFace(faceStyle);
            Color32[][] eyes = layered.Set.EyeRamps;
            layered.SetEyes(skinLook.eyeColorIndex >= 0 && eyes.Length > 0 ? eyes[skinLook.eyeColorIndex % eyes.Length] : layered.Set.OwnEyeRamp(layered.Set.Face(faceStyle)));
            int n = Mathf.Max(1, layered.Set.HairStyleCount);
            style = ((skinLook.hairStyle % n) + n) % n;
            if (skinHairCustom.HasValue) { hairC = skinHairCustom.Value; ramp = null; return; } // HeroRecolor derives the tones from the base
            if (skinLook.hairColorIndex >= 0) { hairC = HeroPalettes.Hair(skinLook.hairColorIndex); ramp = HeroPalettes.HairRamp(skinLook.hairColorIndex); return; }
            ramp = layered.Set.OwnHairRamp;
            hairC = ramp[2];
        }

        /// <summary>H key target on a layered hero: the skin test hairstyle (0 and ignored on other layered sets).</summary>
        int SkinHairStyle
        {
            get { if (!HasSkinHair) return 0; ReadSkinHairStart(); return skinLook.hairStyle; }
            set { if (!HasSkinHair) return; ReadSkinHairStart(); skinLook.hairStyle = Mathf.Max(0, value) % Mathf.Max(1, layered.Set.HairStyleCount); ApplyLookToLayers(); }
        }

        /// <summary>Ctrl+H key target: the skin test face style (eyes + brows + mouth set), wrapping; 0 and ignored without face layers.</summary>
        public int FaceStyle
        {
            get { if (!HasSkinHair) return 0; ReadSkinHairStart(); return skinLook.faceStyle; }
            set { if (!HasSkinHair) return; ReadSkinHairStart(); skinLook.faceStyle = Mathf.Max(0, value) % Mathf.Max(1, layered.Set.FaceStyleCount); ApplyLookToLayers(); }
        }

        /// <summary>Ctrl+Shift+H key target: -1 = the face's own iris colour, then class.json eyeRamps 0..n-1, wrapping; -1 and ignored without face layers.</summary>
        public int EyeColor
        {
            get { if (!HasSkinHair) return -1; ReadSkinHairStart(); return skinLook.eyeColorIndex; }
            set
            {
                if (!HasSkinHair) return;
                ReadSkinHairStart();
                skinLook.eyeColorIndex = value >= layered.Set.EyeRamps.Length || value < -1 ? -1 : value;
                ApplyLookToLayers();
            }
        }

        /// <summary>Shift+H key target on a layered hero: -1 = the skin's own colour, then palettes.json 0..HairCount-1, wrapping.</summary>
        int SkinHairDye
        {
            get { if (!HasSkinHair) return -1; ReadSkinHairStart(); return skinLook.hairColorIndex; }
            set
            {
                if (!HasSkinHair) return;
                ReadSkinHairStart();
                skinHairCustom = null;
                skinLook.hairColorIndex = value >= HeroPalettes.HairCount || value < -1 ? -1 : value;
                ApplyLookToLayers();
            }
        }
    }
}
