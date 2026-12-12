using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// PC test builds open fullscreen at the monitor's NATIVE resolution (10/12/2026, user: "sao bản nào build ra cũng mờ, chạy phải thêm tham số"):
    /// the Unity player remembers the last fullscreen size (1920 x 1080 from an old run), which a 3440 x 1440 screen then stretches = a blurry
    /// picture unless `-screen-width / -screen-height` were passed. At start, if the player is fullscreen at a size other than the display's native
    /// one and no size was given on the command line, it switches to the native size (borderless fullscreen). Windowed runs, batch / capture runs
    /// (fixed 1280 x 720 pictures), phones, WebGL and release builds are left alone.
    /// </summary>
    public static class NativeFullscreenResolution
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
#if UNITY_STANDALONE && !UNITY_EDITOR
            try
            {
                if (ReleaseBuild.IsRelease || Application.isBatchMode || Screen.fullScreenMode == FullScreenMode.Windowed) return;
                string[] args = Environment.GetCommandLineArgs();
                if (Array.IndexOf(args, "-screen-width") >= 0 || Array.IndexOf(args, "-screen-height") >= 0) return;
                int w = Display.main.systemWidth, h = Display.main.systemHeight;
                if (w <= 0 || h <= 0 || (Screen.width == w && Screen.height == h)) return;
                Debug.Log("[ZenoniaProto] fullscreen " + Screen.width + "x" + Screen.height + " -> native " + w + "x" + h);
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
            catch (Exception e) { Debug.LogWarning("[ZenoniaProto] native resolution switch failed: " + e.Message); }
#endif
        }
    }
}
