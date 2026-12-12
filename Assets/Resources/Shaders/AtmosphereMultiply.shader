// Multiply shadow (spec section 6, atlas D / F): a mask texture (red channel, black = no shadow) darkens the picture under it by the transmitted
// colour. Vertex colour rgb = shadow tint (the colour the ground is multiplied by at full strength), alpha = strength. Mask 0 outputs WHITE (x1),
// so the black background of the atlas never changes the map. Blend DstColor Zero.
Shader "ZenoniaProto/AtmosphereMultiply"
{
    Properties { _MainTex ("Mask", 2D) = "black" {} _Gain ("Mask gain", Float) = 1 _Gamma ("Mask gamma", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off
        Blend DstColor Zero
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Gain, _Gamma;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            half4 frag(v2f i) : SV_Target
            {
                float mask = pow(saturate(tex2D(_MainTex, i.uv).r * _Gain), _Gamma);
                float strength = saturate(mask * i.color.a);
                return half4(lerp(float3(1, 1, 1), i.color.rgb, strength), 1);
            }
            ENDCG
        }
    }
}
