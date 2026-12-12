// Unlit sprite shader (Built-in pipeline) that lerps the sprite colour to a flat flash colour, keeping its silhouette.
// Drive _FlashAmount per renderer through a MaterialPropertyBlock (see FeelMaterials.SetFlash).
Shader "ZenoniaProto/SpriteFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlashColor ("Flash Colour", Color) = (1,1,1,1)
        _FlashAmount ("Flash Amount", Range(0,1)) = 0
        _HarmParams ("Harmony sat, contrast, tint", Vector) = (1,1,0,0)
        _HarmTint ("Harmony tint", Color) = (1,1,1,1)
        _HarmSel ("Harmony hue band", Vector) = (0,0,0,0)
        _HarmSel2 ("Harmony band saturation threshold", Vector) = (0,0,0,0)
        [PerRendererData] _LocalLight ("Local light colour, strength", Vector) = (0,0,0,0)
        _HarmLocal ("Harmony local light response", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "HarmonyGrade.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _FlashColor;
            float _FlashAmount;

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

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                c.rgb = HarmonyGrade(c.rgb);
                c.rgb *= c.a;                                   // premultiplied alpha (matches Blend One OneMinusSrcAlpha)
                c.rgb = lerp(c.rgb, _FlashColor.rgb * c.a, _FlashAmount);
                return c;
            }
            ENDCG
        }
    }
}
