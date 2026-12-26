// BM01 Arcane Cleave "cách 3" particles (L04 celestial stars, L05 soft glow, L06 dust): ChatGPT-painted sprite on pure black, brightness =
// coverage, painted colour x vertex colour (alpha fades it), same blend as ArcaneCleaveMeshSlash (added light + a little body on sand).
Shader "Zenonia/ArcaneCleaveMeshParticle"
{
    Properties
    {
        _MainTex ("Particle (black bg)", 2D) = "black" {}
        _Boost ("Brightness", Range(0, 3)) = 1.2
        _AlphaBlend ("Alpha blend (0 add, 1 alpha)", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Boost, _AlphaBlend;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb * i.color.rgb * i.color.a * _Boost;
                float a = saturate(max(max(c.r, c.g), c.b));
                return fixed4(c, a * _AlphaBlend);
            }
            ENDCG
        }
    }
}
