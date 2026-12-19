using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Divine Aegis cast ending (user 19/12/2026: "sau khi hiệu ứng kết thúc thì kính vỡ", then "bể vài tiếng luôn"): the three glass panes of
    /// the cast (ClericCrestFx.Glass) break one after another instead of fading: middle pane first, then left, then right. Each pane bursts its
    /// own shards (UltimateFx shard particles, falling under gravity) and plays its own glass-break sound (ElevenLabs, 3 variants, random pitch;
    /// server-api/scripts/generate-sound-effects.mjs). Crowd: `dim` from ClericLightFx.DimFor (1 own, 0.7 party, 0.35 anyone else): fewer
    /// shards, quieter, strangers silent.
    /// </summary>
    public static class ClericAegisGlassShatter
    {
        /// <summary>Cast time (s) each pane (0 left, 1 middle, 2 right) breaks; ClericCrestFx hides a pane quickly from its time.</summary>
        public static readonly float[] BreakSec = { 2.17f, 2.04f, 2.31f };
        // Pane layout at full rise, world units from the cast anchor (matches ClericCrestFx.Glass with rise = 1)
        static readonly float[] PaneX = { -49f, 0f, 49f }, PaneMidY = { 48.5f, 56f, 48.5f }, PaneHalfW = { 18f, 30f, 18f }, PaneHalfH = { 32f, 40f, 32f };
        const float SoundGapSec = 0.08f;                                   // several Clerics casting together: no pile of identical cracks
        static readonly string[] Sounds = { "skills/cleric/divine-aegis-shatter-a", "skills/cleric/divine-aegis-shatter-b", "skills/cleric/divine-aegis-shatter-c" };
        static readonly Color GlassLight = ClericLightLook.Hex(0xD9F3F6), GlassBlue = ClericLightLook.Hex(0x9DDAEC);
        static float lastSound = -1f;
        static int lastClip = -1;

        public static void Play(Vector2 origin, float dim, int pane)
        {
            if (!NetMode.RendersFx) return;
            bool main = pane == 1;
            if (FeelConfig.FxOn)
            {
                int count = (dim >= 0.99f ? 14 : dim >= 0.6f ? 8 : 4) + (main ? 4 : 0);
                for (int i = 0; i < count; i++)
                {
                    Vector2 at = origin + new Vector2(PaneX[pane] + Random.Range(-PaneHalfW[pane], PaneHalfW[pane]), PaneMidY[pane] + Random.Range(-PaneHalfH[pane], PaneHalfH[pane]));
                    UltimateFx.Shards(at, 1, 55f, i % 2 == 0 ? GlassLight : GlassBlue);
                }
                if (dim >= 0.6f) UltimateFx.Sparkles(origin + new Vector2(PaneX[pane], PaneMidY[pane]), dim >= 0.99f ? 6 : 3, GlassLight);
            }
            if (dim < 0.6f || Time.unscaledTime - lastSound < SoundGapSec) return;
            lastSound = Time.unscaledTime;
            int clip = (lastClip + Random.Range(1, Sounds.Length)) % Sounds.Length;   // never the same clip twice in a row
            lastClip = clip;
            GameSfx.Play(Sounds[clip], (dim >= 0.99f ? 0.85f : 0.45f) * (main ? 1f : 0.8f), 0.12f);
        }
    }
}
