using System;

namespace ZenoniaProto
{
    /// <summary>Screen grade of one moment of the day: colour multiplier, brightness, saturation, shadow lift (night readability) and how strong
    /// the small lights (hero halo, portals) show. Neutral = noon: 1, 1, 1, brightness 1, saturation 1, lift 0, lights 0.</summary>
    public struct DayNightGrade
    {
        public float R, G, B, Brightness, Saturation, Lift, Lights;

        public DayNightGrade(float r, float g, float b, float brightness, float saturation, float lift, float lights)
        { R = r; G = g; B = b; Brightness = brightness; Saturation = saturation; Lift = lift; Lights = lights; }

        public static readonly DayNightGrade Neutral = new DayNightGrade(1f, 1f, 1f, 1f, 1f, 0f, 0f);

        public static DayNightGrade Lerp(DayNightGrade a, DayNightGrade b, float t)
        {
            return new DayNightGrade(L(a.R, b.R, t), L(a.G, b.G, t), L(a.B, b.B, t), L(a.Brightness, b.Brightness, t),
                L(a.Saturation, b.Saturation, t), L(a.Lift, b.Lift, t), L(a.Lights, b.Lights, t));
        }

        /// <summary>The grade pulled toward neutral: strength 1 = full, 0 = no day / night at all (dungeon), 0.6 = a lava map's milder cycle.</summary>
        public DayNightGrade Scaled(float strength) { return Lerp(Neutral, this, Math.Max(0f, Math.Min(1f, strength))); }

        static float L(float a, float b, float t) { return a + (b - a) * t; }
    }

    /// <summary>
    /// Engine-free key moments of the day and the eased blend between them (07/12/2026, colours from the ChatGPT chat "Ngày đêm trong game";
    /// RO Soft Adventure, warm: amber dawn, neutral noon, orange-violet dusk, a readable blue night that never goes black).
    /// Keys must be sorted by hour; the blend wraps from the last key back to the first across midnight.
    /// </summary>
    public static class DayNightPalette
    {
        public struct Key
        {
            public float Hour; public DayNightGrade Grade; public string Name;
            public Key(float hour, string name, DayNightGrade grade) { Hour = hour; Name = name; Grade = grade; }
        }

        // 09/12/2026 user: "khung giờ chỉ để sáng hoặc tối thôi, không có từng giờ nữa": only DAY (neutral, 06:30-17:30) and NIGHT (readable blue,
        // 19:00-05:00), with a 1.5 h plain crossfade between them (no amber dawn / orange-violet dusk tints). Old 9-key palette in git (07/12).
        static readonly DayNightGrade Night = new DayNightGrade(0.72f, 0.80f, 1.08f, 0.68f, 0.74f, 0.045f, 1.00f);
        public static readonly Key[] Keys =
        {
            new Key(0f,    "night",    Night),
            new Key(5f,    "night-end", Night),
            new Key(6.5f,  "day",      DayNightGrade.Neutral),
            new Key(17.5f, "day-end",  DayNightGrade.Neutral),
            new Key(19f,   "nightfall", Night),
        };

        /// <summary>Grade at `hour` (any value, wrapped): smoothstep between the two keys around it.</summary>
        public static DayNightGrade At(double hour)
        {
            float h = (float)DayNightClock.Wrap(hour);
            int n = Keys.Length;
            for (int i = 0; i < n; i++)
            {
                Key a = Keys[i], b = Keys[(i + 1) % n];
                float end = i + 1 < n ? b.Hour : b.Hour + 24f;
                if (h < a.Hour || h >= end) continue;
                float t = (h - a.Hour) / (end - a.Hour);
                return DayNightGrade.Lerp(a.Grade, b.Grade, t * t * (3f - 2f * t));
            }
            return Keys[0].Grade; // h before the first key (first key not at 0): not reached with a key at hour 0
        }

        /// <summary>Name of the key moment at or before `hour` (dev readout).</summary>
        public static string PhaseName(double hour)
        {
            float h = (float)DayNightClock.Wrap(hour);
            string name = Keys[Keys.Length - 1].Name;
            foreach (Key k in Keys) if (h >= k.Hour) name = k.Name;
            return name;
        }
    }
}
