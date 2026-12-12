using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Surface-aware contact shadow data (Harmony round 2, ChatGPT 12/12): which ground surface lies under a footprint, from a per-map grid built offline from the map data
    /// (Tools/build-frost-hollow-surface-grid.py), never from pixels at run time. Each surface has a shadow tint and a strength; GroundShadowBlobs blends between them while a unit
    /// walks from one surface to another. Inactive (no `shadowSurfaces` in the map's atmosphere config) = the old single FakeSun tint everywhere.
    /// </summary>
    public static class SurfaceShadows
    {
        public static bool Active;
        public static float HoverAlpha = 0.75f, HoverSize = 0.90f, TransitionSec = 0.15f;
        /// <summary>Strength of the shadow of a standing hero this rule is measured against (FakeSun hero blob alpha).</summary>
        const float RefAlpha = 0.28f;
        static byte[] grid; static int w, h;
        static Color[] tints; static float[] mul;
        public const int None = -1;

        public static void Set(MapAtmosphereConfig.ShadowSurfaces c)
        {
            Active = false; grid = null;
            if (MapAtmosphereDebug.LayerOff("surface-shadow")) return;   // A/B: `--atm-off surface-shadow`
            if (c == null || c.tints == null || c.alphas == null || c.tints.Length == 0 || c.tints.Length != c.alphas.Length) return;
            TextAsset t = string.IsNullOrEmpty(c.grid) ? null : Resources.Load<TextAsset>(c.grid);
            if (t == null) { Debug.LogWarning("[atm] shadow surface grid missing: " + c.grid); return; }
            string[] lines = t.text.Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            h = lines.Length; w = 0; foreach (string l in lines) w = Mathf.Max(w, l.TrimEnd('\r').Length);
            grid = new byte[w * h];
            for (int y = 0; y < h; y++) { string l = lines[y].TrimEnd('\r'); for (int x = 0; x < l.Length; x++) grid[y * w + x] = (byte)Mathf.Clamp(l[x] - '0', 0, c.tints.Length - 1); }
            tints = new Color[c.tints.Length]; mul = new float[c.tints.Length];
            for (int i = 0; i < tints.Length; i++) { Color k = Color.white; ColorUtility.TryParseHtmlString(c.tints[i], out k); tints[i] = k; mul[i] = c.alphas[i] * Mathf.Max(0.1f, c.alphaGain) / RefAlpha; }
            if (c.heightK != null && c.heightK.Length >= 2 && c.heightK.Length == c.heightSize.Length && c.heightK.Length == c.heightAlpha.Length) { hk = c.heightK; hs = c.heightSize; ha = c.heightAlpha; }
            HoverAlpha = c.hoverAlpha; HoverSize = c.hoverSize; TransitionSec = Mathf.Max(0.02f, c.transitionSec);
            Active = true;
        }

        /// <summary>Surface index under a world position (the footprint, not the raised sprite); the map's own tile size is 16 units, row 0 at the top.</summary>
        public static int At(Vector2 pos)
        {
            if (grid == null) return None;
            int tx = Mathf.FloorToInt(pos.x / GameConfig.TileUnits), ty = h - 1 - Mathf.FloorToInt(pos.y / GameConfig.TileUnits);
            if (tx < 0 || ty < 0 || tx >= w || ty >= h) return 0;
            return grid[ty * w + tx];
        }

        static float[] hk = { 0f, 0.33f, 0.66f, 1f }, hs = { 1f, 1.1f, 1.2f, 1.3f }, ha = { 1f, 0.8f, 0.65f, 0.45f };

        /// <summary>Shadow size and alpha factor at height k (0 grounded .. 1 high jump): grounded 1 / 1, hover 1.10 / 0.80, fly 1.20 / 0.65, jump 1.30 / 0.45. The shadow itself stays on the ground anchor.</summary>
        public static void Height(float k, out float size, out float alpha)
        {
            k = Mathf.Clamp01(k); int i = 0;
            while (i < hk.Length - 2 && k > hk[i + 1]) i++;
            float t = Mathf.InverseLerp(hk[i], hk[i + 1], k);
            size = Mathf.Lerp(hs[i], hs[i + 1], t); alpha = Mathf.Lerp(ha[i], ha[i + 1], t);
        }

        public static Color Tint(int i) { return tints[Mathf.Clamp(i, 0, tints.Length - 1)]; }
        public static float AlphaMul(int i) { return mul[Mathf.Clamp(i, 0, mul.Length - 1)]; }
    }
}
