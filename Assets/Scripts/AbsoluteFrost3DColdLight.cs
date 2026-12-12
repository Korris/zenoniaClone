using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The "dynamic cold point light" of Absolute Frost 3D (design F) for a game whose sprites are unlit: the ground part is the light pool in the
    /// ground decal shader (AbsoluteFrost3DGround _Light); this lights the MONSTERS: every monster in range gets a copy of its own current sprite
    /// drawn additively in cyan #65DFFF just over its body (same frame, flip, order + 1), strength by distance to the light (soft falloff) x the
    /// design's pulses (12 % on hit 1 for 100 ms, 32 % on hit 2 for 90 ms, then 18 % while frozen, fading 120 ms). Its own texture keeps the
    /// details: no flat cyan wash. In a dark 2.5D dungeon (DungeonLights) a real light burst is added too, which also lights the ground and heroes.
    /// Crowd LOD: none for strangers, half for allies (no real light: rule "1 dynamic light per skill" = only the local player's cast).
    /// </summary>
    public sealed class AbsoluteFrost3DColdLight : MonoBehaviour
    {
        static readonly Color Cyan = new Color(0.396f, 0.875f, 1f);
        static Material additive;
        static bool tried;

        SpriteRenderer body, glow;
        ClericLightFx host;
        float t1, t2, freezeEnd, gain;

        static Material Additive
        {
            get
            {
                if (tried) return additive;
                tried = true;
                Shader s = Resources.Load<Shader>("Shaders/SpriteAdditive");
                if (s != null && s.isSupported) { additive = new Material(s) { name = "AF3D_ColdLight" }; additive.SetFloat("_Intensity", 1f); }
                return additive;
            }
        }

        /// <summary>Lights every monster within `r` of `centre` for the whole skill (t1 / t2 = hit times, freeze ends at t2 + freezeMs).</summary>
        public static void LightMonsters(ClericLightFx host, Vector2 centre, float r, float t1, float t2, float freezeMs)
        {
            if (host.Lod == FxTier.Far || Additive == null) return;
            float gain = host.Lod == FxTier.Own ? 1f : 0.5f;
            int n = 0;
            foreach (Monster m in Monster.All)
            {
                if (m == null || m.IsDying) continue;
                float d = (m.Feet - centre).magnitude;
                if (d > r * 1.15f || n++ >= 12) continue;
                Transform b = m.transform.Find("Body");
                SpriteRenderer sr = b != null ? b.GetComponent<SpriteRenderer>() : null;
                if (sr == null) continue;
                var go = new GameObject("AF3D_ColdLit");
                go.transform.SetParent(b, false);
                var c = go.AddComponent<AbsoluteFrost3DColdLight>();
                c.body = sr; c.host = host; c.t1 = t1; c.t2 = t2; c.freezeEnd = t2 + freezeMs;
                float fall = 1f - Mathf.Clamp01(d / (r * 1.15f));
                c.gain = gain * (0.55f + 0.45f * fall * fall);                 // nearer the light = brighter
                c.glow = go.AddComponent<SpriteRenderer>();
                c.glow.sharedMaterial = Additive;
                c.glow.enabled = false;
            }
            if (host.Own && DungeonLights.On)
            {
                host.At(t1, f => DungeonLights.Flash(centre, Cyan, r * 1.25f, 0.8f, 220f));
                host.At(t2, f => DungeonLights.Flash(centre, Cyan, r * 1.25f, 2.2f, 420f));
            }
        }

        void LateUpdate()
        {
            if (host == null || body == null) { Destroy(gameObject); return; }
            float age = host.AgeMs, k;
            if (age < t1) k = 0f;
            else if (age < t1 + 100f) k = 0.12f * (1f - (age - t1) / 100f) + 0.04f;
            else if (age < t2) k = 0.04f;
            else if (age < t2 + 90f) k = Mathf.Lerp(0.22f, 0.18f, (age - t2) / 90f);   // review r2: 32 -> 22 %
            else if (age < freezeEnd) k = 0.18f;
            else if (age < freezeEnd + 120f) k = 0.18f * (1f - (age - freezeEnd) / 120f);
            else { Destroy(gameObject); return; }
            bool on = k > 0.001f && body.enabled && body.sprite != null && FeelConfig.FxOn;
            glow.enabled = on;
            if (!on) return;
            glow.sprite = body.sprite;
            glow.flipX = body.flipX; glow.flipY = body.flipY;
            glow.sortingLayerID = body.sortingLayerID;
            glow.sortingOrder = body.sortingOrder + 1;
            glow.color = new Color(Cyan.r, Cyan.g, Cyan.b, k * gain * 2.2f * body.color.a); // additive: x2.2 so 32 % reads as a clear cyan light
        }
    }
}
