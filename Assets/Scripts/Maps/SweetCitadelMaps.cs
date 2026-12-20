namespace ZenoniaProto
{
    /// <summary>A Sweet Citadel map with its prop placement data (decor, steam, river, castle hook) for the client-only living layer.</summary>
    public interface ISweetCitadelMap
    {
        SweetCitadelPropData Data { get; }
    }

    /// <summary>
    /// Everything keyed "Sweet Citadel" (Vivid unit scale / camera, beach-style shadows, the living layer, crowd spacing) asks here, so map 1
    /// (<see cref="SweetCitadel1Map"/>) and map 2 (<see cref="SweetCitadel2Map"/>, 15/12/2026) behave the same.
    /// </summary>
    public static class SweetCitadelMaps
    {
        public static bool Is(string mapId) { return SweetCitadel1Map.Is(mapId) || SweetCitadel2Map.Is(mapId); }
        public static bool Is(IGameMap map) { return map != null && Is(map.Id); }
    }
}
