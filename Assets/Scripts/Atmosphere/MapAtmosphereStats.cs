using System.Diagnostics;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Dev-only performance logger for atmosphere acceptance (`--atm-stats`, never in a release build). Atmosphere components wrap their per-frame work in
    /// Start() / Stop(): CPU ms and managed bytes allocated (GC.GetAllocatedBytesForCurrentThread) are summed. Every 5 s the logger prints averages per frame:
    /// atmosphere CPU ms, atmosphere alloc B, whole-frame ms (unscaled delta), GPU / CPU frame time from FrameTimingManager when the player supports it,
    /// live atmosphere objects and Material count (leak check), managed heap. `--atm-hop idA,idB` swaps maps (MapTransfer.Instant) every `--atm-hop-every` s (default 6).
    /// </summary>
    public sealed class MapAtmosphereStats : MonoBehaviour
    {
        public static bool On;
        static long ticks, bytes; static int frames;
        public struct Mark { public long T, B; }

        public static Mark Start() { var m = new Mark(); if (On) { m.T = Stopwatch.GetTimestamp(); m.B = System.GC.GetAllocatedBytesForCurrentThread(); } return m; }
        public static void Stop(Mark m) { if (On) { ticks += Stopwatch.GetTimestamp() - m.T; bytes += System.GC.GetAllocatedBytesForCurrentThread() - m.B; } }

        public static void Ensure()
        {
            if (ReleaseBuild.IsRelease || FindFirstObjectByType<MapAtmosphereStats>() != null) return;
            string[] a = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(a, "--atm-stats") < 0) return;
            On = true;
            var go = new GameObject("AtmStats"); DontDestroyOnLoad(go);
            var s = go.AddComponent<MapAtmosphereStats>();
            int i = System.Array.IndexOf(a, "--atm-hop"); if (i >= 0 && i + 1 < a.Length) s.hop = a[i + 1].Split(',');
            i = System.Array.IndexOf(a, "--atm-hop-every"); float e; if (i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out e)) s.hopEvery = e;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; // unlocked: frame time then shows real cost
        }

        readonly System.Collections.Generic.List<float> dts = new System.Collections.Generic.List<float>(4096);
        string[] hop; float hopEvery = 6f, nextLog = 5f, nextHop = 8f, sumDt; int hopIx, n; readonly FrameTiming[] ft = new FrameTiming[1];

        void Update()
        {
            frames++; n++; sumDt += Time.unscaledDeltaTime; dts.Add(Time.unscaledDeltaTime);
            float t = Time.realtimeSinceStartup;
            if (hop != null && hop.Length > 0 && t >= nextHop && !MapTransfer.Busy)
            {
                nextHop = t + hopEvery;
                string id = hop[hopIx++ % hop.Length];
                UnityEngine.Debug.Log("[atm-stats] hop -> " + id);
                MapTransfer.Instant(id);
            }
            if (t < nextLog) return;
            nextLog = t + 5f;
            FrameTimingManager.CaptureFrameTimings();
            uint got = FrameTimingManager.GetLatestTimings(1, ft);
            string gpu = got > 0 ? "gpu " + ft[0].gpuFrameTime.ToString("0.00") + " ms cpu " + ft[0].cpuFrameTime.ToString("0.00") + " ms" : "gpu n/a";
            UnityEngine.Debug.Log("[atm-stats] t=" + t.ToString("0") + " map=" + (MapRegistry.Current != null ? MapRegistry.Current.Id : "-") + " frame " + (1000f * sumDt / n).ToString("0.00")
                + " ms (" + (n / Mathf.Max(0.001f, sumDt)).ToString("0") + " fps) | atmosphere CPU " + (ticks * 1000.0 / Stopwatch.Frequency / Mathf.Max(1, frames)).ToString("0.000")
                + " ms/frame, alloc " + (bytes / (float)Mathf.Max(1, frames)).ToString("0.0") + " B/frame | " + gpu
                + " | layers " + FindObjectsByType<MapAtmosphereLayer>(FindObjectsSortMode.None).Length + ", materials " + Resources.FindObjectsOfTypeAll<Material>().Length
                + ", renderers " + FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length + ", heap " + (UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() >> 10) + " KB");
            dts.Sort(); if (dts.Count > 20) UnityEngine.Debug.Log("[atm-stats] frame p50 " + (1000f * dts[dts.Count / 2]).ToString("0.00") + " p95 " + (1000f * dts[(int)(dts.Count * 0.95f)]).ToString("0.00") + " p99 " + (1000f * dts[(int)(dts.Count * 0.99f)]).ToString("0.00") + " ms (" + dts.Count + " frames)"); dts.Clear();
            ticks = 0; bytes = 0; frames = 0; sumDt = 0f; n = 0;
        }
    }
}
