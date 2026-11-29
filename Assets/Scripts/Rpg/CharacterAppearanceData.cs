using System;

namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// The fixed look of a character (docs/character-appearance-layered-spec.md): hairstyle, hair colour and outfit colour (indices into
    /// Data/hero-layered/palettes.json) and the worn headgear. 29/11 (Paper Doll V3, user: "user sẽ chọn tóc, màu tóc, khuôn mặt (gồm mắt và
    /// miệng), chọn màu mắt"): + faceStyle (one pick = a matched eyes + brows + mouth set, class.json face list) and eyeColorIndex (class.json
    /// eyeRamps, -1 = the face's own iris colour); any face works with any hair / hair colour / eye colour. Picked on the creation screen
    /// (CharacterCustomizeScreen, 29/11), saved in JSON (old saves: 0 / -1), on the wire (NetAppearance.FaceStyle / EyeColor, protocol 39),
    /// in ToOpText / TryApplyOpText (5 fields) and in server-api (state.appearance, createAppearanceSchema). Saved with the character (SaveData.appearance, server-api state.appearance) and
    /// carried in NetAppearance. -1 colour = not chosen: Resolved() then picks one from a hash of the character's name (or net id), the same on
    /// every client and after every map change. stored = false (old saves, swarm bots) means nothing was chosen at all.
    /// Engine-free so the zone server and the dotnet tests share it.
    /// </summary>
    [Serializable]
    public class CharacterAppearanceData
    {
        public const int HairColorCount = 11, OutfitColorCount = 6; // palettes.json "hair" / "outfit" lengths (a test checks the file)
        public const int MaxHairStyle = 255, MaxHeadgear = 255;    // one byte each on the wire
        public const int MaxFaceStyle = 255, MaxEyeColor = 254;    // one byte each once they go on the wire (254: 255 = WireNone)
        public const byte WireNone = 255;                          // NetAppearance colour byte: not chosen

        [NonSerialized] public string classId; // SaveData.classId already holds it: not written twice
        public bool stored;                    // false = a save from before 19/11/2026 or a character that never chose: treat as Unset
        public int hairStyle;                  // head layer style (HeroHeadLayer / layered hair of the class); 0 = the class default
        public int hairColorIndex = -1;        // palettes.json hair index, -1 = not chosen
        public int outfitColorIndex = -1;      // palettes.json outfit index, -1 = not chosen
        public int equippedHeadgearId;         // HeadgearCatalog id, 0 = bare head; follows the worn hat item (PlayerState.RecomputeStats), never set by the client
        public int faceStyle;                  // face layer set (eyes + brows + mouth) of the class, 0 = the class default face
        public int eyeColorIndex = -1;         // class.json eyeRamps index, -1 = the face's own iris colour

        public bool HasHairColor { get { return hairColorIndex >= 0; } }
        public bool HasOutfitColor { get { return outfitColorIndex >= 0; } }

        public static CharacterAppearanceData Unset(string classId) { return new CharacterAppearanceData { classId = classId }; }

        public CharacterAppearanceData Clone()
        {
            return new CharacterAppearanceData { classId = classId, stored = stored, hairStyle = hairStyle, hairColorIndex = hairColorIndex, outfitColorIndex = outfitColorIndex, equippedHeadgearId = equippedHeadgearId,
                                                faceStyle = faceStyle, eyeColorIndex = eyeColorIndex };
        }

        /// <summary>A save's appearance made safe: null or never stored gives Unset; out-of-range numbers fall back to "not chosen" / defaults.</summary>
        public static CharacterAppearanceData Sanitize(CharacterAppearanceData raw, string classId)
        {
            if (raw == null || !raw.stored) return Unset(classId);
            return new CharacterAppearanceData
            {
                classId = classId, stored = true,
                hairStyle = raw.hairStyle < 0 || raw.hairStyle > MaxHairStyle ? 0 : raw.hairStyle,
                hairColorIndex = InRange(raw.hairColorIndex, HairColorCount),
                outfitColorIndex = InRange(raw.outfitColorIndex, OutfitColorCount),
                equippedHeadgearId = raw.equippedHeadgearId < 0 || raw.equippedHeadgearId > MaxHeadgear ? 0 : raw.equippedHeadgearId,
                faceStyle = raw.faceStyle < 0 || raw.faceStyle > MaxFaceStyle ? 0 : raw.faceStyle,
                eyeColorIndex = raw.eyeColorIndex < -1 || raw.eyeColorIndex > MaxEyeColor ? -1 : raw.eyeColorIndex,
            };
        }

        static int InRange(int i, int count) { return i >= 0 && i < count ? i : -1; }

        // ---- character creation (online create request, offline new hero) ----

        /// <summary>
        /// The look picked on the creation screen: stored, both colours chosen, bare head (hats are never picked, they drop / are bought later).
        /// Null when a number is out of range (style 0..255, hair 0..HairColorCount-1, outfit 0..OutfitColorCount-1): the caller keeps the hash default.
        /// </summary>
        public static CharacterAppearanceData ForNewCharacter(string classId, int hairStyle, int hairColor, int outfitColor)
        {
            return ForNewCharacter(classId, hairStyle, hairColor, outfitColor, 0, -1);
        }

        /// <summary>The same with the face (0..MaxFaceStyle) and eye colour (-1 = the face's own iris, else 0..MaxEyeColor) of a class with face layers.</summary>
        public static CharacterAppearanceData ForNewCharacter(string classId, int hairStyle, int hairColor, int outfitColor, int faceStyle, int eyeColor)
        {
            if (hairStyle < 0 || hairStyle > MaxHairStyle || hairColor < 0 || hairColor >= HairColorCount || outfitColor < 0 || outfitColor >= OutfitColorCount) return null;
            if (faceStyle < 0 || faceStyle > MaxFaceStyle || eyeColor < -1 || eyeColor > MaxEyeColor) return null;
            return new CharacterAppearanceData { classId = classId, stored = true, hairStyle = hairStyle, hairColorIndex = hairColor, outfitColorIndex = outfitColor, faceStyle = faceStyle, eyeColorIndex = eyeColor };
        }

        /// <summary>The creation screen's Random button: any style the class has art for (styleCount, at least 1), any hair and outfit colour.</summary>
        public static CharacterAppearanceData RandomNew(string classId, int styleCount, Random rng)
        {
            return ForNewCharacter(classId, rng.Next(Math.Max(1, Math.Min(styleCount, MaxHairStyle + 1))), rng.Next(HairColorCount), rng.Next(OutfitColorCount));
        }

        /// <summary>Random with the face too: faceCount faces (0 or 1 = no choice: face 0), eyeCount eye colours (0 = no choice: -1, the face's own).
        /// Draws style, hair, outfit first like RandomNew, so a class without face layers rolls the same looks as before.</summary>
        public static CharacterAppearanceData RandomNew(string classId, int styleCount, int faceCount, int eyeCount, Random rng)
        {
            CharacterAppearanceData a = RandomNew(classId, styleCount, rng);
            if (faceCount > 1) a.faceStyle = rng.Next(Math.Min(faceCount, MaxFaceStyle + 1));
            if (eyeCount > 0) a.eyeColorIndex = rng.Next(Math.Min(eyeCount, MaxEyeColor + 1));
            return a;
        }

        /// <summary>A copy with every colour not chosen filled in from the seed (SeedFor). Chosen values and the headgear stay.</summary>
        public CharacterAppearanceData Resolved(string seed)
        {
            CharacterAppearanceData r = Clone();
            if (r.hairColorIndex < 0) r.hairColorIndex = PickHair(seed);
            if (r.outfitColorIndex < 0) r.outfitColorIndex = PickOutfit(seed);
            return r;
        }

        /// <summary>The seed of the deterministic pick: the character name (case-insensitive; stable across maps and reconnects), else the net id.</summary>
        public static string SeedFor(string name, int netId)
        {
            return !string.IsNullOrEmpty(name) ? "n:" + name.Trim().ToLowerInvariant() : "id:" + netId;
        }

        public static int PickHair(string seed) { return (int)(Hash(seed) % HairColorCount); }
        public static int PickOutfit(string seed) { return (int)((Hash(seed) / HairColorCount) % OutfitColorCount); }

        /// <summary>A small extra per-hero number from the seed in [0, 1): crowd animation phase / scale (HeroRenderer). Independent of the colour picks.</summary>
        public static float Unit(string seed, int salt)
        {
            uint h = Hash(seed + "#" + salt);
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        /// <summary>FNV-1a over UTF-16 code units: string.GetHashCode differs between processes in .NET, this does not.</summary>
        public static uint Hash(string s)
        {
            uint h = 2166136261u;
            if (s != null) foreach (char c in s) { h ^= c; h *= 16777619u; }
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; // final mix: similar names ("bot1", "bot2") still spread over the palette
            return h;
        }

        // ---- wire (NetAppearance) ----

        public static byte ColorToWire(int index) { return index < 0 || index > 254 ? WireNone : (byte)index; }
        public static int ColorFromWire(byte b, int count) { return b == WireNone || b >= count ? -1 : b; }

        /// <summary>The look of another hero from its NetAppearance bytes (stored = something was chosen).</summary>
        public static CharacterAppearanceData FromWire(string classId, byte hairStyle, byte hairColor, byte outfitColor, byte headgear)
        {
            return FromWire(classId, hairStyle, hairColor, outfitColor, headgear, 0, WireNone);
        }

        /// <summary>The same with the face style and eye colour bytes (protocol 39; eye 255 = the face's own iris colour).</summary>
        public static CharacterAppearanceData FromWire(string classId, byte hairStyle, byte hairColor, byte outfitColor, byte headgear, byte faceStyle, byte eyeColor)
        {
            var a = new CharacterAppearanceData
            {
                classId = classId, hairStyle = hairStyle, equippedHeadgearId = headgear,
                hairColorIndex = ColorFromWire(hairColor, HairColorCount), outfitColorIndex = ColorFromWire(outfitColor, OutfitColorCount),
                faceStyle = faceStyle, eyeColorIndex = eyeColor == WireNone ? -1 : eyeColor,
            };
            a.stored = a.HasHairColor || a.HasOutfitColor || hairStyle != 0 || headgear != 0 || faceStyle != 0 || a.eyeColorIndex >= 0;
            return a;
        }

        // ---- InvOp.Appearance text: "style,hairColor,outfitColor[,faceStyle,eyeColor]" (the client never sends a headgear) ----

        /// <summary>3 fields when the face is the default (face 0, own eye colour: what an older server reads), else 5.</summary>
        public string ToOpText()
        {
            string t = hairStyle + "," + hairColorIndex + "," + outfitColorIndex;
            return faceStyle == 0 && eyeColorIndex == -1 ? t : t + "," + faceStyle + "," + eyeColorIndex;
        }

        /// <summary>Parses an InvOp.Appearance request onto a copy of `current` (headgear kept; 3 fields also keep the face and eye colour).
        /// False for garbage or out-of-range numbers.</summary>
        public static bool TryApplyOpText(string text, CharacterAppearanceData current, out CharacterAppearanceData result)
        {
            result = null;
            if (string.IsNullOrEmpty(text) || text.Length > 24) return false;
            string[] p = text.Split(',');
            int s, h, o, f = 0, e = -1;
            if ((p.Length != 3 && p.Length != 5) || !int.TryParse(p[0], out s) || !int.TryParse(p[1], out h) || !int.TryParse(p[2], out o)) return false;
            if (p.Length == 5 && (!int.TryParse(p[3], out f) || !int.TryParse(p[4], out e))) return false;
            if (s < 0 || s > MaxHairStyle || h < -1 || h >= HairColorCount || o < -1 || o >= OutfitColorCount) return false;
            if (f < 0 || f > MaxFaceStyle || e < -1 || e > MaxEyeColor) return false;
            result = (current ?? Unset(null)).Clone();
            result.stored = true;
            result.hairStyle = s; result.hairColorIndex = h; result.outfitColorIndex = o;
            if (p.Length == 5) { result.faceStyle = f; result.eyeColorIndex = e; }
            return true;
        }

        public bool SameLook(CharacterAppearanceData o)
        {
            return o != null && stored == o.stored && hairStyle == o.hairStyle && hairColorIndex == o.hairColorIndex && outfitColorIndex == o.outfitColorIndex && equippedHeadgearId == o.equippedHeadgearId
                && faceStyle == o.faceStyle && eyeColorIndex == o.eyeColorIndex;
        }

        // ---- migration from the device-only CharacterLookPrefs (style + dye preset) ----

        /// <summary>Index of the palette colour nearest to rgb (0xRRGGBB, squared distance weighted 3:4:2 like the eye); -1 for an empty palette.</summary>
        public static int NearestColor(int rgb, int[] palette)
        {
            int best = -1;
            long bestD = long.MaxValue;
            for (int i = 0; palette != null && i < palette.Length; i++)
            {
                int dr = ((rgb >> 16) & 255) - ((palette[i] >> 16) & 255), dg = ((rgb >> 8) & 255) - ((palette[i] >> 8) & 255), db = (rgb & 255) - (palette[i] & 255);
                long d = 3L * dr * dr + 4L * dg * dg + 2L * db * db;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>The stored look built from an old device choice: the style as is, the dye preset's colour (or none: -1) mapped to the nearest palette hair colour.</summary>
        public static CharacterAppearanceData FromLegacyLook(CharacterAppearanceData current, int style, int dyeRgbOrMinus1, int[] hairPalette)
        {
            CharacterAppearanceData a = (current ?? Unset(null)).Clone();
            a.stored = true;
            a.hairStyle = style < 0 || style > MaxHairStyle ? 0 : style;
            a.hairColorIndex = dyeRgbOrMinus1 < 0 ? a.hairColorIndex : NearestColor(dyeRgbOrMinus1, hairPalette);
            return a;
        }
    }
}
