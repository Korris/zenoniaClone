using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Test-build switches to measure what a map costs per frame (13/12/2026, Sunshore 1080p FPS drop after the 80 px / tile repaint).
    /// Pair with `--fps-log --run-seconds N` and compare runs:
    ///   --perf-off cover,ambience,ground,occluders,scenery,shadowcasts   hide those layers after the map is built
    ///   --perf-mask-res X                                                 ground shadow mask texels per screen pixel (GroundShadowRenderer; Sunshore 1)
    /// Release builds ignore them.
    /// </summary>
    public static class PerfToggles
    {
        static string[] off;
        static float maskRes = -1f;
        static bool parsed;

        static void Parse()
        {
            if (parsed) return;
            parsed = true;
            if (ReleaseBuild.IsRelease) return;
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--perf-off");
            if (i >= 0 && i + 1 < a.Length) off = a[i + 1].ToLowerInvariant().Split(',');
            i = Array.IndexOf(a, "--perf-mask-res");
            float v;
            if (i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) maskRes = v;
        }

        public static bool Off(string what) { Parse(); return off != null && Array.IndexOf(off, what) >= 0; }

        /// <summary>Override of the ground shadow mask resolution, or -1.</summary>
        public static float MaskRes { get { Parse(); return maskRes; } }

        /// <summary>Called by WorldBuilder after the whole map is built.</summary>
        public static void Apply(Transform mapRoot)
        {
            Parse();
            if (off == null || mapRoot == null) return;
            foreach (Transform t in mapRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t == mapRoot) continue;
                string n = t.name;
                bool hide = (Off("cover") && n == "SunshoreGroundCover")
                    || (Off("ambience") && n == "SunshoreAmbience")
                    || (Off("ground") && (n.StartsWith("Ground_", StringComparison.Ordinal) || n == "Ground" || n.StartsWith("GroundPatch_", StringComparison.Ordinal)))
                    || (Off("occluders") && n == "PaintedOccluders")
                    || (Off("scenery") && t.parent == mapRoot && t.GetComponent<SpriteRenderer>() != null && !n.StartsWith("Ground", StringComparison.Ordinal));
                if (hide) t.gameObject.SetActive(false);
            }
            Debug.Log("[ZenoniaProto] perf-off " + string.Join(",", off));
        }
    }
}
