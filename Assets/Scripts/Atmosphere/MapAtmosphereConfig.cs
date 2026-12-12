using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Per-map "world atmosphere" data (11/12/2026, trial: galecrestFrontier). File: Resources/Data/maps/atmosphere/&lt;mapId&gt;.json; a map without a file is untouched.
    /// Everything is a generic layer (air particles, ground drift such as cloud shadows, additive light shafts...), so ChatGPT's art direction is data, not code.
    /// All sizes are world units (16 per tile, the view is ~216 units high); alpha is the final sprite alpha at full day.
    /// </summary>
    [Serializable]
    public sealed class MapAtmosphereConfig
    {
        /// <summary>Tint of the MAP only (ground + occluders), not heroes / monsters / FX / UI. 1 / 1 = unchanged.</summary>
        [Serializable] public sealed class Grade
        {
            public float saturation = 1f, contrast = 1f, pivot = 0.45f;
            public float exposureEv = 0f, highlightCompress = 0f, yellowSat = 1f, greenSat = 1f, orangeSat = 1f, redSat = 1f, blueSat = 1f, cyanSat = 1f; // GF_MapGrade (spec 4.3): EV, compression above 0.7 luma, hue-band saturation
        }

        /// <summary>One hour key of a map's own ambient profile (spec 4.4): tint colour blended in by tintStrength, screen brightness and saturation multipliers.</summary>
        [Serializable] public sealed class AmbientKey { public float hour, tintStrength = 0.15f, brightness = 1f, saturation = 1f; public string tint = "#FFFFFF"; }

        /// <summary>Hour curve of the canopy / dapple shadows: strength multiplier, length multiplier along the sun direction, `warm` 0..1 = share of the dusk shadow tint.</summary>
        [Serializable] public sealed class ShadowHourKey { public float hour, strength = 1f, length = 1f, warm = 0f; }

        /// <summary>A shadow fixed on the map (tree canopy): x, y = world units of its centre at noon (y up), size = width in units.</summary>
        [Serializable] public sealed class ShadowAnchor { public string tex; public float x, y, size, rot, strength = 1f; }

        /// <summary>Occluder (tree top / spire) sway: top leans up to `degrees`, weighted from `startFrac` of the piece height up; random phase + period per piece. 0 = off.</summary>
        [Serializable] public sealed class Sway { public float degrees = 0f, periodMin = 3f, periodMax = 5f, startFrac = 0.35f; }

        [Serializable]
        public sealed class Layer
        {
            public string name = "layer";
            public string[] textures;                    // Resources paths under texRoot, without extension; a missing one is skipped (log once)
            public int count = 4;                        // sprites alive at once (a view-space layer: in the whole view region)
            public string space = "view";                // "view": wraps round the camera view | "map": wraps over the whole map | "screen": fixed view fractions (shafts)
            public string order = "back";                // "ground" (just over the painting), "back" (under every unit), "front" (over units and occluders)
            public string group = "";                   // quality group (AtmosphereQuality): air | specks | shaft | wind
            public bool enabled = true;                  // false = built but never created (V1.2+ layers wait behind this switch)
            public bool additive = false;                // additive glow (shader SpriteAdditive, mask .r x colour) instead of normal alpha
            public bool haze = false;                    // mask texture drawn as plain alpha haze (shader AtmosphereHaze), e.g. ground wind
            public string color = "#FFFFFF";
            public float sizeMin = 4f, sizeMax = 6f;     // sprite width, world units (height follows the texture aspect)
            public float alphaMin = 0.2f, alphaMax = 0.4f;
            public float speedMin = 0.5f, speedMax = 1f; // multiples of the map wind speed along the wind direction
            public float rise = 0f;                      // extra upward drift, units / s (negative = falls)
            public float wobble = 0f, wobbleHz = 0.4f;   // sideways sine amplitude (units) and frequency
            public float spin = 0f;                      // rotation speed, deg / s (random sign)
            public float tumble = 0f;                    // 0..1: width flips like a tumbling leaf
            public float twinkle = 0f, twinkleHz = 0.5f; // 0..1 alpha dip depth, rate
            public float rotation = 0f;                  // fixed rotation (deg) for "screen" layers / shafts
            public float breath = 0f, breathPeriod = 8f; // 0..1 alpha breathing depth, period (s)
            public float dayAmount = 1f;                 // alpha share that fades OUT at night (1 = gone at night)
            public float nightAmount = 0f;               // alpha share that fades IN at night (fireflies)
            public float[] screenX, screenY;             // "screen" layers: view fractions of each sprite, -0.5..0.5 from the view centre
            public float gustSpeed = 0f;                 // extra speed share at full gust (0.5 = x1.5)
            public float[] anchorTx, anchorTy;           // space "anchor": fixed map points in tiles (x right, y down), e.g. sunshafts at canopy / path edges
            public float[] hourCurve;                    // alpha multiplier by game hour as pairs [h0, m0, h1, m1, ...], linear, wraps at midnight (null = always 1)
            public float pulseMin = 0f, pulseMax = 0f;   // > 0: the sprite appears once every pulseMin..pulseMax seconds for lifeMin..lifeMax seconds (ground wind), crossing the view with the wind
            public float lifeMin = 5f, lifeMax = 7f;
            public bool sizeInPx = false;                // sizeMin / sizeMax are SCREEN pixels at 720p (sprite width incl. texture padding), not world units
            public float maskGain = 1f;                  // mask x gain before the tint (additive / haze shaders)
            public float distort = 0f, distortHz = 0.4f; // haze: UV distortion amplitude (UV units) and frequency
            public float[] tintHours; public string[] tints; // colour by game hour (parallel arrays, linear, wraps); overrides `color`
            public float[] lifeCurve;                    // pulses: alpha envelope over normalised life as pairs [t0, a0, t1, a1, ...]
            public float lifeScaleX0 = 1f, lifeScaleX1 = 1f, scaleYWobble = 0f; // pulses: width scale over life, height wobble share
            public float maskGamma = 1f;                 // haze mask gamma (< 1 raises the soft body)
            public float fallMin = 0f, fallMax = 0f;     // falling speed range, 720p px/s (snow); particles fall straight down, wind only pushes sideways
            public float gustFall = 0f;                  // extra fall speed share at full gust
            public bool horizontalOnly = false;          // wind x component only (snow does not rise with a wind that tilts up)
            public float lightTint = 0f;                 // 0..1: a particle near a snowTint light takes its warm colour by this share (+10% alpha at most)
            public float rimAlpha = 0f, rimNightMul = 0.15f; public string rimTint = "#829AB5";   // snowflake soft rim (shader AtmosphereFlake: R core, G rim in the texture)
            public bool dual = false; public float bodyAlpha = 0.4f, ridgeAlpha = 0.6f, bodyGamma = 0.7f;    // Dual Tone drift (shader AtmosphereDualTone)
            public string bodyTint = "#8DA4BE", ridgeTint = "#F5FAFF", bodyTintNight = "#829AB8", ridgeTintNight = "#C1D4ED";
            public float[] bodyHours, ridgeHours;        // multiplier curves [h, v, ...] for body / ridge alpha
            public float[] zones;                        // pulses: allowed start zones as tile rects [tx, ty, w, h, ...] (sand drift only over open sand); null = anywhere
            public int maxAlive = 1;                     // wind streaks alive at once (all layers) this layer may start under (2 for the gust streak)
            public float[] texScaleY;                    // per texture: extra height scale (wind body thickness)
            public float gustWobble = 0f;                // wobble x (1 + this x gust)
            public float[] texSizes, texAlphas;          // per texture (parallel to `textures`): width px at 720p / alpha; duplicates in `textures` act as weights (70/30 mixes)
            public bool pivotHead = false;               // anchor = the sprite's top-left (the light's source end), it swings about that point
            public float angleWobble = 0f;               // degrees, +- swing about the head (sunshaft)
            public float[] lifeScaleCurve;               // pulses: width scale over normalised life, pairs [t, s, ...] (replaces lifeScaleX0/1)
            public float pulseNightMul = 1f;             // pulse interval x this at night (>= 0.5 night factor)
            public bool gustTrigger = false;             // pulse starts gustDelay after a gust begins (not on a timer); skipped when another streak lives
            public float gustDelayMin = 0.3f, gustDelayMax = 0.6f, gustChance = 1f;
            public bool noNight = false;
            public float ripple = 0f, rippleHz = 1.25f;  // fast secondary alpha ripple (+-share), e.g. fire light flicker
            public bool gustSync = false;                // pulses wait for a wind gust (fallback after 8 s)
            public bool avoidAnchors = false;            // pulses do not start over trees / portals
            public bool spawnNear = false;               // sprites (re)spawn near trees / portals instead of anywhere (light specks: fewer in open ground)
            public bool gustOnly = false;                // only exists while a gust blows (grass slivers)
            public float stretchY = 1f;                  // scales height only (long shafts)
        }

        /// <summary>Canopy shadows made from tree sprites: one per tree of the largest ones, at least `minSpacing` apart, shifted along the sun direction.</summary>
        [Serializable] public sealed class TreeShadows { public string match = "Tree"; public float minSpacing = 36f, sizeMul = 1.5f, minSize = 36f, strength = 0.24f; public string[] textures; }

        /// <summary>V1.4: a unit standing in a canopy shadow gets this brightness (floor) and a faint tint, eased in / out (spec 4.6).</summary>
        [Serializable] public sealed class EntityShade { public float lightBoost = 0f; public float heroNightBoost = 0f; /* local hero only: +this x night brightness, replaces the light pool Player Light V1.1 took away */ public float brightness = 0.91f, tintStrength = 0.06f, inSec = 0.32f, outSec = 0.40f; public string tint = "#85916B"; }

        /// <summary>A heat haze region: the map picture inside it is displaced by wave x mask (map shader, never entities / UI). Size in 720p px like the spec.</summary>
        [Serializable] public sealed class HeatAnchor { public string tex; public float x, y, wPx, hPx, gain = 1.4f, gamma = 0.85f, weight = 0.85f, maxX = 1.5f, maxY = 0.45f; }

        /// <summary>One additive local light. Rect = wPx x hPx at 720p centred on x, y (map units, y down). `polygon` (map units, x, y pairs) limits where the light may land
        /// (floors, stairs, stone faces; not behind walls) with a `featherPx` soft edge; empty = plain radial. `hours` = intensity pairs [h, v, ...]; pulse = breath +- and ripple +-.</summary>
        [Serializable] public sealed class LocalLight
        {
            public string name = "light", tint = "#FFC078"; public string followProp = ""; public float dx, dy; public bool lowOff, snowTint, propTint, multiply, flat; public float gamma = 1f; public float propStrength = 0.10f, propRadius = 1.3f; public float x, y, wPx = 240f, hPx = 144f, featherPx = 16f, peak = 1f, breath = 0.16f, breathPeriod = 2.7f, ripple = 0.03f, rippleHz = 1.25f, phase = 0f;
            public float[] polygon, hours; public bool entityTint = false; public float entityStrength = 0.06f;
        }


        /// <summary>One kind of city light (Aurelith): lamp ground pool, lamp source glow, window emissive, wall glow. Textures are shared, so every item of a group batches.</summary>
        [Serializable] public sealed class CityGroup
        {
            public string tex = "", texFallback = "", tint = "#FFFFFF"; public float wPx = 100f, hPx = 100f, alpha = 1f, gain = 1f;
            public bool screen, lit, add, onTop, byDistance; public float gamma = 1f;   // screen = headroom emission; lit = warm colour over the base by mask x alpha (glass)
            public float[] hours; public int capHigh = 99, capMedium = 99, capLow = 99;
            public float fadeSec = 0.5f, breath = 0f, breathPeriod = 6f, minArea = 0f, sizeMul = 1f, dy = 0f;
        }

        /// <summary>Aurelith city lighting data. lamps = [headX, headY, footY] per lamp; windows = 11 numbers per window (see Tools/build-aurelith-atmosphere-config.py).</summary>
        [Serializable] public sealed class City
        {
            public CityGroup lampGround, lampSource, window, wallGlow, hangLamps, trainWindow, stationGlassGroup;
            public float[] lamps, windows, train, hang, stationGlass, lampPoly; public string windowAtlas = "";
        }

        /// <summary>One unit profile (Character &amp; Monster Visual Harmony): match = hero class ("warrior") or monster id ("spectralWolf"); saturation / contrast multipliers, environment tint amount 0..1.</summary>
        [Serializable] public sealed class HarmonyProfile
        {
            public string match = ""; public float sat = 1f, con = 1f, tintAmt = 0f, tintMul = 1f; public string tint = "#FFFFFF";   // match "*" = any hero class / any monster without its own profile; tintMul scales the biome tint (0 = none)
            public float hi = 1f;                                  // highlight luminance multiplier (bright pixels only)
            public float cyanSat = 1f, cyanLo = 175f, cyanHi = 245f, cyanFeather = 15f, cyanSatLo = 0.25f, cyanSatHi = 0.45f;   // colour-selective saturation (hue range in degrees, soft saturation threshold)
            public float weaponSat, weaponCon, weaponHi, wingSat;   // absolute values of the held weapon / offhand layers and of the wings (heroes); 0 = use the body's
        }
        /// <summary>Surface-aware contact shadow (Harmony round 2): tint + alpha of the dynamic shadow per ground surface. `grid` = Resources text, one line per map row (top first), one digit per tile = index into tints / alphas
        /// (built offline from the map data, never read from pixels at run time). Alpha = strength of a standing hero's shadow; other kinds scale by their own rule / 0.28. Hover: alpha x hoverAlpha, size x hoverSize.</summary>
        [Serializable] public sealed class ShadowSurfaces { public string grid = ""; public string[] tints; public float[] alphas; public float hoverAlpha = 0.75f, hoverSize = 0.90f, transitionSec = 0.15f, alphaGain = 1f; public float[] heightK, heightSize, heightAlpha; }   // height tables (grounded / hover / fly / jump) over k = height / FakeSun.LiftFull, linear between the points   // alphaGain: the spec alphas are alpha-blend values, the engine multiplies the ground by the tint, which darkens less: scale to match
        [Serializable] public sealed class Harmony { public HarmonyProfile[] heroes, monsters; public float haloMul = -1f, wingGlow = -1f; public HarmonyNight night; public float ringIdleAlpha = -1f; public HarmonyBiome biome; public float localSkinCap = -1f; }   // localSkinCap: Entity Local Light cap on skin (-1 = 0.07)   // -1 = inherit the shared Material Harmony default
        /// <summary>Biome Harmony (per map): environment tint colour + strength, used by every shared profile unless a map-specific profile overrides it.</summary>
        [Serializable] public sealed class HarmonyBiome { public string tint = "#FFFFFF"; public float tintAmt = 0f; }
        /// <summary>Night integration inside the existing Entity Shade (V2.1): values at 12:00 / 19:00 / 22:00-00:00, linear in between (dawn mirrors dusk). No new ambient pass.</summary>
        [Serializable] public sealed class HarmonyNight { public string tint = "#A1B5DC"; public float[] tintAmt, heroFloor, glow, playerLight; }

        public int version = 1;
        public Harmony harmony;
        public ShadowSurfaces shadowSurfaces;
        public string texRoot = "";
        public float windX = 1f, windY = -0.2f, windSpeed = 6f;   // direction (normalised at load) and units / s
        public Grade grade = new Grade();
        public Sway sway = new Sway();
        public Layer[] layers = new Layer[0];
        public AmbientKey[] ambient;                      // null = the map keeps the global day / night palette
        public ShadowHourKey[] shadowHours;
        public ShadowAnchor[] canopyShadows;
        public float portalNightGroundMul = 1f, portalBeamMul = 1f; // portal ground light at night / main column + core brightness multipliers (MapPortalLightFx.Breathe)
        public float maskGain = 1f, maskGamma = 1f;        // canopy shadow mask remap in the shader: saturate(mask x gain) ^ gamma (review-1: 2.5 / 0.90)
        public float gustMin = 10f, gustMax = 18f;        // seconds between gusts
        public float nightWindMul = 1f, nightGustMul = 1f; // night: base wind speed x, gust frequency x
        public string contactShadowTint = "";             // desert: #654B36 (empty = the map's usual shadow colour)
        public float contactNightMul = 1f;                // contact shadow alpha x at night (0.85)
        public float lightGain = 1f;                      // additive shader intensity of local lights (spec intensities are alpha; the masks are soft)
        public float portalBeamNightMul = 1f, portalPoolMul = 1f, playerLightMul = 1f;   // Town portal outer glow (day / night grade pool) x, Player Light base x (Aurelith round 2: 0.6 / 0.8)

        /// <summary>One kind of light-source prop of a dungeon (Rootburrow: rune orb, obelisk, crystals, mushrooms), found by prop name. Ground light + source glow + emissive mask, sizes in 720p px.</summary>
        [Serializable] public sealed class DungeonKind
        {
            public string prop = "", groundTint = "#FFFFFF", glowTint = "#FFFFFF", emTint = "#FFFFFF", emTex = "";
            public float gW, gH, gAlpha, gGain = 1f, gGamma = 1f;               // ground light quad
            public float glW, glH, glAlpha, glGain = 1f, glGamma = 1f, glUp = 0.6f; // source glow, glUp = fraction of the prop height it sits at
            public float emAlpha, em2Alpha, emGain = 1f; public bool emLit, glowBehind;   // emissive: R channel alpha, G channel alpha; glowBehind = glow sorts under the prop (keeps the painted pattern)                // emissive child sprite (mask from the prop art)
            public float breath, perMin = 4f, perMax = 6f, weight = 1f;          // breathing +-, period s, glow priority
            public bool pulse; public float sporeW, energyW, pointH = 6f;   // pulse = may be picked by the Pulse / Sanctuary Breath; spawn weights for spores / energy motes; pointH = glow height of a point source (no prop)
            public float kneeLum = 20f, respR = 48f, entTint, entBoost, propStrength = 0.12f, lumP90 = 20f; // response radius (map units), entity tint / boost near it, prop response strength, luminance gain at the centre (Player Light estimate)
            public int capH = 99, capM = 99, capL = 99;                          // ground light cap per quality
        }

                /// <summary>One kind of dungeon air effect (D3 Living Cavern): cave dust / spores / energy motes ("dust", "spore", "energy") or local mist ("mistWall", "mistCrevice"). Sizes / speeds in 720p px.</summary>
        [Serializable] public sealed class AirKind
        {
            public string name = "", tex = "", tint = "#FFFFFF"; public bool add;
            public int countH, countM, countL;
            public float sizeMin = 3f, sizeMax = 5f, alphaMin = 0.2f, alphaMax = 0.3f, gain = 1f, gamma = 1f, speedMin = 4f, speedMax = 9f, lifeMin = 6f, lifeMax = 10f, fadeIn = 0.2f, fadeOut = 0.3f;
            public float spawnMin = 0f, spawnMax = 0f, wobble = 0f, wobPerMin = 2f, wobPerMax = 4f, drift = 0f;          // spawn ring around the source (px), sideways wobble (px, s), random sideways drift (px)
            public float wMin, wMax, hMin, hMax, breath, perMin = 9f, perMax = 14f;
            public float engMul = 1f; public bool fall, rim;
            public float hSizeMin, hSizeMax, hAlphaMin, hAlphaMax, hSpeedMin, hSpeedMax, bigShare, bigMin, bigMax, rotMin, rotMax;   // High-only look (0 = same as the base values), share of large particles, rotation deg/s   // engaged-boss factor (idle 1 -> this), leaves fall instead of rising, spawn only outside the arena centre                                       // mist: cluster size (px), breathing +-, period (s)
        }

        /// <summary>A light source that is part of the painting (no prop): kind name = DungeonKind.prop, position in map units (y down).</summary>
        [Serializable] public sealed class SourcePoint { public string kind = ""; public float x, y; }
        /// <summary>Emissive overlay cut from the map art (mask PNG), placed at map units (y down, top-left), tint x alpha, `lit` mixes the colour in, breath +-, engMul = factor while the boss is engaged (0 = gone).</summary>
        [Serializable] public sealed class Overlay { public string tex = "", tint = "#FFFFFF"; public float x, y, w, h, alpha = 0.3f, gain = 1f, gamma = 1f, breath, perMin = 5f, perMax = 8f, engMul = 1f; public bool lit; }
        /// <summary>A soft canopy light shaft (additive), anchored at its top, tilted from vertical.</summary>
        [Serializable] public sealed class Shaft { public float x, y, angle; }

        /// <summary>Soft contact shadow under a prop type (multiply).</summary>
        [Serializable] public sealed class FootShadow { public string prop = "", tint = "#39334E"; public float wPx, hPx, alpha = 0.18f, gain = 1.3f, gamma = 0.9f; }

        /// <summary>Dungeon atmosphere (Rootburrow B2): sources found from props, ambient on the map art only, entity floors, Player Light Dungeon profile.</summary>
        [Serializable] public sealed class Dungeon
        {
            public DungeonKind[] kinds; public FootShadow[] feet; public string[] respProps; public AirKind[] air;
            public float pulseMin = 12f, pulseMax = 20f, pulseDurMin = 2.5f, pulseDurMax = 3.5f, pulseGround = 0.08f, pulseGlow = 0.12f, pulseIn = 0.8f, pulseOut = 1.2f, combatMist = 0.65f, combatAir = 0.75f, combatSec = 0.45f; public int pulseMotes = 4; public int mistWallH = 2, mistWallM = 1, mistWallL = 0, mistCreviceH = 1, mistCreviceM = 0, mistCreviceL = 0;
            public float kneeStart = 50f, kneeSlope = 0.4f;
            public SourcePoint[] points; public Overlay[] overlays; public Shaft[] shafts; public float[] mistPoints; public string pulseKind = "energy";
            public float arenaX, arenaY, arenaRX, arenaRY;            // arena ellipse (map units, y down): pollen / leaves / mist stay out of its centre
            public float shaftMin = 0.07f, shaftMax = 0.10f, shaftGain = 1f, shaftGamma = 0.9f, shaftWMul = 1f; public bool engagedMode; public float engIn = 0.45f, engOut = 1.5f, pBoss = 1f, shaftEng = 1f;   // boss profile keyed on the boss being engaged (Thornheart) instead of the hero's distance
            public float shaftEntTint = 0f;   // canopy shaft light on units (Harmony R4): max tint strength, 0 = none
            public float respClamp = 0.26f, bossGlow = 1f, pPortal = 1f, pPortalR = 0f; public bool pMinCombine;   // pPortal / pPortalR: Player Light factor within pPortalR units of a portal; pMinCombine: reduction factors combine by min instead of product
               // prop response total clamp, source-glow factor in the engaged boss profile
            public float bossRadius = 0f, bossGround = 1f, bossAir = 1f, pulseExclude = 48f;   // boss room (Rootburrow B3): radius round the map boss in map units (0 = none), ground light x, dust / spores x, no pulse within pulseExclude of the boss
            public string groundTex = "", glowTex = "", shadowTex = "";
            public float groundSize = 1.6f, glowSize = 1f, shadowSize = 1f;
            public int groundCapH = 12, groundCapM = 8, groundCapL = 5, glowCapH = 14, glowCapM = 9, glowCapL = 4, footCapH = 16, footCapM = 10, footCapL = 4;
            public string ambTint = "#FFFFFF"; public float ambStrength, ambBrightness = 1f;                 // Rootburrow_IndoorAmbient: multiplies the map art only (never units / FX / HUD)
            public string pTint = "#C5D0EC"; public float pSize = 1.2f, pW = 220f, pH = 155f, pAlpha = 0.22f, pGain = 1.2f, pGamma = 0.85f, pDown = 0.55f, pUp = 0.8f, pLo = 5f, pHi = 35f, pMin = 0.25f; // Player Light Dungeon
            public string entTint = "#777DA8"; public float entPlayer = 0.88f, entMonster = 0.86f, entBoss = 0.92f, entTintPlayer = 0.08f, entTintMonster = 0.07f, entTintBoss = 0.05f, entTintClamp = 0.14f, entBoostClamp = 0.06f, entIn = 0.3f, entOut = 0.45f;
        }

        /// <summary>Town portal V1.2 (Aurelith round 3): multipliers vs the original portal, day / night. core = narrow bright core, outer = the broad column bands, ground = wide halo, pool = inner pool + the grade's pool light,
        /// radius = column width.</summary>
        [Serializable] public sealed class PortalProfile { public float coreDay = 1f, coreNight = 1f, outerDay = 1f, outerNight = 1f, groundDay = 1f, groundNight = 1f, poolDay = 1f, poolNight = 1f, radiusDay = 1f, radiusNight = 1f, haloScale = 1f, heightScale = 1f, moteMul = 1f; }
        public PortalProfile portal;
        public Dungeon dungeon;
        public City city;                                 // Aurelith city lights (lamps, painted-window emissive); null elsewhere
        public LocalLight[] lights;                       // local lights (torches, fire bowls): radial x hand-made soft receive polygon, additive
        public float heatFadeSec = 0.7f, heatHysteresis = 0.2f, heatClampX = 1.5f, heatClampY = 0.45f;
        public HeatAnchor[] heatAnchors;                  // heat haze regions (map units, y down); the two nearest in view are active
        public float[] heatHours;                         // heat intensity by hour, pairs [h, v, ...]
        public float gustDurMin = 4f, gustDurMax = 5f;    // gust length, seconds
        public float[] nearPoints;                        // extra anchor points (map units x, y down) the `spawnNear` layers gather round (palms, ruins)
        public float windVaryDeg = 0f;                    // wind direction swings +-this many degrees (spec 12)
        public EntityShade entityShade;                   // heroes / monsters take the canopy shadow by position (null = off)
        public TreeShadows treeShadows;                   // shadows anchored to the map's tree sprites (maps whose trees are props, not paint)
        public string swayMatch = "";                     // sprites (props) whose name contains this get grade + sway ("Tree"); the painted ground / occluders always do
        public float canopyShadowGain = 1f;               // multiplies every canopy shadow strength (the masks are mostly dim: spec 0.18-0.26 alone gives ~4 % darkening)
        public float contactShadowAlphaMul = 1f;          // dynamic contact blobs (hero, monsters, NPCs): alpha x this (spec atlas F: 0.28-0.38 for a character)
        public string shadowTint = "#647054", shadowTintWarm = "#716048"; // colour the shadow multiplies the ground by (spec: a transmitted colour, not an alpha overlay)

        /// <summary>Loads the map's config, or null (no file / bad json / `grade` etc. all absent still returns a config).</summary>
        public static MapAtmosphereConfig Load(string mapId)
        {
            // file name = the map id in kebab-case, like the occluder data (galecrestFrontier -> galecrest-frontier.json)
            string file = System.Text.RegularExpressions.Regex.Replace(mapId, "([a-z0-9])([A-Z])", "$1-$2").ToLowerInvariant();
            TextAsset ta = Resources.Load<TextAsset>("Data/maps/atmosphere/" + file);
            if (ta == null) return null;
            try
            {
                var c = JsonUtility.FromJson<MapAtmosphereConfig>(ta.text);
                if (c == null) return null;
                Vector2 w = new Vector2(c.windX, c.windY);
                if (w.sqrMagnitude < 1e-4f) w = Vector2.right;
                w.Normalize(); c.windX = w.x; c.windY = w.y;
                if (c.layers == null) c.layers = new Layer[0];
                return c;
            }
            catch (Exception e) { Debug.LogWarning("[ZenoniaProto] Bad atmosphere config " + mapId + ": " + e.Message); return null; }
        }
    }
}
