using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Particle + swing-trail signature of each enhance band, layered over the glow of HeldEnhanceFx (index = EnhanceStats.VisualBand - 1).
    /// Design by ChatGPT 09/12/2026 (docs/reference/enhance-band-particles-trail/enhance-band-particles-trail-design-chatgpt.txt): only the highest
    /// band's set plays, and every band reads by a different SHAPE and MOTION, not more alpha:
    ///   +7  Flash      single round dot blinking on the outer half of the blade, drifting outward; swing: short solid stroke at the tip
    ///   +9  Twin dart  two streaks chasing each other grip -> tip; swing: a trail broken in two dashes
    ///   +11 Twin star  two diamonds orbiting the tip on a flat ellipse (back half behind the weapon); swing: two parallel trails
    ///   +13 Tri-flame  three pointed embers fanned -35 / 0 / +35 deg off the outer blade, in double bursts; swing: a trail splitting in three, extra burst at the fastest swing
    ///   +15 Inflow     a diamond sucked back INTO the tip (opposite of the +13 fan), next to the tip blade + afterimages; swing: thin solid trail
    /// Units are world units (1 u ~ 4.5 px at 720p). Offhands (shield, book) scale distances by OffhandReach, never the particle size.
    /// </summary>
    public static class EnhanceSparkLooks
    {
        public enum Kind { None, Flash, TwinDart, TwinStar, TriFlame, Inflow }
        public enum TrailKind { None, Solid, Dashed, Parallel, Split }

        public struct Look
        {
            public Kind Kind;
            public float Every, EveryWalk;      // seconds between one emission (a dot, a pair, a double burst) standing / walking
            public float Life, Speed;           // particle life (s), speed (u/s)
            public float W, H;                  // particle size (u): W across, H along its travel
            public TrailKind Trail;
            public float TrailSec, TrailHeadW, TrailTailW, TrailAlpha;
        }

        public static readonly Look[] Looks =
        {
            new Look { Kind = Kind.Flash,    Every = 0.65f, EveryWalk = 0.65f, Life = 0.42f, Speed = 1.5f, W = 1.4f, H = 1.4f, Trail = TrailKind.Solid,    TrailSec = 0.09f, TrailHeadW = 1.4f, TrailTailW = 0.3f, TrailAlpha = 0.72f },
            new Look { Kind = Kind.TwinDart, Every = 0.85f, EveryWalk = 0.65f, Life = 0.45f, Speed = 8f,   W = 1.2f, H = 2.3f, Trail = TrailKind.Dashed,   TrailSec = 0.13f,  TrailHeadW = 1.6f, TrailTailW = 0.4f, TrailAlpha = 0.78f },
            new Look { Kind = Kind.TwinStar, Every = 0.9f,  EveryWalk = 0.9f,  Life = 0f,    Speed = 0f,   W = 1.3f, H = 2.0f, Trail = TrailKind.Parallel, TrailSec = 0.15f,  TrailHeadW = 1.3f, TrailTailW = 0.3f, TrailAlpha = 0.76f },
            new Look { Kind = Kind.TriFlame, Every = 0.95f, EveryWalk = 0.95f, Life = 0.5f,  Speed = 7f,   W = 1.3f, H = 2.6f, Trail = TrailKind.Split,    TrailSec = 0.17f,  TrailHeadW = 2.4f, TrailTailW = 5.0f, TrailAlpha = 0.8f },
            new Look { Kind = Kind.Inflow,   Every = 0.8f,  EveryWalk = 0.8f,  Life = 0.5f,  Speed = 6f,   W = 1.3f, H = 1.8f, Trail = TrailKind.Solid,    TrailSec = 0.14f,  TrailHeadW = 1.6f, TrailTailW = 0.3f, TrailAlpha = 0.62f },
        };

        // ChatGPT review round 1 (09/12, build proofs): trails 90/130/150/170 ms and 15 % denser, drawn over the combo flash; +7 dot half off the
        // blade edge, +9 darts on ONE edge with a clear gap between them (spawned together, DartSpacing apart), +13 fan opened to 45 deg from just past the tip.
        public const float BurstGap = 0.18f, FanDeg = 45f, FanPastTip = 0.8f, EdgeK = 0.085f, DartSpacing = 3.7f; // EdgeK: blade half width ~ share of its length
        public const float TrailBodyAlpha = 0.98f;
        public const float OrbitA = 2.5f, OrbitB = 1.0f, InflowStart = 3f, OffhandReach = 0.7f; // +11 ellipse half axes (along, across the weapon), +15 spawn distance past the tip
        public const float PeakAlpha = 0.85f, BodySat = 0.75f, BodyValMin = 0.6f, BodyValMax = 0.72f;
        public const float ParallelGap = 2.8f, SplitAt = 0.55f, DashGap = 0.2f;                // +11 trail centre distance, +13 split point (share of the trail age), +9 gap share
        // Measured in the build (09/12): the LightTrail / LightParticle edges fade, so a ribbon or mote reads ~60-70 % of its mesh size;
        // these keep the READ size at ChatGPT's numbers.
        public const float TrailWidthK = 1.5f, SparkSizeK = 1.25f;
        public const float FastSwing = 90f;                                                     // tip speed (u/s) that fires the +13 extra burst
        // Budget (ChatGPT): own hero 24 live particles across both hands (offhand gets a third); another hero 8; whole screen 120 with 24 kept for the own hero.
        public const int OwnCap = 24, OtherCap = 8, ScreenCap = 120;

        /// <summary>The band's look, or a None look below +7.</summary>
        public static Look For(int band) { return band >= 1 && band <= Looks.Length ? Looks[band - 1] : default(Look); }

        /// <summary>Alpha-blended body colour: the item's hue, saturated, mid value, so it reads on snow and yellow sand.</summary>
        public static Color Body(Color glow)
        {
            float h, s, v;
            Color.RGBToHSV(glow, out h, out s, out v);
            return Color.HSVToRGB(h, Mathf.Max(s, BodySat), Mathf.Clamp(v, BodyValMin, BodyValMax));
        }
    }
}
