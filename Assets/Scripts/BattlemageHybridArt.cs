using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Painted textures of the Battlemage hybrid FX (09/12/2026 rule sprite + trail + particle; recipe docs/reference/vfx-hybrid-recipe/recipe-chatgpt.md).
    /// ChatGPT-painted sheets (sources Assets/ArtLibrary/classes/wizard/fx/hybrid/), cut by Tools/build-vfx-hybrid-atlas.py into 4 x 4 atlases of 256 px
    /// cells in Resources/Sprites/classes/wizard/fx/hybrid/. Cell numbers below = row-major order of the atlas (see the -index.png of each cut).
    /// Colours (recipe 6): ice hidden face #28569D, face #398CD4, edge #72E5FF, white #EEFFFF; fire hot rim #A63728, body #F36624, tongue #FFB52F, core #FFF0AE.
    /// </summary>
    public static class BattlemageHybridArt
    {
        const string Dir = "Sprites/classes/wizard/fx/hybrid/";
        public const string Ice = Dir + "ice-atlas", IceTrail = Dir + "ice-trail", Fire = Dir + "fire-atlas", FireTrail = Dir + "fire-trail", Blast = Dir + "fire-blast";
        public const int Grid = 4;

        // ice atlas cells
        public const int IceFist = 0, IceCluster = 1, IceCrown = 2, IceWedge = 3, IceShard0 = 4, IceShards = 3, Snowflake = 7, Sparkle = 8, IceGlow = 9,
                         IceRing = 10, FrostMist = 11, IceCrack = 12;
        // fire atlas cells
        public const int Comet = 0, Star5 = 1, FireRing = 2, Scorch = 3, Wisp0 = 4, Wisps = 2, Ember0 = 6, Embers = 2, Smoke0 = 8, Smokes = 2;
        // fire-blast flipbook: cells 0 .. BlastFrames - 1, foot on the cell's bottom margin
        public const int BlastFrames = 8;

        // gauntlet combo sheet (cut from ArtLibrary/classes/wizard/fx/hybrid/combo-sheet-chatgpt-1.png): heads (2 x 2 atlas: 0 open palm, 1 twin streaks,
        // 2 ice spear, all pointing right), 8-frame flipbooks in 4 x 4 atlases: punch burst (centred), ground shock (top-down, centred), frost puff (foot)
        public const string Heads = Dir + "combo-heads", PunchBurst = Dir + "punch-burst", GroundShock = Dir + "ground-shock", FrostPuff = Dir + "frost-puff";
        public const int PunchBurstFrames = 8, ShockFrames = 8, PuffFrames = 8;
        public static bool ComboReady { get { return HybridFxAssets.Has(Heads) && HybridFxAssets.Has(PunchBurst) && HybridFxAssets.Has(GroundShock) && HybridFxAssets.Has(FrostPuff); } }
        public static Material HeadCell(int i) { return HybridFxAssets.Cell(Heads, 2, i, 0.3f); }   // low glow: a pale painted hand washes out to white on snow
        public static Material ShockCell(int i) { return HybridFxAssets.Cell(GroundShock, Grid, i, 0.8f); }
        public static Material PunchBurstSheet { get { return HybridFxAssets.Sheet(PunchBurst, 0.6f); } }
        public static Material FrostPuffSheet { get { return HybridFxAssets.Sheet(FrostPuff, 0.3f); } }

        // Gauntlet combo v2 "Astral Frost Combo" (10/12/2026, designed + painted from scratch by ChatGPT, chat Tan Pham "Thiết kế hiệu ứng đánh
        // Battlemage", docs/reference/vfx-hybrid-recipe/battlemage-combo-v2/; sources ArtLibrary/classes/wizard/fx/hybrid/bmc2-*-chatgpt-1.png):
        // heads 2 x 2 (0 Cold Snap Star, 1 Orbit Breaker, 2 Comet Ram, all flying right; 3 small star), impacts 4 x 4 (row = hit 1, 2, 3, slam core;
        // 4 frames each, centre fixed), ground 2 x 2 (top-down: star sigil, shock ring, frost disc, broken rim), one ribbon strip per hit (+ 4 = slam).
        public const string HeadsV2 = Dir + "bmc2-heads", ImpactsV2 = Dir + "bmc2-impacts", GroundV2Atlas = Dir + "bmc2-ground", TrailV2Prefix = Dir + "bmc2-trail-";
        public const int GroundSigil = 0, GroundRing = 1, GroundDisc = 2, GroundBroken = 3;
        public static bool ComboV2Ready { get { return HybridFxAssets.Has(HeadsV2) && HybridFxAssets.Has(ImpactsV2) && HybridFxAssets.Has(GroundV2Atlas); } }

        // Hits 1-3 "big punch" (10/12 user on combined-1012t: "cái combo thứ 4 ok rồi, sửa lại các sprite kia thành 1 cú đấm nhưng trông to to"):
        // fists 2 x 2 (0-2 = hit 1-3 fist flying right, 3 = glove muzzle burst), punch impacts 4 x 3 rows (hit 1-3, 4 frames) packed in a 4 x 4
        // atlas. The star / orbit / comet heads + impact rows 1-3 of bmc2-impacts stay as the fallback; hit 4 keeps bmc2-impacts row 4 + bmc2-ground.
        public const string FistsV2 = Dir + "bmc2-fists", PunchHitsV2 = Dir + "bmc2-punch-hits";
        static bool Fists { get { return HybridFxAssets.Has(FistsV2); } }
        static bool PunchHits { get { return HybridFxAssets.Has(PunchHitsV2); } }

        public static Material HeadV2(int i) { return Fists ? HybridFxAssets.Cell(FistsV2, 2, i, 0.3f) : HybridFxAssets.Cell(HeadsV2, 2, i, 0.3f); }
        /// <summary>Impact frame `i` (row * 4 + frame; rows 0-2 = hits 1-3, row 3 = the old slam core).</summary>
        public static Material ImpactV2(int i)
        {
            if (i < 12 && PunchHits) return HybridFxAssets.Cell(PunchHitsV2, Grid, i, 0.6f);
            return HybridFxAssets.Cell(ImpactsV2, Grid, i, 0.6f);
        }
        public static Material GroundV2(int i) { return HybridFxAssets.Cell(GroundV2Atlas, 2, i, 0.5f); }
        /// <summary>Ribbon of hit `i` (0-2; 3 = slam streak); the old ice ribbon when its strip is missing.</summary>
        public static Material TrailV2(int i)
        {
            string p = TrailV2Prefix + (i + 1);
            return HybridFxAssets.Has(p) ? HybridFxAssets.Sheet(p, 0.6f) : HybridFxAssets.Sheet(IceTrail, 0.6f);
        }
        /// <summary>Ice atlas (chips, sparkle) of the combo.</summary>
        public static Material ComboIceSheet { get { return HybridFxAssets.Sheet(Ice, 0.7f); } }
        public static Material ComboIceCell(int i) { return HybridFxAssets.Cell(Ice, Grid, i, 0.5f); }

        // Hit 4 "Glacial Breakwave" (10/12/2026, ChatGPT design + painting, same chat; source ArtLibrary/classes/wizard/fx/hybrid/bmc2-wave-chatgpt-1.png):
        // 2 x 2: 0 wave head A, 1 wave head B (alternate), 2 ice spike cluster, 3 launch burst; all painted travelling RIGHT, 3/4 view, flat bottom.
        public const string WaveV2Atlas = Dir + "bmc2-wave";
        public const int WaveHeadA = 0, WaveHeadB = 1, WaveSpikes = 2, WaveBurst = 3;
        public static bool WaveReady { get { return HybridFxAssets.Has(WaveV2Atlas); } }
        public static Material WaveV2(int i, float glow = 0.5f) { return HybridFxAssets.Cell(WaveV2Atlas, 2, i, glow); }
        // 10/12 user on the first build: "làn sóng cao cao lên, coi sóng gì nhỏ xíu vậy" -> ChatGPT (same chat) painted TALL wave heads
        // (ArtLibrary/.../bmc2-wave-v2-chatgpt-1.png, cut 2x2 --keep --solid + mist to white-cyan): 0 side A, 1 side B (travelling RIGHT),
        // 2 front view (coming at the camera: aim down), 3 back view (going away: aim up). Spikes / burst stay in bmc2-wave.
        public const string Wave2Atlas = Dir + "bmc2-wave2";
        public const int Wave2SideA = 0, Wave2SideB = 1, Wave2Front = 2, Wave2Back = 3;
        public static bool Wave2Ready { get { return HybridFxAssets.Has(Wave2Atlas); } }
        public static Material Wave2(int i, float glow = 0.5f) { return HybridFxAssets.Cell(Wave2Atlas, 2, i, glow); }

        /// <summary>Every texture of the pilot is in the build (else the skills keep their RO3 mask look).</summary>
        public static bool Ready { get { return HybridFxAssets.Has(Ice) && HybridFxAssets.Has(Fire) && HybridFxAssets.Has(Blast); } }

        public static Material IceCell(int i, float glow = 0.7f) { return HybridFxAssets.Cell(Ice, Grid, i, glow); }
        public static Material FireCell(int i, float glow = 0.9f) { return HybridFxAssets.Cell(Fire, Grid, i, glow); }
        public static Material IceSheet { get { return HybridFxAssets.Sheet(Ice, 0.7f); } }
        public static Material FireSheet { get { return HybridFxAssets.Sheet(Fire, 0.9f); } }
        public static Material BlastSheet { get { return HybridFxAssets.Sheet(Blast, 0.9f); } }
        public static Material IceStrip { get { return HybridFxAssets.Sheet(IceTrail, 0.6f); } }
        public static Material FireStrip { get { return HybridFxAssets.Sheet(FireTrail, 0.9f); } }

        public static readonly Color White = Color.white;
        public static readonly Color IceEdge = new Color(0.45f, 0.9f, 1f), IceDeep = new Color(0.16f, 0.34f, 0.62f);
        public static readonly Color FireTongue = new Color(1f, 0.71f, 0.18f), FireBody = new Color(0.95f, 0.4f, 0.14f), Soot = new Color(0.42f, 0.36f, 0.34f, 0.8f);
    }
}
