// Underwater sea-floor light (Lunar Reef Temple, 05/12/2026; ChatGPT design docs/reference/world-design/lunar-reef-temple/): one world-space quad over the painted
// ground, drawn just above it and under every unit / prop. Procedural caustic web (iterated sine "water caustic", no texture), two layers drifting slowly in
// different directions, broken up by a large soft noise so it does not read as a flat tiled filter. Blend = soft additive (One OneMinusSrcColor): it lifts the
// floor into moving light veins and never burns to white. Cheap: 4 iterations per layer, only the visible part of the quad is rasterised.
//   _Color    caustic tint (rgb) and strength (a)
//   _Scale    world units per caustic cell
//   _Speed    animation speed
//   _Drift    xy = layer drift direction / speed (world units per second)
//   _Sharp    exponent of the light veins (higher = thinner lines)
//   _Patch    0..1 how much a low-frequency noise breaks the web into patches
//   _Boost    world-space circle (xy centre, z radius, w strength) brighter caustics (boss court)
Shader "ZenoniaProto/UnderwaterCaustics"
{
    Properties
    {
        _Color ("Caustic tint (a = strength)", Color) = (0.62, 0.96, 0.95, 0.22)
        _Scale ("World units per cell", Float) = 40
        _Speed ("Speed", Float) = 0.25
        _Drift ("Drift (xy, zw)", Vector) = (3, 1.5, -2, 2.5)
        _Sharp ("Vein sharpness", Float) = 6
        _Patch ("Patch break-up", Range(0, 1)) = 0.55
        _Boost ("Boost circle (x, y, r, k)", Vector) = (0, 0, 0, 0)
        _Fade ("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcColor
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Scale, _Speed, _Sharp, _Patch, _Fade;
            float4 _Drift, _Boost;

            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            // Tileable water caustic (iterated sine warp): bright thin veins where the warped coordinates converge.
            float caustic(float2 uv, float t)
            {
                float2 p = fmod(uv * 6.2831853, 6.2831853) - 250.0;
                float2 i = p;
                float c = 1.0;
                const float inten = 0.005;
                [unroll] for (int n = 0; n < 4; n++)
                {
                    float tt = t * (1.0 - (3.5 / float(n + 1)));
                    i = p + float2(cos(tt - i.x) + sin(tt + i.y), sin(tt - i.y) + cos(tt + i.x));
                    c += 1.0 / length(float2(p.x / (sin(i.x + tt) / inten), p.y / (cos(i.y + tt) / inten)));
                }
                c /= 4.0;
                c = 1.17 - pow(c, 1.4);
                return saturate(pow(abs(c), _Sharp));
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 w = i.world;
                float a = caustic((w + _Drift.xy * _Time.y) / _Scale, t);
                float b = caustic((w + _Drift.zw * _Time.y) / (_Scale * 1.37) + 0.37, t * 0.83 + 1.7);
                float c = max(a, b * 0.8);
                float patch = vnoise(w / (_Scale * 5.0) + _Time.y * 0.02);
                c *= lerp(1.0, smoothstep(0.25, 0.75, patch) * 1.4, _Patch);
                float k = 1.0;
                if (_Boost.z > 0.0) k += _Boost.w * (1.0 - smoothstep(_Boost.z * 0.7, _Boost.z, distance(w, _Boost.xy)));
                float s = c * _Color.a * k * _Fade;
                return fixed4(_Color.rgb * s, 1);
            }
            ENDCG
        }
    }
}
