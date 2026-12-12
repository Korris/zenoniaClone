// Additive glow from a mask texture (red channel) with a mask gain: rgb = tint x saturate(mask x _Gain), added to the picture by alpha (vertex alpha = intensity).
// Used by sunshafts (atlas C, mask gain 1.5). Blend SrcAlpha One, no HDR boost (a shaft must read as light on the ground, not as bloom).
Shader "ZenoniaProto/AtmosphereAdd"
{
    Properties { _MainTex ("Mask", 2D) = "black" {} _Gain ("Mask gain", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Gain;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            half4 frag(v2f i) : SV_Target { float m = saturate(tex2D(_MainTex, i.uv).r * _Gain); return half4(i.color.rgb * m, i.color.a); }
            ENDCG
        }
    }
}
