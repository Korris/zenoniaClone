// Jet engine flame of the Mechanic T3 wings, RO3 look (WingsJetFxRo3, 08/12/2026): one quad per nozzle, no sprite frames.
// uv.x 0..1 across the plume, uv.y = distance from the nozzle mouth (0) to the tip (1); the quad starts a little above the mouth (negative v)
// so the mouth glow spills onto the painted engine bell. Shape, flicker and shock diamonds are procedural (value noise scrolling down the plume).
// Pass 1 ALPHA-BLENDS an opaque deep-blue body #1F6FE0 with a darker violet rim #3A22A8 and a lighter #3FA8FF heart near the mouth: it reads on
// yellow sand / snow / grass where an additive glow washes out (user 08/12: "lên map màu vàng không thấy"), and the dark rim cuts it from any ground.
// Pass 2 adds only a little HDR glow + the white-hot core (only the core passes the BloomLite threshold 1.25).
// Per renderer (MaterialPropertyBlock): _Power 0..1 (hover ~0.6, fly 1), _Seed (desync of the two engines), _Diamonds (0 hover .. 1 fly).
Shader "ZenoniaProto/JetFlameRo3"
{
    Properties
    {
        _BodyColor ("Deep body (alpha blend)", Color) = (0.122, 0.435, 0.878, 1)
        _FringeColor ("Dark rim", Color) = (0.227, 0.133, 0.659, 1)
        _MidColor ("Heart near the mouth", Color) = (0.247, 0.659, 1, 1)
        [HDR] _EmissionColor ("Glow (HDR)", Color) = (0.35, 0.95, 1.9, 1)
        _CoreWhite ("White-hot core", Float) = 1.25
        _Power ("Power", Range(0, 1)) = 1
        _Seed ("Seed", Float) = 0
        _Diamonds ("Shock diamonds", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off

        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _BodyColor, _FringeColor, _MidColor, _EmissionColor;
        float _CoreWhite, _Power, _Seed, _Diamonds;

        struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

        v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

        float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float vnoise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
        }

        // x: plume mask, y: core mask, z: inner (1 inside, 0 on the rim), w: mouth glow
        float4 shape(float2 uv)
        {
            float u = abs(uv.x * 2 - 1), v = uv.y;
            float t = _Time.y * (6 + 5 * _Power) + _Seed;
            float n = vnoise(float2(uv.x * 4 + _Seed, v * 5 - t)) * 0.65 + vnoise(float2(uv.x * 9, v * 11 - t * 1.7)) * 0.35;
            float vv = saturate(v);
            // plume: full width at the mouth, a slight swell, then a ragged taper to the tip
            float w = lerp(0.78, 0.06, pow(vv, 0.85)) * (1 + 0.18 * sin(vv * 3.1)) + (n - 0.5) * 0.35 * vv;
            float ws = max(w, 0.001); // smoothstep(0, 0, u) = 1 in HLSL: a vanished width must not fill the quad
            float plume = saturate(w * 20) * smoothstep(ws, ws * 0.45, u) * (1 - smoothstep(0.55, 1.0, vv + (n - 0.5) * 0.35)) * step(-0.001, v);
            // white-blue core: a short narrow cone with shock diamonds when flying
            float wc = 0.40 * saturate(1 - vv / (0.42 + 0.18 * _Power));
            float dia = 1 - _Diamonds * 0.55 * (0.5 + 0.5 * cos(vv * 24 - _Time.y * 3));
            float wcs = max(wc, 0.001);
            float core = saturate(wc * 40) * smoothstep(wcs, wcs * 0.25, u) * step(-0.001, v) * dia;
            float mouth = exp(-v * v * 260) * exp(-u * u * 1.6);
            float inner = smoothstep(ws * 0.72, ws * 0.28, u);
            return float4(plume, core, inner, mouth);
        }
        ENDCG

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBody
            half4 fragBody(v2f i) : SV_Target
            {
                float4 s = shape(i.uv);
                float3 c = lerp(_FringeColor.rgb, _BodyColor.rgb, s.z);                    // dark violet rim -> deep blue body
                c = lerp(c, _MidColor.rgb, smoothstep(0, 1, s.z * (1 - saturate(i.uv.y))) * 0.6); // lighter heart by the mouth
                c = lerp(c, float3(0.88, 0.97, 1), saturate(s.y * 1.3));                 // white-cyan core
                float a = saturate(s.x + s.y + s.w * 0.5) * saturate(_Power * 1.35);
                a *= 1 - (1 - s.z) * 0.13 * smoothstep(0.5, 1, saturate(i.uv.y)); // rim softer on the back half (no blade-hard edge, ChatGPT 08/12)
                return half4(c, a);
            }
            ENDCG
        }
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragGlow
            half4 fragGlow(v2f i) : SV_Target
            {
                float4 s = shape(i.uv);
                float3 g = _EmissionColor.rgb * (s.x * 0.22 + s.w * 0.7) + _CoreWhite * s.y * float3(0.85, 0.95, 1);
                return half4(g * _Power, 1);
            }
            ENDCG
        }
    }
}
