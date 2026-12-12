using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Painted textures of Meteor Knuckle V2.2 "Volcanic Titan Fist" (10-11/12/2026; design + paintings ChatGPT Tan Pham, chat "Chẩn đoán Meteor Knuckle"
    /// https://chatgpt.com/c/6b1ad70b-5844-83ec-ac0a-4de0e531c60c , answers verbatim docs/reference/vfx-hybrid-recipe/meteor-knuckle-v2-chatgpt.md).
    /// Sources Assets/ArtLibrary/classes/wizard/fx/hybrid/mk*-chatgpt-1.png, cut by Tools/build-vfx-hybrid-atlas.py into Resources/Sprites/classes/wizard/fx/hybrid/:
    ///  - mk-fist (MK01 V3, 4 x 4 atlas, cells 0-5): the molten-rock meteor FIST from 5 angles, all flying to the RIGHT (0 side, 1 diagonal down-right
    ///    3/4 front, 2 down = knuckles at the camera, 3 diagonal up-right 3/4 back, 4 up = wrist side) + 5 "Knuckle Crush" contact flash;
    ///  - mk-explosion (MK02, 8 frames in a 4 x 4 atlas): the wide crown explosion, foot at FootK of the cell height;
    ///  - mk-muzzle (MK07, 8 frames): the heavy directional muzzle blast. The sheet was MIRRORED before cutting (painted shooting left), so the
    ///    columns of each row are reversed: frame f = cell (f / 4) * 4 + 3 - f % 4; origin at (MuzzleOriginX, 0.5) of the cell, blast to the right;
    ///  - mk-contact (MK03, mirrored, 2 x 2): 0 small muzzle flame (origin left), 1 contact starburst, 2 backblast fan (origin right, fans left),
    ///    3 flat pressure ring (turned 90 deg = the upright pressure ring at the fist when mk-ring is missing);
    ///  - mk-ring (MK08, optional, 2 x 2 frames): upright pressure ring; mk-smoke (MK09, optional, 4 x 4): hot exhaust / wake smoke;
    ///  - mk-compress (MK10 V2.2, optional, 2 x 2, cut --keep --solid): 0 gauntlet fist being wrapped in magma (side view, knuckles RIGHT),
    ///    1 thick swirling compression ring, 2 thin torn compression ring, 3 compact compression flash.
    /// Embers, wisps, scorch, the ground fire ring and the old smoke stay in the Battlemage fire atlas (BattlemageHybridArt).
    /// </summary>
    public static class WizardMeteorKnuckleArt
    {
        const string Dir = "Sprites/classes/wizard/fx/hybrid/";
        public const string FistAtlas = Dir + "mk-fist", ExplosionAtlas = Dir + "mk-explosion", MuzzleAtlas = Dir + "mk-muzzle", ContactAtlas = Dir + "mk-contact",
            RingAtlas = Dir + "mk-ring", SmokeAtlas = Dir + "mk-smoke", CompressAtlas = Dir + "mk-compress",
            CrackAtlas = Dir + "mk-crack", CrackStarTex = Dir + "mk-crack-star", FrictionAtlas = Dir + "mk-friction";
        public const int Grid = 4, Side = 0, DownRight = 1, Down = 2, UpRight = 3, Up = 4, CrushFlash = 5, Frames = 8;
        public const int SmallMuzzle = 0, ContactFlash = 1, Backblast = 2, FlatRing = 3;
        public const int WrappedGauntlet = 0, CompressRingThick = 1, CompressRingThin = 2, CompressFlash = 3;
        /// <summary>Muzzle origin across the cell (mirrored MK07: painted at 86 %); explosion foot down the cell (MK02 pivot 82 %, measured 0.83).</summary>
        public const float MuzzleOriginX = 0.12f, FootK = 0.83f;

        /// <summary>Painted angle (screen deg, right half) of each fist view.</summary>
        public static readonly float[] ViewDeg = { 0f, -45f, -90f, 45f, 90f };
        /// <summary>Quad edge per view in H so the painted fist (without flames) is ~1.85 x 1.35 H side-on / 1.5 x 1.4 H front-on (ChatGPT V2.2);
        /// measured on the cut atlas: the rock body covers 67 % (side) / 64 / 62 (front) / 61 / 54 % (back) of the cell width.</summary>
        public static readonly float[] ViewEdgeH = { 2.75f, 2.65f, 2.45f, 2.7f, 2.6f };
        /// <summary>Distance (x quad edge) from the quad centre forward to the knuckle front along the flight on screen.</summary>
        public static readonly float[] KnuckleK = { 0.37f, 0.28f, 0.08f, 0.35f, 0.12f };   // r6: front / back views centre ON the target (0.25 / 0.3 left the fist 0.55 H short when shooting down)

        public static bool Ready { get { return HybridFxAssets.Has(FistAtlas) && HybridFxAssets.Has(ExplosionAtlas) && HybridFxAssets.Has(MuzzleAtlas) && HybridFxAssets.Has(ContactAtlas); } }
        public static bool HasRing { get { return HybridFxAssets.Has(RingAtlas); } }
        public static bool HasSmoke { get { return HybridFxAssets.Has(SmokeAtlas); } }
        public static bool HasCompress { get { return HybridFxAssets.Has(CompressAtlas); } }

        // ---- V3 "Volcanic Groundbreaker" (11/12/2026, user: "ok làm v3 kiểu này"; ChatGPT answer 2 of
        // docs/reference/vfx-hybrid-recipe/meteor-knuckle-sky-vs-stellar-zero-chatgpt.md + storyboard meteor-knuckle-v3-concept/) ----
        /// <summary>mk-crack (MK11, 2 x 2; each cell = one painted strip squeezed into a square, drawn on a quad of the painted aspect):
        /// 0-2 hot lava fracture segments running RIGHT (tapered ends overlap), 3 the same segment cooled. mk-crack-star: the radial crush
        /// fracture at the impact point (painted ~2:1 on the ground).</summary>
        public const int CrackSegments = 3, CrackCooled = 3;
        public static bool HasCrack { get { return HybridFxAssets.Has(CrackAtlas); } }
        public static bool HasCrackStar { get { return HybridFxAssets.Has(CrackStarTex); } }
        /// <summary>mk-friction (MK12, optional, 2 x 2): ground friction fire tongues, painted licking UP, foot at the cell bottom.</summary>
        public static bool HasFriction { get { return HybridFxAssets.Has(FrictionAtlas); } }
        static int forceV3 = -1;
        /// <summary>V3 ground-skimming fist when the MK11 crack art is in, or `--meteor-v3` (test builds; fallback crack = the stretched
        /// fire-atlas scorch). `--meteor-v2` keeps the V2.4 chest-high flight for comparisons.</summary>
        public static bool V3
        {
            get
            {
                if (forceV3 < 0)
                {
                    string[] a = System.Environment.GetCommandLineArgs();
                    forceV3 = ReleaseBuild.IsRelease ? 2 : System.Array.IndexOf(a, "--meteor-v2") >= 0 ? 0 : System.Array.IndexOf(a, "--meteor-v3") >= 0 ? 1 : 2;
                }
                return forceV3 == 1 || (forceV3 == 2 && HasCrack);
            }
        }
        /// <summary>Hot crack segment 0-2 / cooled 3: MK11 when painted, else the fire-atlas scorch.</summary>
        public static Material Crack(int i, float glow = 0.55f) { return HasCrack ? HybridFxAssets.Cell(CrackAtlas, 2, Mathf.Clamp(i, 0, 3), glow) : BattlemageHybridArt.FireCell(BattlemageHybridArt.Scorch, 0.45f); }
        public static Material CrackStar(float glow = 0.55f) { return HasCrackStar ? HybridFxAssets.Cell(CrackStarTex, 1, 0, glow) : BattlemageHybridArt.FireCell(BattlemageHybridArt.Scorch, 0.45f); }
        public static Material FrictionSheet { get { return HasFriction ? HybridFxAssets.Sheet(FrictionAtlas, 0.6f) : BattlemageHybridArt.FireSheet; } }
        public static int FrictionGrid { get { return HasFriction ? 2 : BattlemageHybridArt.Grid; } }
        public static int FrictionFirst { get { return HasFriction ? 0 : BattlemageHybridArt.Wisp0; } }
        public static int FrictionCount { get { return HasFriction ? 4 : BattlemageHybridArt.Wisps; } }
        /// <summary>Painted length : width of a crack segment (the round fallback scorch drawn 2.6 : 1).</summary>
        public static float CrackAspect { get { return HasCrack ? 7.4f : 2.6f; } }
        /// <summary>MK10 cell, null when the atlas is missing (the caller falls back to the fist / fire-atlas ring / contact flash).</summary>
        public static Material Compress(int i, float glow = 0.35f) { return HasCompress ? HybridFxAssets.Cell(CompressAtlas, 2, i, glow) : null; }
        public static Material CompressSheet { get { return HybridFxAssets.Sheet(CompressAtlas, 0.35f); } }

        public static Material Fist(int view) { return HybridFxAssets.Cell(FistAtlas, Grid, view, 0.35f); }
        public static Material Explosion(int f) { return HybridFxAssets.Cell(ExplosionAtlas, Grid, Mathf.Clamp(f, 0, Frames - 1), 0.3f); }
        public static Material Muzzle(int f) { f = Mathf.Clamp(f, 0, Frames - 1); return HybridFxAssets.Cell(MuzzleAtlas, Grid, f / 4 * 4 + 3 - f % 4, 0.35f); }
        public static Material Contact(int i, float glow = 0.4f) { return HybridFxAssets.Cell(ContactAtlas, 2, i, glow); }
        /// <summary>Upright pressure ring frame (0-3): MK08 when painted, else the flat MK03 ring (the caller turns it 90 deg).</summary>
        public static Material Ring(int f) { return HasRing ? HybridFxAssets.Cell(RingAtlas, 2, Mathf.Clamp(f, 0, 3), 0.35f) : Contact(FlatRing, 0.35f); }
        public static Material SmokeSheet { get { return HasSmoke ? HybridFxAssets.Sheet(SmokeAtlas, 0.1f) : BattlemageHybridArt.FireSheet; } }
        public static int SmokeFirst(int row) { return HasSmoke ? row * 4 : BattlemageHybridArt.Smoke0; }
        public static int SmokeCount { get { return HasSmoke ? 4 : BattlemageHybridArt.Smokes; } }

        /// <summary>Fist painting for a flight at screen angle `deg`: the nearest of the 5 views, `mirror` for the left half, `turn` = the
        /// remaining screen turn (+-25 deg; front / back views stay upright). Same convention as the Cryo Punch fist.</summary>
        public static int View(float deg, out bool mirror, out float turn)
        {
            float a = Mathf.DeltaAngle(0f, deg);
            mirror = Mathf.Abs(a) > 90f;
            if (mirror) a = Mathf.DeltaAngle(0f, 180f - a);
            int v = a > 67.5f ? Up : a > 22.5f ? UpRight : a >= -22.5f ? Side : a >= -67.5f ? DownRight : Down;
            turn = Mathf.Clamp(a - ViewDeg[v], -25f, 25f);
            if (v == Up || v == Down) turn = 0f;
            if (mirror) turn = -turn;
            return v;
        }

        // ChatGPT V2.1 / V2.2 palette
        public static readonly Color HotRim = new Color32(0xA6, 0x37, 0x28, 0xFF), Flame = new Color32(0xF3, 0x66, 0x24, 0xFF), Tongue = new Color32(0xFF, 0xB5, 0x2F, 0xFF),
            Core = new Color32(0xFF, 0xF0, 0xAE, 0xFF), Smoke = new Color32(0x96, 0x61, 0x4A, 0xFF), SmokeHot = new Color32(0xCB, 0x85, 0x53, 0xFF);
    }
}
