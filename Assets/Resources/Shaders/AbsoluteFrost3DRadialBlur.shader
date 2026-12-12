// Absolute Frost 3D eruption radial blur (AbsoluteFrost3DRadialBlur, Built-in OnRenderImage on the main camera for ~100 ms of the local
// player's own cast; design G: 6 samples toward the skill centre on screen, strength 0.035 -> 0.018 -> 0, masked to ~2.8 H round the centre
// so the rest of the screen stays sharp). UI is drawn by its own canvas after the camera: damage numbers / HUD are not blurred.
Shader "Hidden/ZenoniaProto/AbsoluteFrost3DRadialBlur"
{
    Properties { _MainTex ("Frame", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Centre;   // x, y uv of the centre, z = strength, w = mask radius (in screen heights)
            float _Aspect;

            half4 frag(v2f_img i) : SV_Target
            {
                float2 d = i.uv - _Centre.xy;
                float dist = length(float2(d.x * _Aspect, d.y));
                float mask = 1.0 - smoothstep(_Centre.w * 0.6, _Centre.w, dist);
                float2 step = d * _Centre.z * mask / 5.0;
                half4 c = 0;
                [unroll] for (int k = 0; k < 6; k++) c += tex2D(_MainTex, i.uv - step * k);
                return c / 6.0;
            }
            ENDCG
        }
    }
}
