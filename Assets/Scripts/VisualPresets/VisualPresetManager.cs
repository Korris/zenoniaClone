using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    public sealed class VisualPresetManager : MonoBehaviour
    {
        enum Mode { Sharp, Harmony, Split, Anime }
        static VisualPresetManager active;
        readonly Dictionary<Sprite, Sprite> softFrames = new Dictionary<Sprite, Sprite>();
        readonly Dictionary<Sprite, Sprite> paintedFrames = new Dictionary<Sprite, Sprite>();
        readonly Dictionary<Sprite, Sprite> animeFrames = new Dictionary<Sprite, Sprite>();
        Mode mode;
        int checkFrame = -1;
        SunshoreSoftScenery scenery;
        SunshoreSoftLife life;
        readonly SunshoreFoliage foliage = new SunshoreFoliage();
        internal static SunshoreFoliage Foliage => active != null ? active.foliage : null;
        // Temporary Sunshore trial. Only presentation, never the sprite selection.
        bool sharpLife = true;
        static bool LivingWorld => SoftWorld || (active != null && active.sharpLife && active.mode == Mode.Sharp);
        internal static float Wind => LivingWorld && FeelConfig.FxOn ? SharedWindGust.Value : 0f;
        internal static float SeaLight(Vector2 p) => SoftWorld && active.life != null ? active.life.SeaLight(p) : 0f;
        internal static bool Available => active != null;
        internal static bool SharpLight => active != null && active.mode == Mode.Sharp;
        internal static bool AnimeLight => active != null && active.mode == Mode.Anime;
        internal static float HeroArtScale => AnimeLight ? 1.10f : 1f;
        internal static bool SoftWorld => active != null && (active.mode == Mode.Harmony || active.mode == Mode.Anime);

        // One drifting pattern for shaft brightness and light on nearby characters.
        internal static float Sunlight(Vector3 p, float time) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, .76f,
                Mathf.PerlinNoise(p.x / 210f + time * .028f, p.y / 165f + time * .012f)));

        void LateUpdate()
        {
            if (active != this) return;
            if (!LivingWorld) return;
            Camera camera = Camera.main;
            if (SoftWorld)
            {
                if (scenery == null) scenery = new SunshoreSoftScenery(transform.parent, life?.Root);
                scenery.Show(camera);
            }
            if (life == null)
            {
                foliage.FindPlants(transform.parent);
                life = new SunshoreSoftLife(transform);
            }
            life.Tick(camera);
            foliage.Tick(camera);
        }
        float labelUntil;

        void Awake()
        {
            active = this;
            var args = Bootstrap.LaunchArgs ?? Environment.GetCommandLineArgs();
            sharpLife = Array.IndexOf(args, "--sharp-static") < 0;
            if (Array.IndexOf(args, "--check-sunshore-presets") >= 0) checkFrame = 0;
            if (Array.IndexOf(args,"--capture-sunshore-depth")>=0 && Array.IndexOf(args,"--shots")>=0)
                StartCoroutine(CaptureDepth());
            int i = Array.IndexOf(args, "--visual-preset");
            if (i >= 0 && i + 1 < args.Length && Enum.TryParse(args[i + 1], true, out Mode m) && Enum.IsDefined(typeof(Mode), m))
                Select(m);
        }

        // Exercise the same two preset transitions in a single fixed-camera capture.
        System.Collections.IEnumerator CaptureDepth()
        {
            yield return new WaitForSecondsRealtime(8);
            Select(Mode.Anime);
            yield return new WaitForSecondsRealtime(7);
            Select(Mode.Sharp);
        }

        public static Sprite Resolve(Sprite original, SpriteRenderer body)
        {
            if (active == null || active.mode == Mode.Sharp || original == null) return original;
            if (active.mode == Mode.Split)
            {
                Camera cam = Camera.main;
                if (cam == null || cam.WorldToViewportPoint(body.transform.position).x < .5f) return original;
            }
            // Split retains its original soft assets regardless of the last soft selection.
            var frames = active.mode == Mode.Anime ? active.animeFrames : SoftWorld ? active.paintedFrames : active.softFrames;
            if (frames.TryGetValue(original, out Sprite cached)) return cached;
            Sprite soft = FindFrame(original, active.mode);
            frames[original] = soft;
            return soft;
        }

        static Sprite FindFrame(Sprite original, Mode selected)
        {
            Texture2D source = original.texture;
            string sheet = source.name;
            if (!sheet.StartsWith("sun", StringComparison.Ordinal)) return original;
            string suffix = sheet.Split('-')[0] + "/" + sheet;
            string path = "Sprites/monsters/sunshore-soft/" + suffix;
            Texture2D tex = null;
            if (selected == Mode.Harmony || selected == Mode.Anime)
            {
                string candidate = (selected == Mode.Anime
                    ? "Sprites/monsters/sunshore-anime/"
                    : "Sprites/monsters/sunshore-painted/") + suffix;
                tex = SpriteSheet.TryLoad(candidate);
                if (tex && tex.width == source.width && tex.height == source.height)
                {
                    path = candidate;
                    if (original.rect.x == 0 && original.rect.yMax == source.height)
                        Debug.Log("[Sunshore] " + selected + " " + sheet);
                }
                else
                {
                    Debug.LogWarning("Missing or mismatched painted sheet: " + candidate);
                    tex = null;
                }
            }
            if (!tex) tex = SpriteSheet.TryLoad(path);
            if (tex == null || tex.width != source.width || tex.height != source.height)
            {
                Debug.LogWarning("Missing or mismatched soft sheet: " + path);
                return original;
            }
            Rect r = original.rect;
            int width = (int)r.width, height = (int)r.height;
            Vector2 pivot = new Vector2(original.pivot.x / width, original.pivot.y / height);
            var grid = SpriteSheet.Grid(path, width, height, original.pixelsPerUnit, pivot);
            return grid[(tex.height - (int)r.yMax) / height][(int)r.x / width];
        }

        static bool PlainKeys => !Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl)
            && !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift)
            && !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt);

        static bool SoftKeys => (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            && !Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl)
            && !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt);

        internal static bool Reserves(GameKey key) => active != null &&
            ((key == GameKey.DebugHudToggle && (PlainKeys || SoftKeys)) ||
             ((key == GameKey.TouchToggle || key == GameKey.SolidDebug) && PlainKeys));

        void Update()
        {
            if (checkFrame >= 0 && active == this)
            {
                ++checkFrame;
                if (checkFrame == 1 || checkFrame == 12) Select(Mode.Sharp);
                if (checkFrame == 4)
                {
                    Select(Mode.Harmony);
                    CheckPaintedSheets();
                }
                if (checkFrame == 6)
                {
                    Select(Mode.Anime);
                    CheckPaintedSheets();
                }
                if (checkFrame == 9)
                {
                    Select(Mode.Harmony);
                    CheckPaintedSheets();
                }
                if (checkFrame == 12) checkFrame = -1;
                return;
            }
            if (active != this || UiWindows.ChatTyping) return;
            if (SoftKeys && Input.GetKeyDown(KeyCode.F8)) Select(Mode.Harmony);
            if (!PlainKeys) return;
            if (Input.GetKeyDown(KeyCode.F7)) Select(Mode.Anime);
            if (Input.GetKeyDown(KeyCode.F8)) Select(Mode.Sharp);
            if (Input.GetKeyDown(KeyCode.F9)) Select(Mode.Split);
        }

        // Used only by the explicit offscreen preset check.
        void CheckPaintedSheets()
        {
            int count = 0;
            string expected = mode == Mode.Anime ? "/sunshore-anime/" : "/sunshore-painted/";
            foreach (string id in new[] { "sunCoralHopper", "sunHermitBouncer", "sunSandyPuffle",
                "sunCoconutBruiser", "sunMangoPuffer", "sunReefShaman", "sunTideJelly", "sunSuncrestColossus" })
            foreach (string suffix in new[] { "", "-idle", "-attack", "-idle-blink" })
            {
                if (suffix == "-idle-blink" && id != "sunSandyPuffle") continue;
                string path = "Sprites/monsters/sunshore/" + id + "/" + id + suffix;
                int size = suffix == "-attack" ? 512 : 384;
                var grid = SpriteSheet.Grid(path, size, size, GameConfig.FramePpu,
                    new Vector2(.5f, size == 512 ? .125f : 0f));
                if (grid == null) { Debug.LogError("Missing " + path); continue; }
                foreach (var row in grid)
                foreach (Sprite src in row)
                {
                    Sprite dst = Resolve(src, null);
                    if (dst.texture == src.texture || dst.rect != src.rect || dst.pivot != src.pivot ||
                        dst.texture != SpriteSheet.TryLoad(path.Replace("/sunshore/", expected)))
                        Debug.LogError("Unexpected " + mode + " frame " + path);
                    else count++;
                }
            }
            Debug.Log("[Sunshore] verified " + mode + " frames: " + count + "/400");
        }

        void Select(Mode next)
        {
            mode = next;
            Shader.SetGlobalFloat("_SunshoreAnimeRim", AnimeLight ? .34f : 0f);
            if (!SoftWorld)
            {
                scenery?.Restore();
                if (!LivingWorld) life?.Hide();
                foliage.Restore();
            }
            labelUntil = Time.unscaledTime + 1.6f;
            Debug.Log("[Sunshore] Visual preset " + mode + " (PNG)");
        }

        void OnDestroy()
        {
            scenery?.Dispose();
            foliage.Dispose();
            life?.Dispose();
            if (active == this)
            {
                Shader.SetGlobalFloat("_SunshoreAnimeRim", 0f);
                active = null;
            }
        }

        void OnGUI()
        {
            if (Hud.Hidden || active != this || Event.current.type != EventType.Repaint) return;
            float x = Screen.width * .5f, y = Screen.height * .81f;
            if (mode == Mode.Split)
            {
                Color old = GUI.color;
                GUI.color = new Color(1f, .95f, .8f, .65f);
                GUI.DrawTexture(new Rect(x - 1, 0, 2, Screen.height), Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Box(new Rect(x - 124, y, 114, 26), "F8   Original");
                GUI.Box(new Rect(x + 10, y, 114, 26), "Shift+F8 Soft");
            }
            else if (Time.unscaledTime < labelUntil)
                GUI.Box(new Rect(x - 84, y, 168, 26), mode == Mode.Sharp ? "F8   Original" : mode == Mode.Anime ? "F7   Anime RPG" : "Shift+F8 Soft");
        }
    }
}
