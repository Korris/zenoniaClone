// Character & Monster Visual Harmony (Frost Hollow cohesion review; Environment Harmony V2, ChatGPT 12/12): a unit's own art graded to its biome at run time.
//  - saturation / contrast multipliers (profile values already include the biome's);
//  - environment tint (colour mixed in at `_HarmParams.z`, luminance preserving), weighted by luminance band (deep shadow x1.15 ... highlight x0.60) and by material
//    (`_HarmSel2.z` = layer material multiplier: hair x0.80, cloth x1.00, metal x1.20, wings x1.10 ...; `_HarmSel2.w` = skin multiplier, applied where a skin-hue test passes);
//    caps: 30 % soft / 38 % hard on materials, 18 % on skin;
//  - highlight luminance multiplier and a colour-selective saturation for one hue band (ice wolf cyan / blue: soft hue + soft saturation threshold, no mask texture).
// Neutral by default (sat 1, con 1, tint 0, hi 1, cyan 1), so maps without a `harmony` profile draw exactly as before. Values come from per-profile materials (EntityHarmony.cs).
float4 _HarmParams;   // x saturation, y contrast (pivot 0.5 in gamma space), z environment tint strength 0..1, w highlight luminance multiplier (0 = unset = 1)
fixed4 _HarmTint;
float4 _HarmSel;      // x saturation multiplier inside the hue band (0 = unset = 1), y hue low, z hue high (both 0..1), w hue feather (0..1)
float4 _LocalLight;   // per renderer (MapEntityShade): rgb = colour of the nearby glowing source, w = strength 0..0.15 (0 = none)
float4 _HarmLocal;    // x = material response (skin 0.45, hair 0.80, cloth 0.90, weapon 1.20, wing 1.10), y = skin response used where the skin-hue test passes (0 = none), z = 1: whole layer is skin
float4 _HarmSel2;     // x band saturation threshold low, y high (soft), z material tint multiplier (0 = 1), w skin tint multiplier (0 = no skin detection)

float3 HarmonyGrade(float3 rgb)   // rgb straight (not premultiplied), in the shader's output colour space
{
    float hi = _HarmParams.w > 0 ? _HarmParams.w : 1;
    float cy = _HarmSel.x > 0 ? _HarmSel.x : 1;
    if (_HarmParams.x == 1 && _HarmParams.y == 1 && _HarmParams.z == 0 && hi == 1 && cy == 1 && _LocalLight.w <= 0) return rgb;
#if !defined(UNITY_COLORSPACE_GAMMA)
    rgb = LinearToGammaSpace(rgb);
#endif
    float l = dot(rgb, float3(0.299, 0.587, 0.114));
    float mx = max(rgb.r, max(rgb.g, rgb.b)), mn = min(rgb.r, min(rgb.g, rgb.b)), d = mx - mn;
    float s0 = d / (mx + 1e-5), h = 0;
    if (d > 1e-5) h = (mx == rgb.r ? fmod((rgb.g - rgb.b) / d + 6, 6) : (mx == rgb.g ? (rgb.b - rgb.r) / d + 2 : (rgb.r - rgb.g) / d + 4)) / 6.0;
    float sat = _HarmParams.x;
    if (cy != 1)
    {
        float band = smoothstep(_HarmSel.y - _HarmSel.w, _HarmSel.y, h) * (1 - smoothstep(_HarmSel.z, _HarmSel.z + _HarmSel.w, h));
        sat *= lerp(1, cy, band * smoothstep(_HarmSel2.x, _HarmSel2.y, s0));
    }
    float skinW0 = 0;   // skin-hue test, shared by the tint and the local light
    if (_HarmSel2.w > 0 || _HarmLocal.y > 0) skinW0 = smoothstep(0.035, 0.050, h) * (1 - smoothstep(0.080, 0.095, h)) * smoothstep(0.18, 0.26, s0) * (1 - smoothstep(0.46, 0.56, s0)) * smoothstep(0.52, 0.64, l);
    float3 g = lerp(float3(l, l, l), rgb, sat);
    g = (g - 0.5) * _HarmParams.y + 0.5;
    g *= lerp(1, hi, smoothstep(0.55, 0.9, l));    // highlights only
    if (_HarmParams.z > 0)
    {
        // luminance band weight (original luminance): deep shadow 1.15, dark mid 1.00, light mid 0.85, highlight 0.60
        float bw = lerp(1.15, 1.00, smoothstep(0.12, 0.30, l));
        bw = lerp(bw, 0.85, smoothstep(0.42, 0.58, l));
        bw = lerp(bw, 0.60, smoothstep(0.72, 0.88, l));
        float tm = _HarmSel2.z > 0 ? _HarmSel2.z : 1;
        float skin = 0;
        if (_HarmSel2.w > 0)   // skin hue test (warm peach, mid saturation, not dark): the skin multiplier and the 18 % cap apply there
            skin = skinW0;
        tm *= lerp(1, _HarmSel2.w, skin);
        float t = _HarmParams.z * tm * bw;
        t = lerp(t, min(t, 0.18), skin);                         // skin cap 18 %
        t = t < 0.30 ? t : 0.30 + (t - 0.30) * 0.3;              // soft cap 30 %
        t = min(t, 0.38);                                        // hard cap 38 %
        float3 tc = _HarmTint.rgb;
#if !defined(UNITY_COLORSPACE_GAMMA)
        tc = LinearToGammaSpace(tc);
#endif
        float gl = dot(g, float3(0.299, 0.587, 0.114));
        float3 target = saturate(tc * (gl / max(dot(tc, float3(0.299, 0.587, 0.114)), 0.05)));   // the tint colour at the pixel's own brightness
        g = lerp(g, target, t);
    }
    if (_LocalLight.w > 0)
    {
        // Entity Local Light V1.1 (Harmony R3.1): the source colour at the pixel's own brightness mixed in, plus a small lift (<= +5 %); skin takes less (cap 7 %)
        float resp = _HarmLocal.x > 0 ? _HarmLocal.x : 1;
        float skinK = _HarmLocal.z > 0.5 ? 1 : skinW0;
        float rr = lerp(resp, _HarmLocal.y > 0 ? _HarmLocal.y : resp, skinW0);
        float w = min(_LocalLight.w * lerp(rr, rr, 0), 0.15);
        w = min(w, lerp(0.15, _HarmLocal.w > 0 ? _HarmLocal.w : 0.07, skinK));
        float yy = max(dot(g, float3(0.299, 0.587, 0.114)), 0.001);
        float3 lc = _LocalLight.rgb; float ly = max(dot(lc, float3(0.299, 0.587, 0.114)), 0.001);
        float3 tgt = saturate(lc * (yy / ly));                                       // the source colour at the pixel's own brightness ...
        tgt = saturate(tgt + (yy - dot(tgt, float3(0.299, 0.587, 0.114))));           // ... gamut: what clipping took off is added back, so bright pixels keep their luminance
        g = lerp(g, tgt, w);
        g *= 1.0 + min(_LocalLight.w * 0.33, 0.05);
    }
    g = saturate(g);
#if !defined(UNITY_COLORSPACE_GAMMA)
    g = GammaToLinearSpace(g);
#endif
    return g;
}
