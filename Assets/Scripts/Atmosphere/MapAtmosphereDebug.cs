using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Development-only switches for atmosphere art review (never in a release build, no effect on production behaviour without the flags):
    ///   --atm-off a,b        layers (by config name) not created        --atm-alpha name=0.30   fixed alpha of that layer
    ///   --atm-ignore-hours   layers ignore their hourCurve               --atm-wind E1|E2        force one wind streak (texture name contains Horizontal / Curved)
    ///   --atm-gust           force one wind gust                         --atm-at S              Time.time (seconds since start) at which wind / gust are forced (default 4)
    /// </summary>
    public static class MapAtmosphereDebug
    {
        static string[] args; static bool parsed;
        public static bool IgnoreHours, ForceGust; public static string ForceWind; public static float At = 4f;
        static string sizeName; static float sizePx;
        static string[] off = new string[0]; static string[] alphas = new string[0];

        static void Parse()
        {
            if (parsed) return; parsed = true;
            if (ReleaseBuild.IsRelease) return;
            args = System.Environment.GetCommandLineArgs();
            IgnoreHours = System.Array.IndexOf(args, "--atm-ignore-hours") >= 0;
            ForceGust = System.Array.IndexOf(args, "--atm-gust") >= 0;
            ForceWind = Arg("--atm-wind");
            float at; if (float.TryParse(Arg("--atm-at"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out at)) At = at;
            string sz = Arg("--atm-size");
            if (sz != null) { string[] kv = sz.Split('='); float px; if (kv.Length == 2 && float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out px)) { sizeName = kv[0]; sizePx = px; } }
            string o = Arg("--atm-off"); if (o != null) off = o.Split(',');
            string a = Arg("--atm-alpha"); if (a != null) alphas = a.Split(',');
        }

        static string Arg(string k) { int i = System.Array.IndexOf(args, k); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }

        /// <summary>Fixed width (720p px) for layer `name` from --atm-size name=px, or -1.</summary>
        public static float SizeOverride(string name)
        {
            Parse();
            return sizeName != null && sizeName == name ? sizePx : -1f;
        }

        /// <summary>--atm-anchor0 tx,ty: moves anchor 0 of every anchored layer to this tile (shaft review spot).</summary>
        public static bool Anchor0(out Vector2 tile)
        {
            Parse(); tile = Vector2.zero; string v = Arg("--atm-anchor0");
            if (v == null) return false;
            string[] xy = v.Split(','); float x, y;
            if (xy.Length != 2 || !float.TryParse(xy[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x) || !float.TryParse(xy[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y)) return false;
            tile = new Vector2(x, y); return true;
        }

        static bool hideMonsters, hideParsed; static float nextHide;
        /// <summary>`--atm-hide-monsters` (capture only): every monster renderer is switched off so review shots show only the atmosphere.</summary>
        public static void TickHideMonsters()
        {
            if (!hideParsed) { hideParsed = true; Parse(); hideMonsters = !ReleaseBuild.IsRelease && System.Array.IndexOf(args, "--atm-hide-monsters") >= 0; }
            if (!hideMonsters || Time.time < nextHide) return;
            nextHide = Time.time + 0.5f;
            var all = Monster.All;
            for (int i = 0; i < all.Count; i++) if (all[i] != null) foreach (Renderer r in all[i].GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }

        /// <summary>`--atm-tint name=#RRGGBB`: replaces a layer's colour (sand tint A / B test).</summary>
        public static bool TintOverride(string name, out Color c)
        {
            Parse(); c = Color.white; string v = Arg("--atm-tint");
            if (v == null) return false;
            string[] kv = v.Split('=');
            return kv.Length == 2 && kv[0] == name && ColorUtility.TryParseHtmlString(kv[1], out c);
        }

        /// <summary>`--atm-light-boost X`: multiplies every local light's alpha (diagnostics).</summary>
        public static float LightBoost { get { Parse(); string v = Arg("--atm-light-boost"); float f; return v != null && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) ? f : 1f; } }

        public static bool PortalLegacy { get { Parse(); return System.Array.IndexOf(args, "--atm-portal-legacy") >= 0; } }   // A/B: the round-2 portal profile instead of V1.2
        /// <summary>`--atm-ambient X`: extra multiplier on the dungeon indoor ambient (sweeps without a rebuild).</summary>
        public static float AmbientMul { get { Parse(); string v = Arg("--atm-ambient"); float f; return v != null && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) ? f : 1f; } }
        /// <summary>`--atm-pulse-at S`: first Magical Pulse S seconds after the map loads (review captures), else -1.</summary>
        public static float PulseAt { get { Parse(); string v = Arg("--atm-pulse-at"); float f; return v != null && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) ? f : -1f; } }
        public static bool ForceCombat { get { Parse(); return System.Array.IndexOf(args, "--atm-force-combat") >= 0; } }   // dev: assertion run, combat protection held at full
        public static bool ForceBoss { get { Parse(); return System.Array.IndexOf(args, "--atm-force-boss") >= 0; } }
        public static bool NoSway { get { Parse(); return System.Array.IndexOf(args, "--atm-nosway") >= 0; } }   // freezes tree sway: clean A/B measurements
        /// <summary>`--atm-force-hover`: hero shadow drawn as at 80 % hover height (Harmony shadow A/B shots; the real hover comes from flying / jumping states).</summary>
        public static float ForceHeight { get { Parse(); if (System.Array.IndexOf(args, "--atm-force-jump") >= 0) return 1f; if (System.Array.IndexOf(args, "--atm-force-fly") >= 0) return 0.66f; return System.Array.IndexOf(args, "--atm-force-hover") >= 0 ? 0.33f : -1f; } }   // hero shadow drawn at a fixed height for the A/B shots (hover / fly / jump)
        public static bool NoPlayerLight { get { Parse(); return System.Array.IndexOf(args, "--atm-no-playerlight") >= 0; } }   // overlap test: the hero's own night light pool off
        public static bool NoRim { get { Parse(); return System.Array.IndexOf(args, "--atm-norim") >= 0; } }     // snowflakes without the soft rim
        /// <summary>`--atm-hide-props match,radius`: hides prop sprites whose name contains `match` within `radius` units of the campfire light (capture only: see the flame behind a pine).</summary>
        public static bool HideProps(out string match, out float radius)
        {
            Parse(); match = null; radius = 0f; string v = Arg("--atm-hide-props"); if (v == null) return false;
            string[] p = v.Split(','); float r; if (p.Length != 2 || !float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r)) return false;
            match = p[0]; radius = r; return true;
        }

        public static bool LayerOff(string name) { Parse(); return System.Array.IndexOf(off, name) >= 0; }
        public static bool Hours { get { Parse(); return !IgnoreHours; } }

        /// <summary>Fixed alpha for layer `name` from --atm-alpha name=v, or -1.</summary>
        public static float AlphaOverride(string name)
        {
            Parse();
            foreach (string s in alphas)
            {
                string[] kv = s.Split('=');
                float v;
                if (kv.Length == 2 && kv[0] == name && float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return v;
            }
            return -1f;
        }
    }
}
