// Snowflake with a very soft blue-grey rim (review 13): the flake texture carries R = white core mask, G = soft rim ring (baked offline, no extra samples).
// Output (alpha blend): core colour = vertex rgb x core mask, rim colour = _RimTint x ring x _RimAlpha x _RimMul (night x0.15). The rim lets a white flake read on white snow
// without a black outline and without a per-flake shadow. Vertex alpha = flake alpha.
Shader "ZenoniaProto/AtmosphereFlake"
{
    Properties { _MainTex ("Flake (R core, G rim)", 2D) = "black" {} _Gain ("Gain", Float) = 1 _Gamma ("Gamma", Float) = 1 _RimTint ("Rim tint", Color) = (0.51,0.6,0.71,1) _RimAlpha ("Rim alpha", Float) = 0.25 _RimMul ("Rim multiplier", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Gain, _Gamma, _RimAlpha, _RimMul; fixed4 _RimTint;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            half4 frag(v2f i) : SV_Target
            {
                float3 t = tex2D(_MainTex, i.uv).rgb;
                float core = pow(saturate(saturate((t.r - 0.015) / 0.985) * _Gain), _Gamma);
                float coreA = core * i.color.a;
                float rimA = saturate(t.g * _Gain) * _RimAlpha * _RimMul * i.color.a;
                float a = coreA + rimA * (1 - coreA);
                float3 rgb = (i.color.rgb * coreA + _RimTint.rgb * rimA * (1 - coreA)) / max(a, 0.0001);
                return half4(rgb, saturate(a));
            }
            ENDCG
        }
    }
}
