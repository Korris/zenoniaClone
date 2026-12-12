// Mask texture (red channel, black = nothing) drawn as plain alpha haze: ground wind wisps (spec "Alpha Haze", atlas E). Vertex colour = tint, alpha = intensity.
Shader "ZenoniaProto/AtmosphereHaze"
{
    Properties { _MainTex ("Mask", 2D) = "black" {} _Gain ("Mask gain", Float) = 1 _Gamma ("Mask gamma", Float) = 1 _DistAmp ("UV distortion", Float) = 0 _DistHz ("Distortion Hz", Float) = 0.4 }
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
            sampler2D _MainTex; float _Gain, _Gamma, _DistAmp, _DistHz;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            half4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float ph = _Time.y * _DistHz * 6.2831853;                              // light UV distortion so the streak is not a rigid picture
                uv += _DistAmp * float2(sin(uv.y * 9.0 + ph), cos(uv.x * 7.0 - ph * 0.8));
                float raw = saturate((tex2D(_MainTex, uv).r - 0.015) / 0.985);   // black-noise cut
                float m = pow(saturate(raw * _Gain), _Gamma);                    // gamma < 1 lifts the soft body of the wisp
                return half4(i.color.rgb, m * i.color.a);
            }
            ENDCG
        }
    }
}
