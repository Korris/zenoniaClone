using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The two volume sliders of the Settings window: background music and sound effects (hero swings, hits, skills, loot), 0..1 each.
    /// A per-device preference kept in PlayerPrefs (not in the save or on the server). 0 = off: MusicOn / SfxOn are simply "volume above 0",
    /// so GameMusic fades to silence and GameSfx / SkillSfx / skill loops skip their clips exactly as with the old on / off switches.
    /// Defaults (10/12/2026, user: the music drowned the hits): music 0.4 (x GameMusic.Volume 0.55 = 0.22 on the source, -13 dB),
    /// sound 1. Numbers measured on the clips: oakhaven-village loud windows -12 dBFS, frost-hollow -15; warrior hit-a / b -12,
    /// crit-a -18, slash1 -18 (all before the 0.8-0.85 the callers pass). At 0.4 the loudest map music sits at about -25 dBFS, so
    /// even the quiet swings and crits are ~6 dB over it and the hits ~13 dB over it (before: music -17, swings / crits -20).
    /// Migration (key version 1): a device that only had the old switches gets music 0.4 / 0 and sound 1 / 0 from them, once.
    /// </summary>
    public static class AudioPrefs
    {
        public const float DefaultMusic = 0.4f, DefaultSfx = 1f;
        const string MusicKey = "zenonia.audio.music", SfxKey = "zenonia.audio.sfx"; // old on / off switches (1 / 0), read once for the migration
        const string MusicVolKey = "zenonia.audio.musicVolume", SfxVolKey = "zenonia.audio.sfxVolume", VersionKey = "zenonia.audio.version";
        const int Version = 1;
        static bool loaded;
        static float musicVolume = DefaultMusic, sfxVolume = DefaultSfx;

        /// <summary>Music level 0..1, applied live by GameMusic (it multiplies GameMusic.Volume). Flush() writes it to disk.</summary>
        public static float MusicVolume { get { Load(); return musicVolume; } set { Load(); musicVolume = Mathf.Clamp01(value); Store(MusicVolKey, musicVolume); } }

        /// <summary>Sound effect level 0..1 (multiplies every one-shot and skill loop). Flush() writes it to disk; 0 also mutes what is playing now.</summary>
        public static float SfxVolume
        {
            get { Load(); return sfxVolume; }
            set { Load(); sfxVolume = Mathf.Clamp01(value); Store(SfxVolKey, sfxVolume); GameSfx.ApplyMute(sfxVolume <= 0f); }
        }

        /// <summary>Background music audible (slider above 0).</summary>
        public static bool MusicOn { get { return MusicVolume > 0f; } }

        /// <summary>Sound effects audible (slider above 0).</summary>
        public static bool SfxOn { get { return SfxVolume > 0f; } }

        /// <summary>Writes the levels to disk (the Settings slider calls it on release).</summary>
        public static void Flush()
        {
            try { PlayerPrefs.Save(); }
            catch (System.Exception e) { Debug.LogWarning("[ZenoniaProto] could not save the sound settings: " + e.Message); }
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (PlayerPrefs.GetInt(VersionKey, 0) < Version)
                {
                    // first run with sliders: new quieter music default for everyone (old saved levels were 'on' at the loud level), keep a switched-off sound off
                    musicVolume = PlayerPrefs.GetInt(MusicKey, 1) != 0 ? DefaultMusic : 0f;
                    sfxVolume = PlayerPrefs.GetInt(SfxKey, 1) != 0 ? DefaultSfx : 0f;
                    PlayerPrefs.SetFloat(MusicVolKey, musicVolume);
                    PlayerPrefs.SetFloat(SfxVolKey, sfxVolume);
                    PlayerPrefs.SetInt(VersionKey, Version);
                    PlayerPrefs.Save();
                    return;
                }
                musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolKey, DefaultMusic));
                sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolKey, DefaultSfx));
            }
            catch (System.Exception e) { Debug.LogWarning("[ZenoniaProto] could not read the sound settings: " + e.Message); } // keep the defaults
        }

        static void Store(string key, float v)
        {
            try { PlayerPrefs.SetFloat(key, v); } // no disk write per drag frame: Flush (slider release) or Unity's quit saves it
            catch (System.Exception e) { Debug.LogWarning("[ZenoniaProto] could not save the sound settings: " + e.Message); } // still applies for this run
        }
    }
}
