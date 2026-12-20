using System;

namespace ZenoniaProto
{
    /// <summary>
    /// Per-map environment profile (World Integration V1.1, Asset-First group B, docs/world-art-direction-rules.md 1a / 4 / 10, 16/12/2026):
    /// the shadow colour, sun direction and unit shadow numbers of ONE map. FakeSun reads the profile of the map on screen; a map without a
    /// profile keeps its old look. Pure data (no UnityEngine) so Tests/dotnet can check the numbers stay inside the rule ranges.
    /// Colours live here per map, never in a global shader variable or a shared material.
    /// </summary>
    public sealed class MapEnvironmentProfile
    {
        public string Name;
        public string[] MapIds;
        /// <summary>Contact shadow colour (0xRRGGBB, dark core under feet / prop bases): the composite multiplies the ground toward it.</summary>
        public int ContactRgb;
        /// <summary>Cast shadow colour on this map's ground (0xRRGGBB, rules section 4 table): units' and props' sun casts.</summary>
        public int CastRgb;
        /// <summary>Screen direction of cast shadows, world y up (normalised by the reader).</summary>
        public float DirX, DirY;
        /// <summary>Contact shadow under the feet: peak alpha (rule 0.30-0.45), width as a share of the body width (0.50-0.70), height as a share of the character height (0.10-0.16).</summary>
        public float ContactAlpha, ContactWidth, ContactHeight;
        /// <summary>Directional cast of a standing unit: alpha (rule 0.15-0.25) and length as a share of the character height (0.35-0.50).</summary>
        public float CastAlpha, CastLength;
        /// <summary>Darkest a pixel may get from overlapping shadows (rule: total at most 0.60).</summary>
        public float AlphaCap;

        public float ContactR { get { return Ch(ContactRgb, 16); } }
        public float ContactG { get { return Ch(ContactRgb, 8); } }
        public float ContactB { get { return Ch(ContactRgb, 0); } }
        public float CastR { get { return Ch(CastRgb, 16); } }
        public float CastG { get { return Ch(CastRgb, 8); } }
        public float CastB { get { return Ch(CastRgb, 0); } }
        static float Ch(int rgb, int shift) { return ((rgb >> shift) & 0xFF) / 255f; }

        // Sun from the upper left, shadows toward the lower right (rules section 4), same vector as the shared 2D FakeSun.
        const float LowerRightX = 0.75f, LowerRightY = -0.66f;

        /// <summary>Every profiled map. Values: ChatGPT 16/12 (world-art-direction-rules 4 / 10) and the coordinator's answers of 16/12.
        /// Casts: the shadow composite MULTIPLIES the ground, so the rules' light "shadow on that ground" colours (sweets #9F7F88, snow #8C9CB5)
        /// at the cast alphas 0.15-0.25 darkened the ground only ~5-8 % and the tree / unit casts vanished (in-game A/B 16/12). Those maps keep the
        /// map's core colour for casts too; Sunshore: #A38A6F read far too light in game (16/12), so its casts use a slightly warmer, sandier core #73594E.</summary>
        public static readonly MapEnvironmentProfile[] All =
        {
            // Sweet Citadel casts 0.37 H (V6.4, ChatGPT 16/12: monster casts too long, -12 %)
            new MapEnvironmentProfile { Name = "Sweet Citadel", MapIds = new[] { "sweetCitadel1", "sweetCitadel2" }, ContactRgb = 0x684B58, CastRgb = 0x684B58,
                DirX = LowerRightX, DirY = LowerRightY, ContactAlpha = 0.40f, ContactWidth = 0.62f, ContactHeight = 0.13f, CastAlpha = 0.20f, CastLength = 0.37f, AlphaCap = 0.55f },
            // Sunshore keeps the painted sun (right, ~8 deg up) until the beach is repainted; cast = warm sandy core #73594E (the review's #A38A6F vanished in game, 16/12),
            // contact = the shared core #684F59 (rules section 4)
            new MapEnvironmentProfile { Name = "Sunshore", MapIds = new[] { "sunshoreBeach1", "sunshoreBeach2" }, ContactRgb = 0x684F59, CastRgb = 0x73594E,
                DirX = 0.990f, DirY = 0.139f, ContactAlpha = 0.42f, ContactWidth = 0.62f, ContactHeight = 0.13f, CastAlpha = 0.22f, CastLength = 0.42f, AlphaCap = 0.58f },
            new MapEnvironmentProfile { Name = "Frost Hollow", MapIds = new[] { "frostHollow", "frostHollowChristmas" }, ContactRgb = 0x74849B, CastRgb = 0x74849B,
                DirX = LowerRightX, DirY = LowerRightY, ContactAlpha = 0.36f, ContactWidth = 0.62f, ContactHeight = 0.13f, CastAlpha = 0.18f, CastLength = 0.40f, AlphaCap = 0.50f },
            new MapEnvironmentProfile { Name = "Willowbrook Village", MapIds = new[] { "tauWillowbrookVillage" }, ContactRgb = 0x756052, CastRgb = 0x756052,
                DirX = LowerRightX, DirY = LowerRightY, ContactAlpha = 0.38f, ContactWidth = 0.62f, ContactHeight = 0.13f, CastAlpha = 0.18f, CastLength = 0.40f, AlphaCap = 0.50f },
        };

        /// <summary>The profile of a map id, or null (map keeps its current shadows).</summary>
        public static MapEnvironmentProfile For(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return null;
            foreach (MapEnvironmentProfile p in All)
                if (Array.IndexOf(p.MapIds, mapId) >= 0) return p;
            return null;
        }
    }

    /// <summary>Ground shadow of one standing unit under a profile, in world units (pure math, tested in Tests/dotnet).</summary>
    public struct UnitShadowShape
    {
        /// <summary>Contact ellipse half axes (x across, y depth) and peak alpha.</summary>
        public float ContactRx, ContactRy, ContactAlpha;
        /// <summary>Cast: length along the sun, half width across it, alpha (0 = none).</summary>
        public float CastLength, CastHalfWidth, CastAlpha;

        /// <summary>
        /// bodyWidth: drawn body width; height: drawn character height; lift01: 0 on the ground .. 1 fully airborne (wider, lighter, shorter cast);
        /// fade: the entity's own fade (death, spawn). Alphas are clamped to the profile's cap.
        /// </summary>
        public static UnitShadowShape Compute(MapEnvironmentProfile p, float bodyWidth, float height, float lift01, float fade)
        {
            float k = Clamp01(lift01), f = Clamp01(fade);
            float grow = 1f + 0.35f * k, light = (1f - 0.6f * k) * f;
            var s = new UnitShadowShape();
            s.ContactRx = bodyWidth * p.ContactWidth * 0.5f * grow;
            s.ContactRy = height * p.ContactHeight * 0.5f * grow;
            s.ContactAlpha = Math.Min(p.ContactAlpha, p.AlphaCap) * light;
            s.CastLength = height * p.CastLength * (1f - 0.5f * k);
            s.CastHalfWidth = s.ContactRx * 0.8f;
            s.CastAlpha = Math.Min(p.CastAlpha, p.AlphaCap) * light;
            return s;
        }

        static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
