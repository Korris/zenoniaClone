using System;
using System.Globalization;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The hour this window shows (07/12/2026). Normally DayNightClock.HourAt(UTC now): the same for every player, no packet needed.
    /// Test builds only (ignored in a release build):
    ///   --time H        start at game hour H (0-24); frozen there unless --time-speed is given too
    ///   --time-speed X  run X times the normal pace (from H, or from the shared hour)
    ///   --daynight off  no day / night grade at all (A/B)
    ///   Ctrl+F7 = +1 game hour, Ctrl+Shift+F7 = back to the shared hour (DayNightCycle).
    /// dev-start.json `timeOfDay` / `timeSpeed` act like the two flags when the command line has neither (Editor play).
    /// </summary>
    public static class DayNightTime
    {
        static bool parsed, off;
        static double startHour = -1.0, speed = 1.0, offset;
        static float startedAt;

        static void Parse()
        {
            if (parsed) return;
            parsed = true;
            startedAt = Time.realtimeSinceStartup;
            if (ReleaseBuild.IsRelease) return;
            string[] a = Environment.GetCommandLineArgs();
            off = Arg(a, "--daynight") == "off";
            double h, s;
            bool hasHour = TryNum(Arg(a, "--time"), out h), hasSpeed = TryNum(Arg(a, "--time-speed"), out s);
            if (!hasHour && !hasSpeed)
            {
                float dh, ds;
                DevStartConfig.DayNightOverride(out dh, out ds);
                hasHour = dh >= 0f; h = dh;
                hasSpeed = ds > 0f && Math.Abs(ds - 1f) > 1e-3f; s = ds;
            }
            if (hasHour) { startHour = DayNightClock.Wrap(h); speed = 0.0; }
            if (hasSpeed) speed = Math.Max(0.0, s);
            if (hasHour || hasSpeed) Debug.Log("[ZenoniaProto] day/night test clock: start " + (hasHour ? DayNightClock.Format(startHour) : "shared") + " speed x" + speed.ToString("0.##", CultureInfo.InvariantCulture));
        }

        /// <summary>`--daynight off`: the grade stays neutral.</summary>
        public static bool Off { get { Parse(); return off; } }

        /// <summary>Game hour [0, 24) for this window now.</summary>
        public static double Hour
        {
            get
            {
                Parse();
                if (startHour < 0.0 && speed == 1.0 && offset == 0.0) return DayNightClock.HourAt(DateTime.UtcNow);
                return DayNightClock.TestHour(DateTime.UtcNow, startHour, speed, Time.realtimeSinceStartup - startedAt, offset);
            }
        }

        /// <summary>Ctrl+F7: one game hour forward (test builds).</summary>
        public static void Nudge(double hours) { Parse(); if (!ReleaseBuild.IsRelease) offset += hours; }

        /// <summary>Ctrl+Shift+F7: drop every test override, back to the shared hour.</summary>
        public static void ResetToShared() { Parse(); startHour = -1.0; speed = 1.0; offset = 0.0; }

        static string Arg(string[] a, string key)
        {
            int i = Array.IndexOf(a, key);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        static bool TryNum(string s, out double v)
        {
            v = 0.0;
            return s != null && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
    }
}
