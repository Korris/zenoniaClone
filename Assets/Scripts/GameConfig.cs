using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Shared constants. 1 world unit == 1 world pixel of the web game (hero frame = 24 units, view = 240x160 units).</summary>
    public static class GameConfig
    {
        public const int FramePx = 192;          // hero / walk-monster frame size in source pixels
        public const float FrameUnits = 24f;     // world units a hero frame covers
        public const float FramePpu = FramePx / FrameUnits; // 8 source px per world unit
        public const float BaseViewHeightUnits = 160f; // web: 960x640 canvas at 4x => 160 world px tall
        /// <summary>Gameplay camera zoom-out over the web view, everywhere (user 2026-11-19: "zoom xa luôn kể cả khi ko đánh boss"; ChatGPT camera
        /// comparison: 1.35x for a 20-40 player Wanted fight, 1.15x party, 1.5x 50+). One knob: CameraFollow fits it to small maps (no void outside).</summary>
        public const float WorldZoomOut = 1.35f;
        public const float ViewHeightUnits = BaseViewHeightUnits * WorldZoomOut; // 216
        public const int TileUnits = 16;
        /// <summary>Largest map in tiles; sizes the interest grid of every zone (a smaller map just leaves cells unused).</summary>
        public const int MaxTilesW = 144, MaxTilesH = 100; // Sunshore Beach v2 (13/12/2026) is 144x96 (was 116 for Willowbrook V6 116x66: TileNav overflowed); 100 rows kept for the old 100x100 layouts
        /// <summary>Size of MapRegistry.Current, the map the running code belongs to (a zone server switches it in Zone.Enter).</summary>
        public static int TilesW { get { return MapRegistry.Current.Width; } }
        public static int TilesH { get { return MapRegistry.Current.Height; } }
        public static float MapW { get { return TilesW * TileUnits; } }
        public static float MapH { get { return TilesH * TileUnits; } }
        public static Vector2 HeroStart { get { return MapRegistry.Current.PlayerStart; } } // start tile of the map the sim runs

        public const int OrderStride = 16;       // sub-orders per entity (shadow, gear behind, body, gear front, head, collar...; HeroLayeredView.Ord, 01/12: 8 -> 16 so the head fits above front weapons)
        public const int GroundOrder = -32000;

        /// <summary>Y-sort steps per world unit. sortingOrder is a 16-bit value (-32768..32767) and must stay above GroundOrder (-32000) and
        /// UltimateFx.GroundFxOrder (-31000) for the whole map: |OrderBase| = MapH x OrderSteps x OrderStride. 04/12/2026 (user: the hero vanished,
        /// only name / HP bar / shadow left, in the north half of Aurelith Capital 96x64): it was 4 steps per unit, so after OrderStride went
        /// 8 -> 16 on 01/12 every entity above y = 500 (row 32 of a 64-row map) sorted UNDER the ground painting. 1 step per unit (1/16 tile)
        /// keeps a 100-row map (1600 units) at -25600.</summary>
        public const float OrderSteps = 1f;

        /// <summary>Y-sort base order: lower on screen (smaller y) draws in front.</summary>
        public static int OrderBase(float y)
        {
            return -Mathf.RoundToInt(y * OrderSteps) * OrderStride;
        }
    }

    public static class CombatMath
    {
        /// <summary>Web damage formula: max(1, round(atk * mult * variance(0.9..1.1) - def * 0.5)).</summary>
        public static int Damage(float atk, float mult, float def)
        {
            float v = Random.Range(0.9f, 1.1f);
            return Mathf.Max(1, Mathf.RoundToInt(atk * mult * v - def * 0.5f));
        }
    }
}
