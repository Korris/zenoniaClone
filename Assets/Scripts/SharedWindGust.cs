using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The one wind gust every swaying plant reads (global shader value _SunshoreGust, 0..1, blowing east): a gust every 7-12 s, 1 s up, 1.5 s hold,
    /// 2 s down (Sunshore living map spec layer 15; Sweet Citadel living world plan 2.3: shared 7-12 s gust). Ticked by the map's ambience (one per map).
    /// </summary>
    public static class SharedWindGust
    {
        static float gust, timer = 8f, age = -1f;
        static readonly int GustId = Shader.PropertyToID("_SunshoreGust");

        /// <summary>Current gust strength 0..1 (steam and candies lean with it too).</summary>
        public static float Value { get { return gust; } }

        public static void Tick(float dt)
        {
            if (age < 0f)
            {
                timer -= dt;
                if (timer <= 0f) { age = 0f; timer = Random.Range(7f, 12f); }
            }
            else
            {
                age += dt;
                gust = age < 1f ? Mathf.SmoothStep(0f, 1f, age) : age < 2.5f ? 1f : Mathf.SmoothStep(1f, 0f, (age - 2.5f) / 2f);
                if (age > 4.5f) { age = -1f; gust = 0f; }
            }
            Shader.SetGlobalFloat(GustId, gust);
        }
    }
}
