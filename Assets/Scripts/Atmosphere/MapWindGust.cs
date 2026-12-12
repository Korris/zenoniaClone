using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared wind gust (spec 4.1, WorldWindController): every 10-18 s a gust of 3-5 s (fade in ~1 s, out ~2 s) lifts <see cref="Gust"/> 0..1. Canopy sway reads it
    /// through the global shader float _AtmGust (x1.7 amplitude), air layers read it for speed (gustSpeed) and for gust-only sprites.
    /// </summary>
    public sealed class MapWindGust : MonoBehaviour
    {
        public static float Gust { get; private set; }
        static readonly int SwayId = Shader.PropertyToID("_AtmSway");
        static readonly int GustId = Shader.PropertyToID("_AtmGust");
        bool forced;
        float next, until, fadeIn = 1f, fadeOut = 2f, start;

        void OnEnable() { Gust = 0f; next = Time.time + Random.Range(IntervalMin * 0.4f, IntervalMin); until = 0f; Shader.SetGlobalFloat(GustId, 0f); }
        void OnDestroy() { Gust = 0f; Shader.SetGlobalFloat(GustId, 0f); }

        public static float NightGust = 1f, ContactNight = 1f;
        public static float IntervalMin = 10f, IntervalMax = 18f, DurMin = 4f, DurMax = 5f;

        void Update()
        {
            var mark = MapAtmosphereStats.Start();
            Tick();
            MapAtmosphereStats.Stop(mark);
        }

        void Tick()
        {
            Shader.SetGlobalFloat(SwayId, AtmosphereQuality.SwayOn ? 1f : 0f); // quality Low: canopy sway off
            float nightF = MapAtmosphere.Night;
            MapAtmosphere.ContactAlphaNow = MapAtmosphere.ContactAlphaMul * Mathf.Lerp(1f, ContactNight, nightF);   // contact shadow x0.85 at night (desert)
            MapAtmosphereDebug.TickHideMonsters();
            float t = Time.time;
            if (MapAtmosphereDebug.ForceGust && !forced && t >= MapAtmosphereDebug.At) { forced = true; next = t; until = 0f; }
            if (t >= next && until <= t)
            {
                start = t; fadeIn = Random.Range(0.8f, 1.2f); fadeOut = Random.Range(1.5f, 2.5f);
                until = t + Random.Range(DurMin, DurMax); next = until + fadeOut + Random.Range(IntervalMin, IntervalMax) / Mathf.Lerp(1f, Mathf.Max(0.1f, NightGust), nightF);
            }
            float g = 0f;
            if (t >= start && t < until + fadeOut) g = Mathf.Min(Mathf.Clamp01((t - start) / fadeIn), Mathf.Clamp01((until + fadeOut - t) / fadeOut));
            Gust = Mathf.SmoothStep(0f, 1f, g) * (start > 0f ? 1f : 0f);
            Shader.SetGlobalFloat(GustId, Gust);
        }
    }
}
