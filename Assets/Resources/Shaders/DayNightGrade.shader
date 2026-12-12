// Day / night screen grade (DayNightCycle, OnRenderImage after bloom, before the UGUI / IMGUI HUD which therefore stays clean).
// 1) grade: saturation, colour multiplier x brightness, a small cool lift so the night never crushes to black;
// 2) small lights: up to 8 soft round pools (local hero, portals) bring back the ungraded colour, slightly warm;
// 3) glow keep: HDR pixels (additive FX, bloom cores, portal light) and, on lava maps, warm bright pixels skip most of the grade.
Shader "ZenoniaProto/DayNightGrade"
{
    Properties
    {
        _MainTex ("Frame", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Tint;          // rgb multiplier (already x brightness)
            float4 _Lift;          // rgb added in the darks (night readability)
            float _Saturation;
            float _LightAmount;    // 0 by day, 1 at night: how much the light pools show
            float _WarmKeep;       // lava maps: share of the grade warm bright pixels skip
            float _Aspect;
            float4 _Lights[8];     // xy = viewport position, z = radius (viewport height units), w = strength
            int _LightCount;
            float4 _LightColor;    // tint of the pools (warm white)

            half4 frag(v2f_img i) : SV_Target
            {
                half4 src = tex2D(_MainTex, i.uv);
                float3 c = src.rgb;
                float lum = dot(c, float3(0.299, 0.587, 0.114));
                float3 g = lerp(lum.xxx, c, _Saturation) * _Tint.rgb;
                g += _Lift.rgb * (1.0 - saturate(lum * 1.6));

                // soft round light pools: the ungraded picture comes back inside, warm and a touch brighter than the grade
                float pool = 0.0;
                for (int k = 0; k < _LightCount; k++)
                {
                    float4 L = _Lights[k];
                    float2 d = (i.uv - L.xy) * float2(_Aspect, 1.0);
                    float r = max(L.z, 1e-4);
                    float f = 1.0 - smoothstep(0.0, r, length(d));   // Player Light V1.1: no flat core, softer fall-off
                    pool = max(pool, f * f * L.w);
                }
                g = lerp(g, c * _LightColor.rgb, saturate(pool * _LightAmount));

                // glow keep: HDR highlights everywhere, warm bright pixels on lava maps
                float peak = max(c.r, max(c.g, c.b));
                float hdr = smoothstep(0.98, 1.35, peak);
                // lava = red-orange (red well above green); yellow sand / sandstone (red ~ green) must NOT count, or a lava map never gets dark
                float warm = saturate((c.r - c.g - 0.25) * 4.0) * smoothstep(0.6, 0.9, c.r) * _WarmKeep;
                g = lerp(g, c, saturate(max(hdr, warm)));
                return half4(g, src.a);
            }
            ENDCG
        }
    }
}
