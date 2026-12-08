using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Where Lunar Reef Temple's underwater pieces sit (tiles, y down like the rows), read on the installed painting
    /// (docs/reference/world-design/lunar-reef-temple/lunar-reef-temple-solids-full.jpg): bubble vents at rock cracks / clams / coral feet beside the paths, light shafts over the
    /// three hunting shelves (fainter over the boss court), kelp on blocked edge tiles along the trench rims, glow halos on the painted pearls, jade / violet coral and the altar.
    /// </summary>
    public static class LunarReefTempleUnderwater
    {
        public static readonly UnderwaterAmbience.Setup Setup = new UnderwaterAmbience.Setup
        {
            BubbleVents = new[]
            {
                new Vector2Int(3, 23), new Vector2Int(20, 21), new Vector2Int(28, 36), new Vector2Int(46, 36),
                new Vector2Int(41, 22), new Vector2Int(11, 12), new Vector2Int(32, 4), new Vector2Int(50, 35),
            },
            Shafts = new[]   // foot tile x, foot tile y, length (tiles): over the three shelves, one faint one over the court (QuietRect: 38 %)
            {
                new Vector3(10f, 30f, 18f), new Vector3(16f, 25f, 20f), new Vector3(18f, 12f, 16f), new Vector3(26f, 10f, 20f),
                new Vector3(34f, 32f, 22f), new Vector3(41f, 27f, 20f), new Vector3(58f, 24f, 24f),
            },
            Kelp = new[]     // foot tile x, foot tile y, variant (Sprites/village/tiles/lunar-reef-kelp-N): blocked rim tiles beside the shelves
            {
                new Vector3(2f, 26f, 0f), new Vector3(5f, 32f, 2f), new Vector3(19f, 29f, 4f), new Vector3(19f, 23f, 1f), new Vector3(27f, 23f, 3f),
                new Vector3(27f, 33f, 0f), new Vector3(37f, 39f, 5f), new Vector3(45f, 35f, 2f), new Vector3(37f, 12f, 4f), new Vector3(12f, 15f, 0f),
                new Vector3(32f, 12f, 1f), new Vector3(14f, 19f, 5f), new Vector3(46f, 25f, 3f), new Vector3(5f, 20f, 4f),
            },
            Glows = new[]
            {
                new Vector4(60.6f, 4.1f, 2.3f, 3f),   // the crescent altar's giant pearl
                new Vector4(3f, 24.2f, 1f, 0f),       // the giant clam's pearl (Pearl Reef, west edge)
                new Vector4(10.3f, 32.8f, 1.1f, 0f),  // the closed shell gate's pearl
                new Vector4(25f, 13f, 0.8f, 1f), new Vector4(32f, 16.5f, 0.8f, 1f), new Vector4(41f, 27.5f, 0.9f, 1f), new Vector4(35.5f, 38f, 0.8f, 1f),   // glowing anemones
                new Vector4(4f, 40f, 0.8f, 1f), new Vector4(54f, 9.5f, 0.7f, 1f),
                new Vector4(36f, 11.5f, 0.8f, 2f), new Vector4(21f, 9f, 0.7f, 2f),   // violet coral
            },
            QuietRect = new RectInt(50, 10, 19, 22),   // Lunar Sanctum boss court
            Jellies = new[] { new Vector2(22f, 27f), new Vector2(23f, 38f), new Vector2(42f, 9f), new Vector2(60f, 38f), new Vector2(52f, 41f), new Vector2(7f, 9f) },
        };
    }
}
