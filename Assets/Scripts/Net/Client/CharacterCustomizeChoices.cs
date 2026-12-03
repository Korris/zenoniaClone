using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    public sealed partial class CharacterCustomizeScreen
    {
        /// <summary>
        /// What the creation screen offers for a class, read at runtime from the class's layered set (HeroRenderer.LayeredSetFor: the Trickster modular
        /// test skin, RO Fantasy V3 or the old layered art) and palettes.json: hairstyles (+ names), the 9 hair colours, faces (eyes + brows + mouth sets,
        /// + names) and eye colours (class.json eyeRamps + eyeRampNames). Faces / eye colours are 0 for a set without face layers: those sections hide.
        /// When hair becomes per gender (one shared list for male / female classes, user 29/11), the set the class loads carries it and this follows.
        /// </summary>
        sealed class Choices
        {
            public static readonly Choices None = new Choices { cls = HeroClass.Warrior, HairStyles = 1, HairColors = 1 };

            HeroClass cls;
            HeroLayeredSet set;
            public int HairStyles, HairColors, Faces, EyeColors;
            public int[] FaceIds = new int[0]; // face style ids offered, in order (entries of the other gender left out); card i = FaceIds[i]

            public bool HasFaces { get { return Faces > 0; } }

            public static Choices Of(HeroClass id)
            {
                string json = HeroRenderer.LayeredSetFor(HeroClassDef.Get(id));
                HeroLayeredSet set = json != null ? HeroLayeredSet.Load(json) : null;
                var c = new Choices { cls = id, set = set };
                c.HairStyles = Mathf.Clamp(set != null ? set.HairStyleCount : 1, 1, CharacterAppearanceData.MaxHairStyle + 1);
                c.HairColors = Mathf.Clamp(HeroPalettes.HairCount, 1, CharacterAppearanceData.HairColorCount);
                var ids = new System.Collections.Generic.List<int>();
                string gender = GenderHair.GenderOf(id);
                for (int i = 0; set != null && i < set.FaceStyleCount && i <= CharacterAppearanceData.MaxFaceStyle; i++)
                {
                    HeroLayeredSet.LayerEntry e = set.Face(i);
                    if (e != null && e.style == i && (string.IsNullOrEmpty(e.gender) || e.gender == gender)) ids.Add(i);
                }
                c.FaceIds = ids.ToArray();
                c.Faces = c.FaceIds.Length;
                c.EyeColors = c.Faces > 0 && set.EyeRamps != null ? Mathf.Min(set.EyeRamps.Length, CharacterAppearanceData.MaxEyeColor + 1) : 0;
                return c;
            }

            /// <summary>The class's default face when this class offers it (class.json defaultFace: female classes 7 Radiant), else the first offered face.</summary>
            public int DefaultFaceId { get { return set != null && System.Array.IndexOf(FaceIds, set.DefaultFace) >= 0 ? set.DefaultFace : FaceIds[0]; } }

            public string HairName(int i)
            {
                HeroLayeredSet.LayerEntry e = set != null ? set.Hair(i) : null;
                return e != null && !string.IsNullOrEmpty(e.name) ? e.name : "Style " + (i + 1);
            }

            /// <summary>Name of the i-th offered face (card order).</summary>
            public string FaceName(int i)
            {
                HeroLayeredSet.LayerEntry e = set != null && i >= 0 && i < FaceIds.Length ? set.Face(FaceIds[i]) : null;
                return e != null && !string.IsNullOrEmpty(e.name) ? e.name : "Face " + (i + 1);
            }

            public string EyeName(int i)
            {
                return set != null && set.EyeRampNames != null && i >= 0 && i < set.EyeRampNames.Length ? set.EyeRampNames[i] : "Eyes " + (i + 1);
            }

            /// <summary>Base tone of eye colour i (class.json eyeRamps[i] base), the swatch colour.</summary>
            public Color32 EyeColor(int i)
            {
                return set != null && set.EyeRamps != null && i >= 0 && i < set.EyeRamps.Length ? set.EyeRamps[i][2] : new Color32(128, 128, 128, 255);
            }

            public static string HairColorName(int i) { return TitleCase(HeroPalettes.HairName(i)); }

            /// <summary>"story chestnut" -> "Story Chestnut" (palettes.json names are lower case).</summary>
            static string TitleCase(string s)
            {
                if (string.IsNullOrEmpty(s)) return "";
                char[] c = s.ToCharArray();
                for (int i = 0; i < c.Length; i++) if (i == 0 || c[i - 1] == ' ') c[i] = char.ToUpperInvariant(c[i]);
                return new string(c);
            }

            /// <summary>The class's designed default look (29/11, user: a fresh character must look like the lineup): hair style 0 (= class.json
            /// defaultHair, HeroLayeredSet rotates the gender list), the class default face, the face's own iris colour (= the class eye colour,
            /// Tools/build-class-trickster-modular-skin.py), the class hair colour (class.json defaultHairColor, else a random one).</summary>
            public CharacterAppearanceData Default(System.Random rng)
            {
                CharacterAppearanceData a = Random(rng);
                a.hairStyle = 0;
                if (set != null && set.DefaultHairColor >= 0) a.hairColorIndex = Mathf.Clamp(set.DefaultHairColor, 0, HairColors - 1);
                if (Faces > 0) { a.faceStyle = DefaultFaceId; a.eyeColorIndex = -1; }
                return a;
            }

            public CharacterAppearanceData Random(System.Random rng)
            {
                CharacterAppearanceData a = CharacterAppearanceData.RandomNew(RpgSession.ClassId(cls), HairStyles, Faces, EyeColors, rng);
                if (Faces > 0) a.faceStyle = FaceIds[Mathf.Clamp(a.faceStyle, 0, Faces - 1)]; // card index -> face id
                return a;
            }

            /// <summary>The look kept inside what this class has (a copy when something changes): style, hair colour, face, eye colour.</summary>
            public CharacterAppearanceData Clamp(CharacterAppearanceData look)
            {
                if (look == null) return Random(new System.Random());
                CharacterAppearanceData c = look.Clone();
                c.stored = true;
                c.hairStyle = Mathf.Clamp(c.hairStyle, 0, HairStyles - 1);
                c.hairColorIndex = Mathf.Clamp(c.hairColorIndex, 0, HairColors - 1);
                c.faceStyle = Faces > 0 ? (System.Array.IndexOf(FaceIds, c.faceStyle) >= 0 ? c.faceStyle : DefaultFaceId) : 0;
                c.eyeColorIndex = EyeColors > 0 ? Mathf.Clamp(c.eyeColorIndex, -1, EyeColors - 1) : -1;
                if (c.outfitColorIndex < 0) c.outfitColorIndex = 0;
                return c;
            }
        }
    }
}
