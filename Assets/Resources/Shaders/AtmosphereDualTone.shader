// Snow drift "Dual Tone" (review 13, section 4.2): one grayscale mask, two tones in one pass. A soft blue-grey BODY (mask^_BodyGamma) and bright snow RIDGES (smoothstep 0.55..0.95
// of the mask) composited over each other, alpha blend, no GrabPass, no extra quad. Vertex alpha = lifetime x day / night factor. _BodyAlpha / _RidgeAlpha / tints are set per frame.
Shader "ZenoniaProto/AtmosphereDualTone"
{
    Properties { _MainTex ("Mask", 2D) = "black" {} _MaskGain ("Mask gain", Float) = 1.5 _BodyGamma ("Body gamma", Float) = 0.7 _BodyAlpha ("Body alpha", Float) = 0.4 _RidgeAlpha ("Ridge alpha", Float) = 0.6
        _BodyTint ("Body tint", Color) = (0.55,0.64,0.75,1) _RidgeTint ("Ridge tint", Color) = (0.96,0.98,1,1) _DistAmp ("UV distortion", Float) = 0 _DistHz ("Distortion Hz", Float) = 0.4 }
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
            sampler2D _MainTex; float _MaskGain, _BodyGamma, _BodyAlpha, _RidgeAlpha, _DistAmp, _DistHz; fixed4 _BodyTint, _RidgeTint;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            half4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv + _DistAmp * float2(sin(i.uv.y * 9.0 + _Time.y * _DistHz * 6.2831853), cos(i.uv.x * 7.0 - _Time.y * _DistHz * 5.0));
                float raw = saturate((tex2D(_MainTex, uv).r - 0.015) / 0.985);
                float m = saturate(raw * _MaskGain);
                float body = pow(m, _BodyGamma), ridge = smoothstep(0.55, 0.95, m);
                float bodyA = body * _BodyAlpha, ridgeA = ridge * _RidgeAlpha;
                float a = ridgeA + bodyA * (1 - ridgeA);
                float3 rgb = (_RidgeTint.rgb * ridgeA + _BodyTint.rgb * bodyA * (1 - ridgeA)) / max(a, 0.0001);
                return half4(rgb, saturate(a * i.color.a));
            }
            ENDCG
        }
    }
}
