using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// World-atmosphere quality (review 8, spec section 4): High / Medium / Low, saved per device (PlayerPrefs), default High, shown as a segment row in the
    /// Settings window. Per layer `group`: air (leaves, seeds, pollen, grass slivers) 100 / 70 / 40 %, specks (motes, dust, fireflies) 100 / 60 / off,
    /// shaft and wind on / on / off, canopy sway on / on / off. Canopy shadows, entity shading, contact shadow, map grade and day / night are always on.
    /// Dev override without saving: `--atm-quality low|medium|high`.
    /// </summary>
    public static class AtmosphereQuality
    {
        public enum Level { Low = 0, Medium = 1, High = 2 }
        const string Key = "zenonia.atmosphere.quality";
        static bool loaded; static Level level = Level.High;

        public static Level Current { get { Load(); return level; } }

        public static void Set(Level l)
        {
            Load(); level = l;
            try { PlayerPrefs.SetInt(Key, (int)l); PlayerPrefs.Save(); } catch (System.Exception) { }
        }

        static void Load()
        {
            if (loaded) return; loaded = true;
            level = (Level)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)Level.High), 0, 2);
            string[] a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "--atm-quality");
            if (!ReleaseBuild.IsRelease && i >= 0 && i + 1 < a.Length)
            {
                string v = a[i + 1].ToLowerInvariant();
                level = v == "low" ? Level.Low : v == "medium" ? Level.Medium : Level.High;
            }
        }

        /// <summary>Share of a layer group that exists at the current level (0 = the layer is hidden).</summary>
        public static float Factor(string group)
        {
            Level l = Current;
            switch (group)
            {
                case "air": case "dust": return l == Level.High ? 1f : l == Level.Medium ? 0.7f : 0.4f;
                case "specks": return l == Level.High ? 1f : l == Level.Medium ? 0.6f : 0f;
                case "shaft": case "wind": case "drift3": return l == Level.Low ? 0f : 1f;   // drift3: the gust-only sand streak
                case "drift": return 1f;
                case "drift2": return l == Level.Low ? 0f : 1f;                                // the second sand streak shape: Low keeps C1 only
                case "snowfar": return l == Level.High ? 1f : l == Level.Medium ? 0.71f : 0.34f;   // review 14 tiers: Far 35 / 25 / 12 (snow keeps Far + Mid even at Low)
                case "snowmid": return l == Level.High ? 1f : l == Level.Medium ? 0.70f : 0.42f;   // Mid 35 / 25 / 15
                case "snowhero": return l == Level.High ? 1f : l == Level.Medium ? 0.67f : 0.45f;  // Hero flakes 9 / 6 / 4
                case "snownear": return l == Level.High ? 1f : l == Level.Medium ? 0.5f : 0f;      // Near 12 / 6 / 0
                case "snowpowder": return l == Level.High ? 1f : l == Level.Medium ? 0.5f : 0f;    // gust powder 13 / 6-8 / off
                case "mist1": return l == Level.Low ? 0f : 1f;                                       // mist: 2 / 1 / off
                case "mist2": return l == Level.High ? 1f : 0f;
                case "snowdrift": return l == Level.Low ? 0f : 1f;
                case "snowdrift2": return l == Level.High ? 1f : 0f;                                        // the second simultaneous streak / gust extras: High only
                case "heat": return l == Level.High ? 1f : 0f;                                                       // sand drift stays on at Low (the biome signature), spawn interval x2 there
                default: return 1f;
            }
        }

        public static bool SwayOn { get { return Current != Level.Low && !MapAtmosphereDebug.NoSway; } }
    }
}
