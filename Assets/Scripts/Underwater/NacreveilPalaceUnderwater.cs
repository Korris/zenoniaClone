using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Where Nacreveil Palace's underwater pieces sit (tiles, y down like the rows; read on docs/reference/world-design/nacreveil-palace/nacreveil-palace-solids-full.jpg),
    /// reusing Lunar Reef Temple's UnderwaterAmbience (caustics, light shafts, bubbles, plankton, kelp sprites lunar-reef-kelp-N, glow halos, jellyfish): bubble vents at coral
    /// feet beside the ring road (never mid-plaza), shafts over the plaza / courts, no kelp sprites (painted in), glows on the waystone pearl, the palace doors, the bounty
    /// orb and the two gates, jellies over the abyss. A village: no boss court, so no quiet rect.
    /// </summary>
    public static class NacreveilPalaceUnderwater
    {
        public static readonly UnderwaterAmbience.Setup Setup = new UnderwaterAmbience.Setup
        {
            BubbleVents = new[]
            {
                new Vector2Int(12, 26), new Vector2Int(29, 23), new Vector2Int(43, 22), new Vector2Int(16, 36),
                new Vector2Int(46, 35), new Vector2Int(62, 30), new Vector2Int(9, 9), new Vector2Int(64, 9),
            },
            Shafts = new[]   // foot tile x, foot tile y, length (tiles)
            {
                new Vector3(20f, 20f, 18f), new Vector3(30f, 25f, 20f), new Vector3(43f, 27f, 20f), new Vector3(52f, 17f, 18f),
                new Vector3(12f, 10f, 16f), new Vector3(63f, 8f, 16f), new Vector3(36f, 32f, 18f),
            },
            Kelp = new Vector3[0],   // none: the painting already has kelp; sprites on cliff-edge tiles floated over the abyss in game (05/12/2026)
            Glows = new[]    // x, y, radius (tiles), kind (0 pearl, 1 jade coral, 2 violet coral, 3 altar)
            {
                new Vector4(36.5f, 20.5f, 1.6f, 0f),   // the pearl waystone
                new Vector4(36.5f, 11.2f, 1.4f, 3f),   // the palace doors
                new Vector4(50f, 31f, 1.2f, 1f),       // the bounty hall's coral orb
                new Vector4(67.5f, 28f, 1.3f, 1f),     // the royal shell gate (to Lunar Reef Temple)
                new Vector4(36f, 39.5f, 1.3f, 1f),     // the south tidal gate (Pearlharbor, blocked)
                new Vector4(67.5f, 5f, 1f, 2f),        // the sunken ruin arch altar (east royal court)
                new Vector4(6.5f, 5.5f, 0.9f, 1f),     // the west court shrine door
            },
            Jellies = new[] { new Vector2(70f, 14f), new Vector2(68f, 41f), new Vector2(4f, 42f), new Vector2(2f, 18f), new Vector2(58f, 2f), new Vector2(15f, 2f) },
        };
    }
}
