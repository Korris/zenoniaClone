using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Painted textures of Cryo Punch V2 "Glacial Cannon Fist" (10/12/2026; design + paintings ChatGPT Tan Pham, chat "Thiết kế skill Cryo Punch"
    /// https://chatgpt.com/c/6b1a5f04-a650-83ec-9bb1-0aae82f671ae , design + glass/hybrid pick docs/reference/vfx-hybrid-recipe/cryo-punch-glass-vs-hybrid-chatgpt.md).
    /// Sources Assets/ArtLibrary/classes/wizard/fx/hybrid/cryo-*-chatgpt-1.png, cut by Tools/build-vfx-hybrid-atlas.py into Resources/Sprites/classes/wizard/fx/hybrid/:
    ///  - cryo-fist (4 x 4 atlas, cells 0-5): the giant ice fist seen from 5 angles, all painted flying to the RIGHT half of the screen
    ///    (0 side, 1 diagonal down-right 3/4 front, 2 down = knuckles at the camera, 3 diagonal up-right 3/4 back, 4 up = wrist side), 5 launch burst;
    ///    HYBRID render (solid painted body + additive bright part: reads in the 0.15-0.3 s flight), or GLASS on test (FistLook, 10/12);
    ///  - cryo-blast (4 x 4 flipbook, 16 frames): the ice detonation, ground foot at ~0.93 of the cell height, HYBRID;
    ///  - cryo-shards (4 x 4: rows big / long / medium / small): explosion shards drawn as GLASS (HybridFxGlassShard).
    /// </summary>
    public static class WizardCryoPunchArt
    {
        const string Dir = "Sprites/classes/wizard/fx/hybrid/";
        public const string FistAtlas = Dir + "cryo-fist", BlastAtlas = Dir + "cryo-blast", ShardAtlas = Dir + "cryo-shards";
        public const int Grid = 4, Side = 0, DownRight = 1, Down = 2, UpRight = 3, Up = 4, LaunchBurst = 5, BlastFrames = 16;

        /// <summary>Painted angle (screen deg, right half) of each fist view.</summary>
        public static readonly float[] ViewDeg = { 0f, -45f, -90f, 45f, 90f };
        /// <summary>Quad edge of each view in H at full size (ChatGPT V2: projected height side 2.2 / diag-down 2.2 / down 2.25 / diag-up 2.1 / up 2.0 H;
        /// the side painting is long and low, so its quad is sized by its 3.2 H length instead).</summary>
        public static readonly float[] ViewEdgeH = { 3.3f, 2.75f, 2.65f, 2.55f, 2.15f };
        /// <summary>Distance (x quad edge) from the quad centre back to the knuckle front along the flight on screen (measured on the cut atlas).</summary>
        public static readonly float[] KnuckleK = { 0.46f, 0.36f, 0.40f, 0.45f, 0.45f };
        /// <summary>Length of each painting along the flight on the ground (x quad edge): side ~0.96, diagonals ~0.8, front / back views ~0.55.</summary>
        public static readonly float[] LenK = { 0.95f, 0.8f, 0.55f, 0.8f, 0.55f };
        /// <summary>Lift of the blast flipbook centre over the ground point (x cell size): the painted ring of the peak frames reaches 0.45 below the centre.</summary>
        public const float BlastFoot = 0.36f;

        public static bool Ready { get { return HybridFxAssets.Has(FistAtlas) && HybridFxAssets.Has(BlastAtlas); } }
        static bool Shards { get { return HybridFxAssets.Has(ShardAtlas); } }

        public static Material Fist(int view) { return HybridFxAssets.Cell(FistAtlas, Grid, view, view == Up ? 0.24f : 0.3f); }   // r4 review: back view glow -20 %
        static readonly Material[] GlassFists = new Material[LaunchBurst];

        /// <summary>The flying / forming fist of view `view` in the test style (DevStartConfig.CryoFistGlass): Absolute Frost painted GLASS
        /// (shader HybridFxGlassFist, readability boost) or the approved HYBRID V2 (Fist). Falls back to HYBRID when the glass shader is missing.</summary>
        public static Material FistLook(int view)
        {
            if (view < 0 || view >= LaunchBurst || !DevStartConfig.CryoFistGlass()) return Fist(view);
            if (GlassFists[view] != null) return GlassFists[view];
            Material src = Fist(view), m = HybridFxAssets.GlassFist(src, "GlassFist_" + view);
            if (m == null) return src;
            // ChatGPT glass review: up / down (short projections) read as a glowing slab: inner light -20 %, a little more outline
            if (view == Up || view == Down) { m.SetFloat("_Emis", 0.176f); m.SetFloat("_OutlineAlpha", 0.98f); m.SetFloat("_Core", 0.08f); }
            GlassFists[view] = m;
            return m;
        }

        public static Material BlastSheet { get { return HybridFxAssets.Sheet(BlastAtlas, 0.11f); } }
        /// <summary>One detonation frame (low glow: r2 review, the white core burnt the crystal faces).</summary>
        public static Material BlastCell(int i) { return HybridFxAssets.Cell(BlastAtlas, Grid, i, 0.11f); }
        /// <summary>Glass shard atlas (the painted ice atlas shards drawn as glass when the shard sheet is missing).</summary>
        public static Material ShardGlass { get { return Shards ? HybridFxAssets.GlassSheet(ShardAtlas, 0.85f) : HybridFxAssets.GlassSheet(BattlemageHybridArt.Ice, 1.15f); } }
        public static int ShardGrid { get { return Shards ? Grid : BattlemageHybridArt.Grid; } }
        public static int BigShard0 { get { return Shards ? 0 : BattlemageHybridArt.IceShard0; } }
        public static int BigShards { get { return Shards ? 8 : BattlemageHybridArt.IceShards; } }
        public static int SmallShard0 { get { return Shards ? 8 : BattlemageHybridArt.IceShard0; } }
        public static int SmallShards { get { return Shards ? 8 : BattlemageHybridArt.IceShards; } }

        /// <summary>Fist view for a flight at screen angle `deg`: `mirror` when it flies to the left half (the paintings face right),
        /// `turn` = the small leftover turn (deg, applied after the mirror) between the flight and the painted angle.</summary>
        public static int View(float deg, out bool mirror, out float turn)
        {
            float a = Mathf.DeltaAngle(0f, deg);
            mirror = Mathf.Abs(a) > 90f;
            if (mirror) a = Mathf.DeltaAngle(0f, 180f - a);       // fold onto the right half
            int v = a > 67.5f ? Up : a > 22.5f ? UpRight : a >= -22.5f ? Side : a >= -67.5f ? DownRight : Down;
            turn = Mathf.Clamp(a - ViewDeg[v], -25f, 25f);
            if (v == Up || v == Down) turn = 0f;                  // front / back views stay upright
            if (mirror) turn = -turn;
            return v;
        }
    }
}
