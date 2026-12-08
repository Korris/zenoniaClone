namespace ZenoniaProto
{
    /// <summary>
    /// Engine-free per-map rule of the day / night cycle (07/12/2026): indoor maps (caves, dungeons, sea floor) keep their own fixed light,
    /// lava maps get a milder cycle and keep their self-lit lava bright at night, every other map follows the sky in full.
    /// Map ids are strings so the server tests can read this without the map classes.
    /// </summary>
    public static class DayNightMapRules
    {
        /// <summary>No sky: caves, dungeons, boss rooms, underwater maps.</summary>
        static readonly string[] Indoor =
        {
            "rootburrow", "rootburrow2", "rootburrow3", "thornheartChamber", "frostfangDen", "tauAncientRootShrine",
            "hallOfJudgement", "lunarReefTemple", "nacreveilPalace",
        };

        /// <summary>Maps whose ground glows by itself (lava): softer night, warm bright pixels kept.</summary>
        static readonly string[] SelfLit = { "embermawCaldera" };

        /// <summary>How much of the cycle shows on the map: 1 outdoors, 0.65 on lava maps, 0 indoors.</summary>
        public static float Strength(string mapId)
        {
            if (string.IsNullOrEmpty(mapId) || Contains(Indoor, mapId)) return 0f;
            return Contains(SelfLit, mapId) ? 0.65f : 1f;
        }

        /// <summary>Share of the darkening that warm, bright pixels (lava, fire) skip: 0.85 on lava maps, 0 elsewhere (sand and sandstone stay graded).</summary>
        public static float WarmGlowKeep(string mapId) { return !string.IsNullOrEmpty(mapId) && Contains(SelfLit, mapId) ? 0.85f : 0f; }

        public static bool IsIndoor(string mapId) { return Strength(mapId) <= 0f; }

        static bool Contains(string[] list, string id)
        {
            foreach (string s in list) if (s == id) return true;
            return false;
        }
    }
}
