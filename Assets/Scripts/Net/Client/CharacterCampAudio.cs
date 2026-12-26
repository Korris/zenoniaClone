using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sound of the Create Character camp (plan from ChatGPT: docs/reference/character-camp/camp-music-prompt-chatgpt.txt).
    /// While the camp is open: its own music "character-camp" (GameMusic crossfade; the map track comes back on close) and three ambience
    /// loops at ChatGPT's starting levels (waves 22 %, campfire 15 %, palm wind 10 %) plus a far gull call every 12-25 s.
    /// Picking a class plays its short musical sting (guitar, celesta, flute, strings, harp, marimba) on top; the music never changes.
    /// Ambience follows the Settings sound-effects switch. Files: Audio/music/character-camp.ogg, Audio/sfx/ambience/character-camp/,
    /// Audio/sfx/ui/character-camp/ (server-api/scripts/generate-music.mjs + generate-sound-effects.mjs, Tools/make-music-loop.py).
    /// </summary>
    public sealed class CharacterCampAudio : MonoBehaviour
    {
        const string Track = "character-camp";
        static readonly string[] Loops = { "ambience/character-camp/camp-waves-a", "ambience/character-camp/camp-fire-a", "ambience/character-camp/camp-wind-a" };
        static readonly float[] LoopVolume = { 0.22f, 0.15f, 0.10f };
        static readonly string[] Gulls = { "ambience/sunshore/sunshore-gulls-a", "ambience/sunshore/sunshore-gulls-b", "ambience/sunshore/sunshore-gulls-c" };
        const float FadeSeconds = 1.2f;

        AudioSource[] loops;
        bool open;
        float nextGull;

        /// <summary>The camp opened: its music in, ambience fading up.</summary>
        public void Begin()
        {
            if (!NetMode.RendersFx) return;
            if (loops == null) BuildLoops();
            open = true;
            nextGull = Time.unscaledTime + Random.Range(6f, 12f);
            GameMusic.Play(Track);
            foreach (AudioSource s in loops) if (s.clip != null && !s.isPlaying) { s.volume = 0f; s.Play(); }
        }

        /// <summary>The camp closed: the current map's music comes back (a new hero or the character list), ambience fades out.</summary>
        public void End()
        {
            if (!open) return;
            open = false;
            if (MapRegistry.Current != null) GameMusic.Play(MapRegistry.Current.Music);
        }

        /// <summary>A class was picked: its short musical sting.</summary>
        public static void Sting(HeroClass id)
        {
            GameSfx.Play("ui/character-camp/camp-pick-" + StingName(id) + "-a", 0.7f, 0f);
        }

        static string StingName(HeroClass id)
        {
            switch (id)
            {
                case HeroClass.Wizard: return "battlemage";
                case HeroClass.Mechanic: return "mechanic";
                case HeroClass.Assassin: return "assassin";
                case HeroClass.Cleric: return "cleric";
                case HeroClass.Archer: return "archer";
                default: return "warrior";
            }
        }

        void BuildLoops()
        {
            loops = new AudioSource[Loops.Length];
            for (int i = 0; i < Loops.Length; i++)
            {
                AudioSource s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = true;
                s.spatialBlend = 0f;
                s.volume = 0f;
                s.clip = Resources.Load<AudioClip>("Audio/sfx/" + Loops[i]);
                if (s.clip == null) Debug.LogWarning("[ZenoniaProto] Missing camp ambience Resources/Audio/sfx/" + Loops[i]);
                loops[i] = s;
            }
        }

        void Update()
        {
            if (loops == null) return;
            bool on = open && AudioPrefs.SfxOn;
            float step = Time.unscaledDeltaTime / FadeSeconds;
            for (int i = 0; i < loops.Length; i++)
            {
                AudioSource s = loops[i];
                s.volume = Mathf.MoveTowards(s.volume, on ? LoopVolume[i] : 0f, step * LoopVolume[i]);
                if (!open && s.isPlaying && s.volume <= 0f) s.Stop();
            }
            if (on && Time.unscaledTime >= nextGull)
            {
                nextGull = Time.unscaledTime + Random.Range(12f, 25f);
                GameSfx.Play(Gulls[Random.Range(0, Gulls.Length)], 0.3f, 0.08f);
            }
        }
    }
}
