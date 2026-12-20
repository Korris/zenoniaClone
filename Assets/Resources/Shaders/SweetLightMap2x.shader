// Sweet Citadel 2 world light map (V6.5, 16/12/2026): a low-res RGB texture over the whole map, drawn once on the ground layer with a 2x multiply
// (result = ground x 2 x texel): 0.5 = unchanged, below darkens (shade zones), above lightens (sun / accent zones). Per-map: only map 2 creates it.
Shader "Hidden/ZenoniaProto/SweetLightMap2x"
{
    Properties { _MainTex ("Light map", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        Blend DstColor SrcColor
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            half4 frag(v2f i) : SV_Target { return half4(tex2D(_MainTex, i.uv).rgb, 1); }
            ENDCG
        }
    }
}
