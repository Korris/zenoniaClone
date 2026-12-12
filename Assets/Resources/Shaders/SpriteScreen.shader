// Headroom-limited emissive for sprites (Built-in pipeline, Aurelith spec 8.2): result = dst + src * (1 - dst), i.e. base + headroom * emission. Where the painting is
// already bright the light adds less, so frames and mullions stay readable. src is NOT clamped to 1: the day / night grade pass leaves HDR (> ~1) pixels ungraded,
// so a window must peak a little over 1 to stay warm instead of being tinted blue by the night multiply.
// _Mode 0 = headroom (screen-like) emission, blend OneMinusDstColor One; _Mode 1 = lit glass: colour over the base by mask x alpha (the painted glass is replaced by warm light,
// frames stay because the mask excludes them), blend SrcAlpha OneMinusSrcAlpha. Both set by MapCityLights.
// Texture R = mask (the painted-window atlas is grey); _Intensity is the spec "gain".
Shader "ZenoniaProto/SpriteScreen"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Intensity ("Intensity", Float) = 1.0
        _Gamma ("Mask gamma", Float) = 1
        _Mode ("Mode 0 screen / 1 lit", Float) = 0
        [HideInInspector] _SrcBlend ("Src", Float) = 4
        [HideInInspector] _DstBlend ("Dst", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend [_SrcBlend] [_DstBlend]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float _Intensity, _Mode, _Gamma;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half m = pow(saturate(tex2D(_MainTex, i.uv).r), _Gamma);
                if (_Mode > 0.5) return half4(min(i.color.rgb * _Intensity, 2.5), saturate(m * i.color.a));
                half3 e = min(i.color.rgb * (m * i.color.a * _Intensity), 2.0);
                return half4(e, 1);
            }
            ENDCG
        }
    }
}
