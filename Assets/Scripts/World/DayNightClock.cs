using System;

namespace ZenoniaProto
{
    /// <summary>
    /// Engine-free game clock of the day / night cycle (07/12/2026). Every client derives the same hour from real UTC time, so online players
    /// see the same sky without any packet: hour = (UTC minutes since the epoch / CycleMinutes) x 24, offset so the cycle starts at EpochHour.
    /// Offline uses the same formula on the PC clock. Test overrides (`--time`, `--time-speed`, Ctrl+F7) only change this window's view.
    /// </summary>
    public static class DayNightClock
    {
        /// <summary>Real minutes for one full game day. The one place to tune the cycle length.</summary>
        public const double CycleMinutes = 48.0;
        /// <summary>Game hour at the epoch (00:00 UTC 1 Jan 2026).</summary>
        public const double EpochHour = 6.0;
        static readonly DateTime Epoch = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>Game hour [0, 24) shared by every player at this UTC moment.</summary>
        public static double HourAt(DateTime utc)
        {
            double minutes = (utc.ToUniversalTime() - Epoch).TotalMinutes;
            return Wrap(EpochHour + minutes / CycleMinutes * 24.0);
        }

        /// <summary>Game hour for a test view: starts at `startHour` (or the shared hour when negative) and runs `speed` times the normal pace
        /// for `elapsedRealSeconds`; speed 0 freezes it. `offsetHours` is the Ctrl+F7 nudge.</summary>
        public static double TestHour(DateTime utc, double startHour, double speed, double elapsedRealSeconds, double offsetHours)
        {
            double start = startHour >= 0.0 ? startHour : HourAt(utc - TimeSpan.FromSeconds(elapsedRealSeconds));
            return Wrap(start + elapsedRealSeconds / 60.0 / CycleMinutes * 24.0 * speed + offsetHours);
        }

        /// <summary>Any hour folded into [0, 24).</summary>
        public static double Wrap(double hour)
        {
            double h = hour % 24.0;
            return h < 0.0 ? h + 24.0 : h;
        }

        /// <summary>"HH:MM" for logs and the dev readout.</summary>
        public static string Format(double hour)
        {
            int m = (int)Math.Floor(Wrap(hour) * 60.0);
            return (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
        }
    }
}
