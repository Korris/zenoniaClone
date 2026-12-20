using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Bird calls on Sunshore Beach (user 19/12/2026: "làm thêm tiếng chim ở ngoài đảo biển"): the gull shadows of SunshoreAmbience.TickBirds call
    /// as they cross the view, so the sound always has a bird to belong to. Not every group calls (a call every few seconds would nag): a gull
    /// group calls 55 % of the time, a flock always, never two calls within MinGapSec. Quiet ambience level, own random pitch; the Settings sound
    /// effects switch mutes it (GameSfx). Clips: ElevenLabs, server-api/scripts/generate-sound-effects.mjs (sunshore-gulls, sunshore-gull-flock).
    /// </summary>
    public static class SunshoreBirdCalls
    {
        const float MinGapSec = 6f, GroupChance = 0.55f, GroupVolume = 0.32f, FlockVolume = 0.4f;
        static readonly string[] Group = { "ambience/sunshore/sunshore-gulls-a", "ambience/sunshore/sunshore-gulls-b", "ambience/sunshore/sunshore-gulls-c" };
        static readonly string[] Flock = { "ambience/sunshore/sunshore-gull-flock-a", "ambience/sunshore/sunshore-gull-flock-b" };
        static float lastAt = -100f;

        /// <summary>A gull group (flock = false) or the big flock shadow just started crossing the view.</summary>
        public static void BirdsCrossing(bool flock)
        {
            if (Time.unscaledTime - lastAt < MinGapSec || (!flock && Random.value > GroupChance)) return;
            lastAt = Time.unscaledTime;
            string[] set = flock ? Flock : Group;
            GameSfx.Play(set[Random.Range(0, set.Length)], flock ? FlockVolume : GroupVolume, 0.08f);
        }
    }
}
