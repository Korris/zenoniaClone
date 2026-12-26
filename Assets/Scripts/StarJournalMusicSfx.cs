using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// UI sounds of the Celestial Music Box (Resources/Audio/sfx/ui/musicbox/mbox-*-a, 23/12/2026). Own small voice pool instead of GameSfx so that at most 2 sounds are
    /// audible at once and a new key note fades the previous one in ~25 ms. mbox-pluck is ONE music-box pluck recorded at C5: each chapter key plays it pitch-shifted to a
    /// note of C major (Profile C5 ... Settings B5), never random. Respects the Settings sound-effects switch (AudioPrefs.SfxOn). Tick must run every frame (fades).
    /// </summary>
    public static class StarJournalMusicSfx
    {
        const string Dir = "Audio/sfx/ui/musicbox/";
        const int Voices = 3; // 2 audible + 1 still fading out
        const float FadeSeconds = 0.025f, KeyVolume = 0.25f, GearVolume = 0.2f, OpenCloseVolume = 0.35f, ItemVolume = 0.15f, ConfirmVolume = 0.3f, InvalidVolume = 0.25f;
        /// <summary>Semitones above C5 per chapter (JournalTab order): C D E F G A B.</summary>
        static readonly int[] Semitones = { 0, 2, 4, 5, 7, 9, 11 };

        sealed class Voice { public AudioSource Src; public float BaseVolume, Fade = -1f, Started; public bool Key; }

        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly List<Voice> voices = new List<Voice>(Voices);
        static GameObject host;
        static bool openedBefore;

        public static float NotePitch(JournalTab chapter) { return Mathf.Pow(2f, Semitones[(int)chapter] / 12f); }

        /// <summary>The note of a chapter key (a chapter change).</summary>
        public static void Key(JournalTab chapter) { Play("mbox-pluck", KeyVolume, NotePitch(chapter), true); }

        /// <summary>The gear notch of a chapter change (random pitch 0.97-1.03).</summary>
        public static void Gear() { Play("mbox-gear", GearVolume, Random.Range(0.97f, 1.03f), false); }

        /// <summary>The menu opens: the full sound the first time in a session, the quick one after.</summary>
        public static void Open()
        {
            Play(openedBefore ? "mbox-open-quick" : "mbox-open", OpenCloseVolume, 1f, false);
            openedBefore = true;
        }

        public static void Close() { Play("mbox-close", OpenCloseVolume, 1f, false); }

        /// <summary>Page cues: "item" (an item selected), "equip", "confirm" (Use / confirm), "invalid" (a blocked action).</summary>
        public static void Cue(string cue)
        {
            switch (cue)
            {
                case "item": Play("mbox-item", ItemVolume, 1f, false); break;
                case "equip": Play("mbox-equip", ConfirmVolume, 1f, false); break;
                case "confirm": Play("mbox-confirm", ConfirmVolume, 1f, false); break;
                case "invalid": Play("mbox-invalid", InvalidVolume, 1f, false); break;
            }
        }

        static AudioClip Clip(string name)
        {
            AudioClip c;
            if (clips.TryGetValue(name, out c)) return c;
            c = Resources.Load<AudioClip>(Dir + name + "-a");
            if (c == null) Debug.LogWarning("[ZenoniaProto] Missing sound " + Dir + name + "-a");
            clips[name] = c;
            return c;
        }

        static void Ensure()
        {
            if (host != null && voices.Count == Voices) return;
            voices.Clear();
            host = new GameObject("MusicBoxSfx");
            Object.DontDestroyOnLoad(host);
            for (int i = 0; i < Voices; i++)
            {
                AudioSource s = host.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                voices.Add(new Voice { Src = s });
            }
        }

        static bool Audible(Voice v) { return v.Src.isPlaying && v.Fade < 0f; }

        static void Play(string name, float volume, float pitch, bool key)
        {
            if (!NetMode.RendersFx || !AudioPrefs.SfxOn) return;
            AudioClip clip = Clip(name);
            if (clip == null) return;
            Ensure();
            if (key) foreach (Voice v in voices) if (v.Key && Audible(v)) v.Fade = 0f; // a new note fades the previous one
            int audible = 0;
            foreach (Voice v in voices) if (Audible(v)) audible++;
            while (audible >= 2) // at most 2 UI sounds at once: the oldest fades out
            {
                Voice oldest = null;
                foreach (Voice v in voices) if (Audible(v) && (oldest == null || v.Started < oldest.Started)) oldest = v;
                if (oldest == null) break;
                oldest.Fade = 0f;
                audible--;
            }
            Voice use = null;
            foreach (Voice v in voices) if (!v.Src.isPlaying) { use = v; break; }
            if (use == null) foreach (Voice v in voices) if (use == null || v.Started < use.Started) use = v; // all busy: the oldest is cut
            use.Src.Stop();
            use.Src.clip = clip;
            use.Src.pitch = pitch;
            use.Src.volume = volume;
            use.Src.mute = false;
            use.BaseVolume = volume; use.Fade = -1f; use.Key = key; use.Started = Time.unscaledTime;
            use.Src.Play();
        }

        /// <summary>Runs the 25 ms fade-outs (unscaled time); cheap when nothing fades.</summary>
        public static void Tick(float dt)
        {
            if (host == null) return;
            foreach (Voice v in voices)
            {
                if (v.Fade < 0f) continue;
                v.Fade += dt;
                if (v.Fade >= FadeSeconds || !v.Src.isPlaying) { v.Src.Stop(); v.Fade = -1f; continue; }
                v.Src.volume = v.BaseVolume * (1f - v.Fade / FadeSeconds);
            }
        }
    }
}
