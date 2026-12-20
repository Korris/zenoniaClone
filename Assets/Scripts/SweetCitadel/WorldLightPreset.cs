using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Per-map world-light preset (World Integration group B, 16/12/2026): the numbers of the light map, the world-anchored sun shafts, the unit light
    /// response and the water glints of ONE map. Sweet Citadel 2 = the approved V6.6 values (unchanged); Sunshore Beach 1 / 2 = the user's beach trial.
    /// A map without a preset gets none of it. Read by SweetCitadel2LightMap / SweetCitadel2Rays / SweetCitadel2UnitLight / WorldLightRig.
    /// </summary>
    public sealed class WorldLightPreset
    {
        public string Name;
        public Vector2[] Accents = new Vector2[0];        // accent spots (tiles): light map +AccentBoost, accent shafts
        public Rect[] Fields = new Rect[0];               // monster fields (tiles): no accent shafts, FieldPeak broad shafts
        public Rect[] StrongFields = new Rect[0];         // light map contrast x1.3
        public Rect ShadeBand;                            // extra shade band (castle wall foot), zero = none
        public string ShadeUnderProps = "CottonTree";     // soft shade down-right of these props
        public float ShadeDepth = 0.165f, SunBoost = 0.09f, AccentBoost = 0.12f;
        // shafts
        public float Tilt = 25f, BroadPeak = 0.12f, FieldPeak = 0.13f, AccentPeak = 0.17f, AccentWidth = 1.75f, BroadWidth = 4f, ShaftIntensity = 1f;
        public Rect[] SoftRects = new Rect[0];            // calmer areas (castle front, garden): broad SoftPeak, accent SoftAccentPeak
        public float SoftPeak = 0.11f, SoftAccentPeak = 0.15f;
        // units
        public float ShadeGain = 0.62f, SunGain = 0.72f, MaxBoost = 1.10f;
        // water glints (char of the water tiles, '\0' = none)
        public char WaterChar = '\0';
        public int WaterGlints = 0;
        // shaft grid extent (tiles) and an optional skip test (Sunshore: no cream shafts over the sea, they wash out the turquoise)
        public int MapW = 96, MapH = 92, ShaftRows = 8;
        public System.Func<Vector2, bool> SkipShaft;

        public static readonly WorldLightPreset SweetCitadel2 = new WorldLightPreset
        {
            Name = "Sweet Citadel 2 V6.6",
            Accents = new[] { new Vector2(48f, 21f), new Vector2(84f, 15f), new Vector2(76f, 48f), new Vector2(70f, 42f), new Vector2(21f, 4f), new Vector2(57f, 88f) },
            Fields = new[] { new Rect(18, 66, 16, 16), new Rect(2, 77, 12, 10), new Rect(63, 61, 19, 19), new Rect(52, 65, 6, 11), new Rect(43, 62, 5, 13), new Rect(6, 25, 16, 17), new Rect(8, 9, 11, 11) },
            StrongFields = new[] { new Rect(63, 61, 19, 19), new Rect(52, 65, 6, 11), new Rect(43, 62, 5, 13) },
            ShadeBand = new Rect(24f, 15.5f, 48f, 4.5f),
            SoftRects = new[] { new Rect(24f, 12f, 48f, 14f), new Rect(74f, 7f, 20f, 18f) },
        };

        /// <summary>Sunshore Beach trial (user 16/12: "áp dụng cho bãi biển thử"): Sugar-Knight-field balance, shade under the palms, many glints on the
        /// sea; shafts 35 deg from vertical, top-left to bottom-right, the painted beach light (60 deg read as smears).</summary>
        public static readonly WorldLightPreset Sunshore = new WorldLightPreset
        {
            Name = "Sunshore Beach trial",
            ShadeUnderProps = "Palm", ShadeDepth = 0.14f, SunBoost = 0.09f, AccentBoost = 0.12f,
            Tilt = 35f, BroadPeak = 0.17f, FieldPeak = 0.17f, AccentPeak = 0.21f, AccentWidth = 2.2f, BroadWidth = 4.75f, ShaftIntensity = 2.5f,   // bright sand eats additive light: x2.5 so the shafts read like on the Sweet knight field   // v2 16/12 (user: "sao tui ko thấy tia nắng"): stronger, wider, 35 deg (top-left to bottom-right, with the painted light)
            ShadeGain = 0.75f, SunGain = 0.9f, MaxBoost = 1.12f,
            WaterChar = 'w', WaterGlints = 36,
        };

        /// <summary>The preset of a map id (null = none).</summary>
        public static WorldLightPreset For(string mapId)
        {
            if (mapId == "sweetCitadel2") return SweetCitadel2;
            if (mapId == "sunshoreBeach1" || mapId == "sunshoreBeach2") return Sunshore;
            return null;
        }
    }
}
