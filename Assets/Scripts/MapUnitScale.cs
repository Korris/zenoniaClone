using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Per-map drawing scale of the units (heroes, monsters) and default camera view height, for maps painted in the "Vivid Chibi Fantasy" style that must
    /// look like D:\tong-mau.png on screen (13/12/2026). The Sunshore Beach v2 painting (144x96) has its props at the old hero scale (palm 2x hero, rocks
    /// 1.2-1.5x hero), while tong-mau has palm 1.3x hero, rocks ~0.6x hero, monsters ~0.8x hero and the hero ~18 % of the screen height (12 % in game).
    /// So on that map heroes and monsters are DRAWN 1.5x larger (hit boxes, reach, foot collision and every server number unchanged, like the
    /// dev-start.json heroScale test switch) and the camera shows a little less (view height 216 -> 200 units, hero ~18 % of the screen).
    /// Every other map is 1 / the shared ViewHeightUnits; a dev-start.json heroScale / cameraViewHeight still wins (it multiplies / replaces).
    /// </summary>
    public static class MapUnitScale
    {
        public const float SunshoreUnits = 1.5f;
        public const float SunshoreViewHeight = 200f; // x1.08 closer (ChatGPT 13/12 08:00: x1.2 made the hero ~20 % of the screen, tong-mau 18 %)

        /// <summary>Drawing scale of units on this map (1 = normal).</summary>
        /// 24/12/2026, user: "luôn luôn đặt là 1,0 để đồng bộ size nhân vật giữa các map, ko bao giờ được nâng lên" -> every map 1 (Sunshore /
        /// Sweet Citadel 1 no longer draw units 1.5x). SunshoreUnits stays only as the art reference constant used by ppu maths (HeroRenderer, AstralKinDemo).
        public static float For(string mapId) { return 1f; }

        /// <summary>Maps painted at the Vivid / Astral Kin scale (hero 2.23 tiles): both Sunshore halves and Sweet Citadel map 1 (14/12/2026, "camera like Sunshore").</summary>
        public static bool IsVivid(string mapId) { return SunshoreBeachMap.Is(mapId) || SweetCitadelMaps.Is(mapId); }

        /// <summary>Drawing scale of units on the current map.</summary>
        public static float Current { get { return MapRegistry.Current != null ? For(MapRegistry.Current.Id) : 1f; } }

        /// <summary>Default camera view height (world units, top to bottom) on the current map.</summary>
        public static float ViewHeight
        {
            get { return GameConfig.ViewHeightUnits; }   // 24/12/2026: same camera on every map, so the hero is the same size on screen everywhere
        }
    }
}
