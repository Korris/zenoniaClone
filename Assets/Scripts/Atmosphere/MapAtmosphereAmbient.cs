using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// A map's own ambient-by-hour profile (spec 4.4) fed into the EXISTING day / night screen grade (DayNightCycle): the keys replace the global palette's
    /// colour / brightness / saturation on that map, so nothing darkens twice. Hero halo (Lights) and the night lift still come from DayNightPalette.
    /// Colour = lerp(white, tint, tintStrength); keys wrap over midnight, linear between them. Null when the map has no `ambient` keys or atmosphere is off.
    /// </summary>
    public static class MapAtmosphereAmbient
    {
        static string mapId; static MapAtmosphereConfig.AmbientKey[] keys; static Color[] tints;

        /// <summary>Called by MapAtmosphere.Build for the map being built (null config = clears).</summary>
        public static void Set(string id, MapAtmosphereConfig cfg)
        {
            mapId = id; keys = cfg != null ? cfg.ambient : null;
            if (keys == null || keys.Length == 0) { keys = null; return; }
            tints = new Color[keys.Length];
            for (int i = 0; i < keys.Length; i++) { Color c; tints[i] = ColorUtility.TryParseHtmlString(keys[i].tint, out c) ? c : Color.white; }
        }

        public static bool TryGrade(string id, double hour, DayNightGrade basis, out DayNightGrade grade)
        {
            grade = basis;
            if (keys == null || id != mapId) return false;
            float h = (float)DayNightClock.Wrap(hour);
            int n = keys.Length, hi = 0;
            while (hi < n && keys[hi].hour <= h) hi++;
            int ia = (hi - 1 + n) % n, ib = hi % n;
            float ah = keys[ia].hour, bh = keys[ib].hour + (hi >= n ? 24f : 0f), hh = h + (h < ah ? 24f : 0f);
            float t = bh > ah ? Mathf.Clamp01((hh - ah) / (bh - ah)) : 0f;
            t = t * t * (3f - 2f * t);
            Color ca = Color.Lerp(Color.white, tints[ia], keys[ia].tintStrength), cb = Color.Lerp(Color.white, tints[ib], keys[ib].tintStrength);
            Color c = Color.Lerp(ca, cb, t);
            grade.R = c.r; grade.G = c.g; grade.B = c.b;
            grade.Brightness = Mathf.Lerp(keys[ia].brightness, keys[ib].brightness, t);
            grade.Saturation = Mathf.Lerp(keys[ia].saturation, keys[ib].saturation, t);
            return true;
        }
    }
}
