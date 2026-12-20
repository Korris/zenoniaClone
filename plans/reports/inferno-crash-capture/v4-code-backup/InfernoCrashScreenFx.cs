using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Screen-level light of the Warrior's Inferno Crash, local caster only (learned from the reference game's clip, docs/reference/skill-mythology/
    /// vfx-lessons-reference-game-butterfly-clip.md): white speed lines from the screen edges during the leap, a warm orange tint + soft vignette at
    /// the landing and a stronger one at the finisher, one short flash and ONE red / cyan edge-split pulse (a stand-in for chromatic aberration: there is
    /// no post-process pass to split the real picture) on the finisher beat. Drawn by IMGUI over the world on real time, like ScreenFlash.
    /// </summary>
    public sealed class InfernoCrashScreenFx : MonoBehaviour
    {
        static InfernoCrashScreenFx live;
        static Texture2D vignette, fade;
        float leapUntil, landAt = -9f, finaleAt = -9f;

        static void Ensure()
        {
            if (live != null || !NetMode.RendersFx || !FeelConfig.FxOn) return;
            live = new GameObject("InfernoCrashScreenFx").AddComponent<InfernoCrashScreenFx>();
            DontDestroyOnLoad(live.gameObject);
            if (vignette == null) vignette = Radial(64, 0.45f, 1.05f);
            if (fade == null) fade = Edge(64);
        }

        /// <summary>Builds the object and its two gradient textures ahead of the first cast.</summary>
        public static void Warm() { Ensure(); }

        /// <summary>Speed lines for the leap's duration (seconds).</summary>
        public static void Leap(float seconds) { Ensure(); if (live != null) live.leapUntil = Time.unscaledTime + seconds; }
        public static void Land() { Ensure(); if (live != null) live.landAt = Time.unscaledTime; }
        public static void Finale() { Ensure(); if (live != null) live.finaleAt = Time.unscaledTime; }

        /// <summary>Transparent in the middle, black at the corners.</summary>
        static Texture2D Radial(int n, float inner, float outer)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x / (n - 1f) - .5f, y / (n - 1f) - .5f).magnitude * 2f;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, d))));
                }
            t.Apply();
            return t;
        }

        /// <summary>Horizontal gradient: opaque at the left edge, clear at the right (edge fringe).</summary>
        static Texture2D Edge(int n)
        {
            var t = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < n; x++) t.SetPixel(x, 0, new Color(1f, 1f, 1f, 1f - x / (n - 1f)));
            t.Apply();
            return t;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime, w = Screen.width, h = Screen.height;
            GUI.depth = -100;
            float landK = Mathf.Clamp01(1f - (now - landAt) / .7f), finK = Mathf.Clamp01(1f - (now - finaleAt) / 1.4f);
            if (landK > 0f && now >= landAt || finK > 0f && now >= finaleAt)
            {
                // V4c: only a brief, subtle warm vignette (alpha <= 0.12). The full-screen orange tint, the cream flash and the red / cyan edge split
                // read as a broken colour wash in game and are gone.
                float k = Mathf.Max(landK * .6f, finK);
                GUI.color = new Color(.45f, .12f, 0f, .12f * k);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), vignette);
            }
            if (now < leapUntil) SpeedLines(w, h, leapUntil - now);
            GUI.color = Color.white;
        }

        /// <summary>White streaks racing in from the screen edges (never the centre): 18 thin lines, a new pattern every ~60 ms.</summary>
        static void SpeedLines(float w, float h, float left)
        {
            int seed = (int)(Time.unscaledTime * 16f);
            Matrix4x4 keep = GUI.matrix;
            for (int i = 0; i < 28; i++)
            {
                float a = Hash(seed * 31 + i) * 6.283f, len = h * (.14f + .16f * Hash(seed + i * 7)), r0 = h * (.38f + .12f * Hash(i + 3 * seed));
                Vector2 c = new Vector2(w * .5f + Mathf.Cos(a) * r0 * 1.5f, h * .5f + Mathf.Sin(a) * r0), dir = (new Vector2(w * .5f, h * .5f) - c).normalized;
                GUI.matrix = keep;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, c);
                GUI.color = new Color(1f, 1f, 1f, .7f * Mathf.Clamp01(left / .08f));
                GUI.DrawTexture(new Rect(c.x, c.y - 1.5f, len, 3f), Texture2D.whiteTexture);
            }
            GUI.matrix = keep;
        }

        static float Hash(int i) { return Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.5453f, 1f); }
    }
}
