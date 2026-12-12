using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Looping background music from Resources/Audio/music (frost-hollow, oakhaven-village). Play() fades the new track in and the old one
    /// out (two sources), so a map change never cuts the music abruptly. Unscaled time: hit-stop and the paused inventory do not affect it.
    /// PlayJingle plays a short one-shot track (the Card Duel result music) on a third source: the background music ducks to silence while it plays and fades back in after it,
    /// and the same Settings slider (AudioPrefs.MusicVolume, 0 = off) scales / mutes it. The slider applies live, also mid-fade and while ducked.
    /// </summary>
    public class GameMusic : MonoBehaviour
    {
        public const float Volume = 0.55f; // full slider; the player's level multiplies it (Level)
        const float FadeSeconds = 1.2f, DuckFadeSeconds = 0.25f;
        static GameMusic instance;

        /// <summary>Source volume the music aims for now: Volume x the Settings music slider (0 when the slider is at 0).</summary>
        static float Level { get { return Volume * AudioPrefs.MusicVolume; } }
        AudioSource current, previous, jingle;
        string playing;

        public static void Init(Transform parent)
        {
            var go = new GameObject("Music");
            go.transform.SetParent(parent, false);
            instance = go.AddComponent<GameMusic>();
            instance.current = instance.NewSource();
            instance.previous = instance.NewSource();
            instance.jingle = instance.NewSource();
            instance.jingle.loop = false;
        }

        /// <summary>Plays Resources/Audio/music/&lt;track&gt; once on top of the silenced background music (it comes back when the jingle ends). Music off in Settings = nothing plays. A missing file logs once.</summary>
        public static void PlayJingle(string track)
        {
            if (instance == null || !AudioPrefs.MusicOn) return;
            var clip = Resources.Load<AudioClip>("Audio/music/" + track);
            if (clip == null) { Debug.LogWarning("[ZenoniaProto] Missing jingle Resources/Audio/music/" + track); return; }
            instance.jingle.Stop();
            instance.jingle.clip = clip;
            instance.jingle.volume = Level;
            instance.jingle.Play();
        }

        AudioSource NewSource()
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        /// <summary>Crossfades to Resources/Audio/music/&lt;track&gt;; a missing file logs once and keeps the current music.</summary>
        public static void Play(string track)
        {
            if (instance == null || track == instance.playing) return;
            var clip = Resources.Load<AudioClip>("Audio/music/" + track);
            if (clip == null) { Debug.LogWarning("[ZenoniaProto] Missing music Resources/Audio/music/" + track); return; }
            instance.playing = track;
            AudioSource s = instance.previous; // swap: the old track fades out on `previous`
            instance.previous = instance.current;
            instance.current = s;
            s.clip = clip;
            s.volume = 0f;
            s.Play();
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime / FadeSeconds * Volume;
            bool ducked = jingle.isPlaying; // a jingle owns the speakers: the map music keeps its place but goes quiet, then fades back in
            float level = Level;
            jingle.volume = level;
            current.volume = Mathf.MoveTowards(current.volume, ducked ? 0f : level, ducked ? Time.unscaledDeltaTime / DuckFadeSeconds * Volume : step); // Settings slider: fades to the new level (to 0 = off), the track keeps its place
            previous.volume = Mathf.MoveTowards(previous.volume, 0f, step);
            if (previous.isPlaying && previous.volume <= 0f) previous.Stop();
        }

        void OnDestroy() { if (instance == this) instance = null; }
    }
}
