using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>A render-only Sweet Citadel piece (bush, flower, crumbs, the tea rug, the teapot / cups on the table): x = foot centre, y = foot line,
    /// in tiles from the top-left, sub-tile. SortY &gt; 0: drawn with the y-sort of that tile line + Layer (things standing ON the tea table sort with it).</summary>
    public struct SweetDecor
    {
        public string Type; public float X, Y, SortY, Scale; public int Layer; public bool Flat, Flip;
        /// <summary>Colour multiply (1 = as painted; the blocking hedge rows of map 2 use ~0.85 so they read as a barrier, not decoration).</summary>
        public float Tint;
        /// <summary>"castle": fallback castle art of Sweet Citadel 2, hidden once the castle hook sprites exist; "" otherwise.</summary>
        public string Group;
    }

    /// <summary>Sweet Citadel 2 castle hook (15/12/2026): the castle-v4 sprites (Resources/Sprites/village/props/&lt;Base&gt;, &lt;Top&gt;) drawn at one
    /// anchor (x = foot centre, y = foot line, tiles; Scale 1 = 64 px / tile): Base flat under every unit (terrace, stairs), Top y-sorted at SortY.
    /// Tools/build-sweet-citadel2-map.py copies the art from Assets/ArtLibrary/sweet-citadel/castle-v4/ and the anchor from its castle-meta.json.</summary>
    public struct SweetCastleHook
    {
        public string Base, Top; public float X, Y, Scale, SortY;
    }

    /// <summary>A steam source (teapot spout, cup): point in tiles from the top-left, puffs per second, puff size factor (1 = teapot), SortY = y-sort line of what it sits on.</summary>
    public struct SweetEmitter
    {
        public string Kind; public float X, Y, Rate, Size, SortY;
    }

    /// <summary>
    /// Prop placement of Sweet Citadel map 1, read from a JSON text asset (Resources/Data/maps/sweet-citadel1-props.json, written by
    /// Tools/place-sweet-citadel1-props.py): big tables stay out of static C# initialisers (Sunshore StackOverflow 13/12/2026, docs/map-design-rules.md).
    /// "props" are blocking MapProps (collision on client and server alike), "decor" and "emitters" are client pictures only (SweetCitadelAmbience).
    /// The parser only knows this flat format (objects of string / number / bool fields), so it also runs in the dotnet tests without Unity.
    /// </summary>
    public sealed class SweetCitadelPropData
    {
        // Sampled every quarter tile from north to south (centre x, half width).
        public Vector2[] River = new Vector2[0];
        public MapProp[] Props = new MapProp[0];
        public SweetDecor[] Decor = new SweetDecor[0];
        public SweetEmitter[] Emitters = new SweetEmitter[0];
        public SweetCastleHook[] Castle = new SweetCastleHook[0];

        static readonly Regex ObjectRx = new Regex(@"\{[^{}]*\}");
        static readonly Regex FieldRx = new Regex("\"(\\w+)\"\\s*:\\s*(\"([^\"]*)\"|true|false|-?[0-9.]+)");

        /// <summary>Reads `resourcePath` (Resources path without extension); a missing file gives an empty set and a warning.</summary>
        public static SweetCitadelPropData Load(string resourcePath)
        {
            var d = new SweetCitadelPropData();
            string text = ReadText(resourcePath);
            if (text == null) { Debug.LogWarning("[ZenoniaProto] missing map data Resources/" + resourcePath + ".json"); return d; }
            var river = new List<Vector2>();
            foreach (Dictionary<string, string> o in Objects(text, "river"))
                river.Add(new Vector2(Num(o, "x"), Num(o, "half")));
            d.River = river.ToArray();
            var props = new List<MapProp>();
            foreach (Dictionary<string, string> o in Objects(text, "props"))
                props.Add(new MapProp(Str(o, "type"), (int)Num(o, "x"), (int)Num(o, "y")));
            var decor = new List<SweetDecor>();
            foreach (Dictionary<string, string> o in Objects(text, "decor"))
                decor.Add(new SweetDecor { Type = Str(o, "type"), X = Num(o, "x"), Y = Num(o, "y"), SortY = Num(o, "sortY"), Layer = (int)Num(o, "layer"),
                                           Flat = Num(o, "flat") > 0f, Flip = Str(o, "flip") == "true", Scale = o.ContainsKey("scale") ? Num(o, "scale") : 1f, Group = Str(o, "group"),
                                           Tint = o.ContainsKey("tint") ? Num(o, "tint") : 1f });
            var em = new List<SweetEmitter>();
            foreach (Dictionary<string, string> o in Objects(text, "emitters"))
                em.Add(new SweetEmitter { Kind = Str(o, "kind"), X = Num(o, "x"), Y = Num(o, "y"), Rate = Num(o, "rate"), Size = Num(o, "size"), SortY = Num(o, "sortY") });
            var castle = new List<SweetCastleHook>();
            foreach (Dictionary<string, string> o in Objects(text, "castleHook"))
                castle.Add(new SweetCastleHook { Base = Str(o, "base"), Top = Str(o, "top"), X = Num(o, "x"), Y = Num(o, "y"), Scale = o.ContainsKey("scale") ? Num(o, "scale") : 1f, SortY = Num(o, "sortY") });
            d.Props = props.ToArray(); d.Decor = decor.ToArray(); d.Emitters = em.ToArray(); d.Castle = castle.ToArray();
            return d;
        }

        /// <summary>The objects of the array under "key": [ ... ] (flat objects only).</summary>
        static IEnumerable<Dictionary<string, string>> Objects(string text, string key)
        {
            int a = text.IndexOf("\"" + key + "\"", System.StringComparison.Ordinal);
            if (a < 0) yield break;
            int open = text.IndexOf('[', a), close = text.IndexOf(']', open + 1);
            if (open < 0 || close < 0) yield break;
            foreach (Match m in ObjectRx.Matches(text.Substring(open, close - open)))
            {
                var o = new Dictionary<string, string>();
                foreach (Match f in FieldRx.Matches(m.Value)) o[f.Groups[1].Value] = f.Groups[3].Success ? f.Groups[3].Value : f.Groups[2].Value;
                yield return o;
            }
        }

        static string Str(Dictionary<string, string> o, string k) { string v; return o.TryGetValue(k, out v) ? v : ""; }

        static float Num(Dictionary<string, string> o, string k)
        {
            string v; float f;
            if (!o.TryGetValue(k, out v)) return 0f;
            if (v == "true") return 1f;
            return float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : 0f;
        }

        /// <summary>Unity (client, zone server): the TextAsset. Without Unity (dotnet tests): the file under Assets/Resources, found from the run directory up.</summary>
        static string ReadText(string resourcePath)
        {
#if UNITY_5_3_OR_NEWER
            TextAsset ta = Resources.Load<TextAsset>(resourcePath);
            return ta != null ? ta.text : null;
#else
            string dir = System.AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir))
            {
                string f = System.IO.Path.Combine(dir, "Assets", "Resources", resourcePath + ".json");
                if (System.IO.File.Exists(f)) return System.IO.File.ReadAllText(f);
                dir = System.IO.Path.GetDirectoryName(dir.TrimEnd('/', '\\'));
            }
            return null;
#endif
        }
    }
}
