using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace ZenoniaProto
{
    /// <summary>
    /// New-player anime intro (25/12/2026, user: "tạo 1 đoạn phim anime dựa trên các nhân vật thú của tui, chiếu khi người chơi tạo acc mới
    /// bước vào thế giới game"). Plays StreamingAssets/intro/asteria-intro.mp4 full screen once, right after a hero is created
    /// (AccountFlow.Create), with a Skip button and Esc / Enter / click-after-1s to skip. No file = no intro (the flow just continues).
    /// Video made with Higgsfield (MAGI-2, 15 s) from the six animal heroes lineup; source notes in docs/reference/intro-cutscene/.
    /// </summary>
    public sealed class IntroCutscene : MonoBehaviour
    {
        const string File = "intro/asteria-intro.mp4";
        VideoPlayer player;
        RenderTexture target;
        Action done;
        float started;
        bool finished;

        public static bool Playing { get; private set; }

        /// <summary>Plays the intro then calls `onDone` (at once when the video file is missing or it cannot play).</summary>
        public static void Play(Action onDone)
        {
            string path = Path.Combine(Application.streamingAssetsPath, File);
            if (Playing || !System.IO.File.Exists(path)) { onDone?.Invoke(); return; }
            var go = new GameObject("IntroCutscene");
            DontDestroyOnLoad(go);
            var c = go.AddComponent<IntroCutscene>();
            c.done = onDone;
            c.Begin(path);
        }

        void Begin(string path)
        {
            Playing = true;
            started = Time.unscaledTime;
            target = new RenderTexture(1280, 720, 0);
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.Url;
            player.url = path;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = target;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            var audio = gameObject.AddComponent<AudioSource>();
            audio.volume = AudioListener.volume > 0 ? 1f : 0f;
            player.SetTargetAudioSource(0, audio);
            player.loopPointReached += _ => Finish();
            player.errorReceived += (_, msg) => { Debug.LogWarning("[ZenoniaProto] intro video: " + msg); Finish(); };
            player.Play();
        }

        void Update()
        {
            if (finished) return;
#if ENABLE_LEGACY_INPUT_MANAGER
            bool skip = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#elif ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool skip = kb != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
#else
            bool skip = false;
#endif
            if (skip && Time.unscaledTime - started > 1f) Finish();
        }

        void OnGUI()
        {
            if (finished) return;
            GUI.depth = -1000;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.blackTexture);
            if (player != null && player.isPrepared)
            {
                // letterbox 16:9 into the screen
                float w = Screen.width, h = w * 9f / 16f;
                if (h > Screen.height) { h = Screen.height; w = h * 16f / 9f; }
                GUI.DrawTexture(new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h), target, ScaleMode.StretchToFill);
            }
            float s = Mathf.Max(1f, Screen.height / 720f);
            var r = new Rect(Screen.width - 150 * s, Screen.height - 64 * s, 130 * s, 44 * s);
            var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(18 * s) };
            if (Time.unscaledTime - started > 1f && GUI.Button(r, "Skip ▶", style)) Finish();
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            Playing = false;
            if (player != null) player.Stop();
            if (target != null) target.Release();
            Action cb = done; done = null;
            Destroy(gameObject);
            cb?.Invoke();
        }
    }
}
