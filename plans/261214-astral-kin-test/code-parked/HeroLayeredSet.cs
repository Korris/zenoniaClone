using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Data of one layered hero (docs/character-appearance-layered-spec.md; formats in Tools/hero_layered_test_sheets.py):
    /// Data/hero-layered/&lt;set&gt;/class.json (hair styles, headgear, weapons, per-frame grips for all 8 Dir8 dirs) pointing at a gender body.json
    /// (cell, feet, anims, head anchors for the 5 painted dirs). Sheets: body/&lt;anim&gt;.png + &lt;anim&gt;-mask.png (+ hand/&lt;anim&gt;.png), rows = painted dirs
    /// down, down-right, right, up-right, up; left dirs are the mirrored right rows. Loaded once per class json and shared by every hero.
    /// </summary>
    public sealed partial class HeroLayeredSet
    {
        [Serializable] public class AnimSpec { public string name; public int frames = 1; }
        [Serializable] public class HeadAnchor { public string anim; public int dir, f; public float x, y, w, angle; }
        [Serializable] class BodyFile { public int cellW = 320, cellH = 256, feetY = 244, bodyPx = 200; public string sheets, fallbackSheets; public AnimSpec[] anims; public HeadAnchor[] head, hip; } // fallbackSheets / hip: HeroLayeredSet.Animal.cs
        // gender (face entries, 29/11): "male" / "female" = offered on the creation screen only to classes of that gender (GenderHair.GenderOf), empty = every class
        [Serializable] public class LayerEntry { public int style, id; public string sheet, accSheet, mask, eyeRamp, mouthSheet, backSheet, name, gender; public int cellW, cellH; public float ax, ay, refW = 1f, drop; public bool hidesHair;
            /// <summary>Whole-head combos (Warrior trickster-baked 30/11): this hair entry is the head drawn WITH face style forFace / this face entry
            /// (iris + brows of that same drawing) belongs to hair style forHair; -1 = any.</summary>
            public int forFace = -1, forHair = -1; }
        [Serializable] public class WeaponEntry { public string part, sheet; public float gx, gy; public bool overHand; public int view, item; } // item: swappable art (sword tier / shield) of the same grips, 29/11
        [Serializable] public class Grip { public string part, anim; public int dir, f, view; public float x, y, angle; public bool behind, flip, overHead, overShield; } // overHead: a front weapon drawn above the head (attack frames only, default off); overShield: a front weapon drawn over a front shield (walk down, 02/12)
        [Serializable] class ClassFile { public string body, hairRamp, hairGender; public string[] eyeRamps, eyeRampNames; public bool fixedOutfit; public int defaultFace, defaultHair, defaultHairColor = -1; public LayerEntry[] hair, headgear, face; public WeaponEntry[] weapons; public Grip[] grips; }

        /// <summary>World height of the body (the paper doll's figure height), as on the RO Soft path.</summary>
        public const float BodyUnits = 20.5f;
        public const int PaintedDirs = 5;

        static readonly Dictionary<string, HeroLayeredSet> Cache = new Dictionary<string, HeroLayeredSet>();

        public int CellW, CellH, FeetY;
        /// <summary>The body keeps its painted outfit (RO Fantasy class bodies): no outfit colour to pick, the mask has no outfit region.</summary>
        public bool FixedOutfit;
        public float Ppu;
        /// <summary>The set's own hair colour (class.json hairRamp "deep,shadow,base,light,line", the Warrior Trickster modular test skin's blond), or null:
        /// the hair is then dyed with the look's palette colour as usual.</summary>
        public Color32[] OwnHairRamp;
        /// <summary>Eye colours of a set with face layers (class.json eyeRamps, each "deep,shadow,base,light,line" like hairRamp; Trickster modular
        /// test skin: ChatGPT Iris Palette V1.0). Only the iris is dyed: face entry `mask` (R = iris), HeroRecolor ramp on the grey iris.</summary>
        public Color32[][] EyeRamps = new Color32[0][];
        /// <summary>Display names of EyeRamps (class.json eyeRampNames, same order), for a character-creation UI; may be shorter than EyeRamps.</summary>
        public string[] EyeRampNames = new string[0];
        string sheets;
        readonly Dictionary<string, int> frames = new Dictionary<string, int>();
        readonly Dictionary<string, HeadAnchor> heads = new Dictionary<string, HeadAnchor>();
        readonly Dictionary<string, Grip> grips = new Dictionary<string, Grip>();
        readonly Dictionary<int, LayerEntry> hair = new Dictionary<int, LayerEntry>(), headgear = new Dictionary<int, LayerEntry>(), face = new Dictionary<int, LayerEntry>();
        readonly Dictionary<long, LayerEntry> comboHair = new Dictionary<long, LayerEntry>(), comboFace = new Dictionary<long, LayerEntry>();
        readonly Dictionary<string, Sprite> weapons = new Dictionary<string, Sprite>();
        readonly HashSet<string> overHand = new HashSet<string>();
        readonly List<string> anims = new List<string>();

        /// <summary>The set behind a class json (resource path without extension), or null when it or its body / sheets are missing.</summary>
        public static HeroLayeredSet Load(string classJson)
        {
            HeroLayeredSet s;
            if (Cache.TryGetValue(classJson, out s)) return s;
            Cache[classJson] = s = TryRead(classJson);
            return s;
        }

        static HeroLayeredSet TryRead(string classJson)
        {
            try
            {
                TextAsset c = Resources.Load<TextAsset>(classJson);
                if (c == null) return null; // this class has no layered art (Fighter): the other renderer paths draw it, no warning
                ClassFile cf = c != null ? JsonUtility.FromJson<ClassFile>(c.text) : null;
                TextAsset b = cf != null && cf.body != null ? Resources.Load<TextAsset>(cf.body) : null;
                BodyFile bf = b != null ? JsonUtility.FromJson<BodyFile>(b.text) : null;
                if (bf == null || bf.anims == null || bf.bodyPx <= 0) { Debug.LogWarning("[ZenoniaProto] layered set " + classJson + " missing or incomplete"); return null; }
                var s = new HeroLayeredSet { CellW = bf.cellW, CellH = bf.cellH, FeetY = bf.feetY, Ppu = bf.bodyPx / BodyUnits, sheets = bf.sheets, fallbackSheets = bf.fallbackSheets, FixedOutfit = cf.fixedOutfit };
                s.ReadAnimal(c.text, bf.hip); // Astral Kin ears / tail + hip anchors (HeroLayeredSet.Animal.cs), absent on every other set
                foreach (AnimSpec a in bf.anims) { s.frames[a.name] = Mathf.Max(1, a.frames); s.anims.Add(a.name); }
                if (bf.head != null) foreach (HeadAnchor h in bf.head) s.heads[Key(h.anim, h.dir, h.f)] = h;
                if (cf.grips != null) foreach (Grip g in cf.grips) s.grips[g.part + "|" + Key(g.anim, g.dir, g.f)] = g;
                // hairGender (29/11): the hair list belongs to the hero's gender (GenderHair, Data/hair/hair-styles.json), not to this class json
                // defaultHair (29/11): the class's own default style of the shared gender list comes first (style 0 = defaultHair, the list wraps), so a new
                // character / old save with hair 0 wears the class look (Wizard long hair, Assassin ponytail) and every style stays reachable
                if (!string.IsNullOrEmpty(cf.hairGender))
                {
                    s.HairGender = cf.hairGender;
                    var list = new List<LayerEntry>(GenderHair.Styles(cf.hairGender));
                    int n = list.Count, k = n > 0 ? ((cf.defaultHair % n) + n) % n : 0;
                    foreach (LayerEntry e in list) s.hair[n > 0 ? ((e.style - k) % n + n) % n : e.style] = e;
                }
                else if (cf.hair != null)
                    foreach (LayerEntry e in cf.hair)
                    {
                        if (e.forFace >= 0) s.comboHair[Combo(e.style, e.forFace)] = e;
                        if (e.forFace < 0 || !s.hair.ContainsKey(e.style)) s.hair[e.style] = e;
                    }
                if (cf.headgear != null) foreach (LayerEntry e in cf.headgear) s.headgear[e.id] = e;
                if (cf.face != null)
                    foreach (LayerEntry e in cf.face)
                    {
                        if (e.forHair >= 0) s.comboFace[Combo(e.forHair, e.style)] = e;
                        if (e.forHair < 0 || !s.face.ContainsKey(e.style)) s.face[e.style] = e;
                    }
                if (cf.weapons != null)
                    foreach (WeaponEntry w in cf.weapons)
                    {
                        Texture2D t = SpriteSheet.TryLoad(w.sheet);
                        if (t != null) s.weapons[WeaponKey(w.part, w.view, w.item)] = SpriteSheet.Whole(w.sheet, s.Ppu, new Vector2(w.gx / t.width, 1f - w.gy / t.height));
                        int n; s.itemCount.TryGetValue(w.part, out n); s.itemCount[w.part] = Mathf.Max(n, w.item + 1);
                        if (w.overHand) s.overHand.Add(w.part);
                    }
                s.OwnHairRamp = ParseRamp(cf.hairRamp);
                s.DefaultFace = cf.defaultFace; // 29/11: female classes 7 (Radiant): face 0 is a male face
                s.DefaultHairColor = cf.defaultHairColor; // 29/11: palettes.json index a new character of this class starts with, -1 = none
                if (cf.eyeRamps != null) s.EyeRamps = Array.FindAll(Array.ConvertAll(cf.eyeRamps, ParseRamp), r => r != null);
                if (cf.eyeRampNames != null) s.EyeRampNames = cf.eyeRampNames;
                return s.BodyGrid(s.anims[0]) != null ? s : null;
            }
            catch (Exception e) { Debug.LogError("[ZenoniaProto] layered set " + classJson + ": " + e.Message); return null; }
        }

        static string Key(string anim, int dir, int f) { return anim + "|" + dir + "|" + f; }

        /// <summary>A part's art per view (view 0 = the plain part name): e.g. the Trickster shield seen from the front, the back or edge-on, picked per grip.</summary>
        static string WeaponKey(string part, int view, int item = 0) { string k = view == 0 ? part : part + "@" + view; return item == 0 ? k : k + "#" + item; }
        readonly Dictionary<string, int> itemCount = new Dictionary<string, int>();
        /// <summary>Swappable arts of a part (class.json weapons[].item: sword tiers, shields); 1 when the part has a single art.</summary>
        public int ItemCount(string part) { int n; return itemCount.TryGetValue(part, out n) ? n : 1; }

        static Color32[] ParseRamp(string csv)
        {
            if (string.IsNullOrEmpty(csv)) return null;
            string[] p = csv.Split(',');
            if (p.Length != 5) return null;
            var r = new Color32[5];
            for (int i = 0; i < 5; i++) { Color c; if (!ColorUtility.TryParseHtmlString(p[i].Trim(), out c)) return null; r[i] = c; }
            return r;
        }

        public bool HasAnim(string anim) { return frames.ContainsKey(anim); }
        public int Frames(string anim) { int n; return frames.TryGetValue(anim, out n) ? n : 1; }

        /// <summary>The painted anim a game anim draws: its own sheet, else idle (idle / hurt / death), walk (walk / dash), else attack&lt;digit&gt; or the first attack.</summary>
        public string Resolve(string anim)
        {
            if (anim != null && frames.ContainsKey(anim)) return anim;
            if (anim == null || anim == "idle" || anim == "hurt" || anim == "death") return "idle";
            if (anim == "walk" || anim == "dash") return frames.ContainsKey("walk") ? "walk" : "idle";
            char last = anim[anim.Length - 1];
            if (char.IsDigit(last) && frames.ContainsKey("attack" + last)) return "attack" + last;
            foreach (string a in anims) if (a.StartsWith("attack", StringComparison.Ordinal)) return a;
            return "idle";
        }

        public Sprite[][] BodyGrid(string anim) { return Grid(SheetDir(anim) + anim); }

        readonly Dictionary<string, bool> allDirs = new Dictionary<string, bool>();
        /// <summary>The anim's body sheet has a row for each of the 8 Dir8 dirs (left dirs painted, not mirrored), head anchors and hand rows likewise.</summary>
        public bool AllDirs(string anim)
        {
            bool v;
            if (allDirs.TryGetValue(anim, out v)) return v;
            Sprite[][] g = BodyGrid(anim);
            return allDirs[anim] = g != null && g.Length >= 8;
        }
        /// <summary>Collar overlay of a body drawn OVER the head (shared head standard 30/11: the head ends in neck skin, the body's collar covers
        /// the joint), sheets + "collar/" + anim, or null.</summary>
        public Sprite[][] CollarGrid(string anim) { string d = SheetDir(anim); return SpriteSheet.TryLoad(d + "collar/" + anim) != null ? Grid(d + "collar/" + anim) : null; }
        public Sprite[][] HandGrid(string anim) { string d = SheetDir(anim); return SpriteSheet.TryLoad(d + "hand/" + anim) != null ? Grid(d + "hand/" + anim) : null; }
        public Texture2D Mask(string anim) { return SpriteSheet.TryLoad(SheetDir(anim) + anim + "-mask"); }

        Sprite[][] Grid(string path)
        {
            return SpriteSheet.TryLoad(path) != null ? SpriteSheet.Grid(path, CellW, CellH, Ppu, new Vector2(0.5f, (CellH - FeetY) / (float)CellH)) : null;
        }

        public HeadAnchor Head(string anim, int paintedDir, int f) { HeadAnchor h; return heads.TryGetValue(Key(anim, paintedDir, f), out h) ? h : null; }
        public Grip GripOf(string part, string anim, int dir8, int f) { Grip g; return grips.TryGetValue(part + "|" + Key(anim, dir8, f), out g) ? g : null; }
        public Sprite Weapon(string part, int view = 0, int item = 0)
        {
            Sprite s;
            if (item > 0)
            {
                int n = ItemCount(part);
                item = ((item % n) + n) % n;
                if (item > 0 && weapons.TryGetValue(WeaponKey(part, view, item), out s)) return s;
                if (item > 0 && weapons.TryGetValue(WeaponKey(part, 0, item), out s)) return s;
            }
            if (weapons.TryGetValue(WeaponKey(part, view), out s)) return s;
            return weapons.TryGetValue(part, out s) ? s : null; // a view without its own art: the part's view-0 art
        }
        /// <summary>True when this part is drawn over the hand layer in front of the body (a shield covers the fist that holds it).</summary>
        public bool OverHand(string part) { return overHand.Contains(part); }

        /// <summary>"male" / "female" when the hair list comes from the gender hair set (class.json hairGender, GenderHair), else null.</summary>
        public string HairGender;
        /// <summary>Face shown for faceStyle 0 (the "class default" pick: dev-start, old saves), class.json "defaultFace"; 0 = face 0.</summary>
        public int DefaultFace;
        /// <summary>class.json "defaultHairColor": palettes.json hair index the creation screen starts a new character with (the class's lineup colour), -1 = none.</summary>
        public int DefaultHairColor = -1;

        /// <summary>Hairstyles this set has art for (the character creation offers a style choice only when there is more than one).</summary>
        public int HairStyleCount { get { return hair.Count; } }

        /// <summary>Face styles (brows + eyes + mouth on the head anchor, over a blank-faced bald body: the Trickster modular test skin); 0 = the face is painted on the body.</summary>
        public int FaceStyleCount { get { return face.Count; } }

        /// <summary>Face layer of a style (wraps to style 0), or null when the set paints the face on the body.</summary>
        public LayerEntry Face(int style)
        {
            LayerEntry e;
            if (face.Count == 0) return null;
            if (face.TryGetValue(style, out e)) return e;
            return face.TryGetValue(0, out e) ? e : null;
        }

        /// <summary>Iris mask of a face entry (same layout as its sheet, R = iris weight), or null: that face has no dyeable iris.</summary>
        public Texture2D LayerMask(LayerEntry e) { return e != null && !string.IsNullOrEmpty(e.mask) ? SpriteSheet.TryLoad(e.mask) : null; }

        readonly Dictionary<string, Color32[]> ownEyes = new Dictionary<string, Color32[]>();
        /// <summary>The face's own painted iris colour (entry eyeRamp, "deep,shadow,base,light,line"), or null.</summary>
        public Color32[] OwnEyeRamp(LayerEntry e)
        {
            if (e == null || string.IsNullOrEmpty(e.eyeRamp)) return null;
            Color32[] r;
            if (!ownEyes.TryGetValue(e.eyeRamp, out r)) ownEyes[e.eyeRamp] = r = ParseRamp(e.eyeRamp);
            return r;
        }

        static long Combo(int hairStyle, int faceStyle) { return ((long)hairStyle << 32) | (uint)faceStyle; }

        /// <summary>Head of a (hairstyle, face) pair: the whole-head combo drawn for that pair when the set has one, else Hair(style).</summary>
        public LayerEntry Hair(int style, int faceStyle)
        {
            LayerEntry h = Hair(style), f = Face(faceStyle), e;
            return h != null && f != null && comboHair.TryGetValue(Combo(h.style, f.style), out e) ? e : h;
        }

        /// <summary>Face layer of a (face, hairstyle) pair: the combo's own iris / brow plate when the set has one, else Face(style).</summary>
        public LayerEntry Face(int style, int hairStyle)
        {
            LayerEntry f = Face(style), h = Hair(hairStyle), e;
            return h != null && f != null && comboFace.TryGetValue(Combo(h.style, f.style), out e) ? e : f;
        }

        public LayerEntry Hair(int style)
        {
            LayerEntry e;
            if (hair.TryGetValue(style, out e)) return e;
            return hair.TryGetValue(0, out e) ? e : null; // a style this set has no art for: the default head
        }

        /// <summary>The set's own entry for this hat id (the test set), else the shared hat art of Data/hero-layered/headgear.json once its sheet exists.</summary>
        public LayerEntry Headgear(int id) { LayerEntry e; return id > 0 && headgear.TryGetValue(id, out e) ? e : HeadgearArt.Layer(id); }

        /// <summary>Cell `dir` (painted dir) of a hair / headgear strip, pivot on the entry's anchor point.</summary>
        public Sprite LayerCell(LayerEntry e, int paintedDir) { return e != null ? Cell(e, e.sheet, paintedDir) : null; }

        /// <summary>True when a hair / headgear strip has a cell for each of the 8 Dir8 dirs (left dirs painted, not mirrored).</summary>
        public bool LayerAllDirs(LayerEntry e)
        {
            if (e == null || e.sheet == null) return false;
            bool v;
            if (layerAllDirs.TryGetValue(e.sheet, out v)) return v;
            Sprite[] row = SpriteSheet.TryLoad(e.sheet) != null ? SpriteSheet.Row(SpriteSheet.Grid(e.sheet, e.cellW, e.cellH, Ppu, new Vector2(e.ax / e.cellW, 1f - e.ay / e.cellH)), 0) : null;
            return layerAllDirs[e.sheet] = row != null && row.Length >= 8;
        }
        readonly Dictionary<string, bool> layerAllDirs = new Dictionary<string, bool>();

        /// <summary>True when a hair entry's accessory strip has 8 cells (female baked heads 30/11: a class hair accessory painted for every Dir8 dir).</summary>
        public bool AccessoryAllDirs(LayerEntry e)
        {
            if (e == null || string.IsNullOrEmpty(e.accSheet)) return false;
            bool v;
            if (layerAllDirs.TryGetValue(e.accSheet, out v)) return v;
            Sprite[] row = SpriteSheet.TryLoad(e.accSheet) != null ? SpriteSheet.Row(SpriteSheet.Grid(e.accSheet, e.cellW, e.cellH, Ppu, new Vector2(e.ax / e.cellW, 1f - e.ay / e.cellH)), 0) : null;
            return layerAllDirs[e.accSheet] = row != null && row.Length >= 8;
        }

        /// <summary>Cell of a hair entry's accessory strip (Mechanic goggles: same cells and anchor as the hair), or null.</summary>
        public Sprite AccessoryCell(LayerEntry e, int paintedDir) { return e != null && !string.IsNullOrEmpty(e.accSheet) ? Cell(e, e.accSheet, paintedDir) : null; }

        /// <summary>Cell of a hair entry's HairBack strip (gender hair long styles: drawn behind the body, same cells and anchor as the hair), or null.</summary>
        public Sprite BackCell(LayerEntry e, int paintedDir) { return e != null && !string.IsNullOrEmpty(e.backSheet) ? Cell(e, e.backSheet, paintedDir) : null; }

        /// <summary>Cell of a face entry's mouth strip (Paper Doll V3 FaceMouth: own asset, same cells and anchor as the eyes strip), or null.</summary>
        public Sprite MouthCell(LayerEntry e, int paintedDir) { return e != null && !string.IsNullOrEmpty(e.mouthSheet) ? Cell(e, e.mouthSheet, paintedDir) : null; }

        Sprite Cell(LayerEntry e, string sheet, int paintedDir)
        {
            if (SpriteSheet.TryLoad(sheet) == null) return null;
            Sprite[][] g = SpriteSheet.Grid(sheet, e.cellW, e.cellH, Ppu, new Vector2(e.ax / e.cellW, 1f - e.ay / e.cellH));
            Sprite[] row = SpriteSheet.Row(g, 0);
            return row != null && paintedDir < row.Length ? row[paintedDir] : null;
        }
    }
}
