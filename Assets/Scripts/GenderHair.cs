using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Hair belongs to the hero's GENDER, not the class (user 29/11/2026): Data/hair/hair-styles.json (Tools/build-gender-hair.py) maps every class
    /// to "male" / "female" (warrior, archer, mechanic, fighter = male; wizard, assassin, cleric = female) and lists each gender's styles (index =
    /// CharacterAppearanceData.hairStyle = H order, display name, grey HairFront sheet + optional HairBack sheet, Sprites/hair/&lt;gender&gt;/&lt;id&gt;/).
    /// A layered class.json opts in with "hairGender": "male" | "female" | "class" (class = look the class up here); HeroLayeredSet then takes
    /// its hair list from here instead of its own "hair" entries. A character-creation UI reads Names(gender) / GenderOf(class).
    /// </summary>
    public static class GenderHair
    {
        [Serializable] class Pair { public string cls, gender; }
        [Serializable] class FileData { public HeroLayeredSet.LayerEntry[] male, female; }

        public const string DataPath = "Data/hair/hair-styles.json";
        static FileData data;
        static Dictionary<string, string> classGender;

        static void Load()
        {
            if (data != null) return;
            data = new FileData();
            classGender = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            TextAsset t = Resources.Load<TextAsset>(DataPath.Replace(".json", ""));
            if (t == null) { Debug.LogWarning("[ZenoniaProto] " + DataPath + " missing: no gender hair"); return; }
            try
            {
                data = JsonUtility.FromJson<FileData>(t.text) ?? new FileData();
                // classGender is a plain JSON object (JsonUtility cannot read dictionaries): parse its "key": "value" pairs by hand
                int i = t.text.IndexOf("\"classGender\"", StringComparison.Ordinal);
                if (i >= 0)
                {
                    int a = t.text.IndexOf('{', i), b = t.text.IndexOf('}', a);
                    foreach (string kv in t.text.Substring(a + 1, b - a - 1).Split(','))
                    {
                        string[] p = kv.Split(':');
                        if (p.Length == 2) classGender[p[0].Trim().Trim('"')] = p[1].Trim().Trim('"');
                    }
                }
            }
            catch (Exception e) { Debug.LogError("[ZenoniaProto] " + DataPath + ": " + e.Message); }
        }

        /// <summary>"male" / "female" for a class (hair-styles.json classGender), "male" when the class is not listed.</summary>
        public static string GenderOf(HeroClass cls)
        {
            Load();
            string g;
            return classGender.TryGetValue(cls.ToString(), out g) ? g : "male";
        }

        /// <summary>The style entries of a gender (index = style), never null.</summary>
        public static HeroLayeredSet.LayerEntry[] Styles(string gender)
        {
            Load();
            HeroLayeredSet.LayerEntry[] s = gender == "female" ? data.female : data.male;
            return s ?? new HeroLayeredSet.LayerEntry[0];
        }

        /// <summary>Display names of a gender's styles (character-creation UI), index = style.</summary>
        public static string[] Names(string gender) { return Array.ConvertAll(Styles(gender), e => e.name); }
    }
}
