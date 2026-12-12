// Heat haze under the Mechanic T3 jet nozzles (WingsJetFxRo3, 08/12/2026). Local hero on desktop only (sprite-rules RO3 rule 12: distortion off
// for other players, never on mobile). One named GrabPass per frame shared by every haze quad; a soft plume mask (same uv as JetFlameRo3)
// times scrolling value noise offsets the grabbed screen. _Strength per renderer (0 hides it).
Shader "ZenoniaProto/JetHeatRo3"
{
    Properties
    {
        _Strength ("Strength (screen uv)", Float) = 0.004
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off
        GrabPass { "_JetHeatGrabRo3" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _JetHeatGrabRo3;
            float _Strength, _Seed;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 grab : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.grab = ComputeGrabScreenPos(o.pos); return o;
            }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            half4 frag(v2f i) : SV_Target
            {
                float u = abs(i.uv.x * 2 - 1), v = saturate(i.uv.y);
                float m = (1 - smoothstep(0.3, 1.0, u)) * smoothstep(0.0, 0.15, v) * (1 - smoothstep(0.6, 1.0, v));
                float t = _Time.y * 7 + _Seed;
                float2 d = float2(vnoise(float2(i.uv.x * 6, v * 8 - t)), vnoise(float2(i.uv.x * 6 + 17, v * 8 - t * 1.3))) - 0.5;
                float2 uv = i.grab.xy / i.grab.w + d * _Strength * m;
                return half4(tex2D(_JetHeatGrabRo3, uv).rgb, m > 0.01 ? 1 : 0);
            }
            ENDCG
        }
    }
}
