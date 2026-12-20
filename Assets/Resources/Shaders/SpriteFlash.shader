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
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnitGrade.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _FlashColor;
            float _FlashAmount;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float bounce : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                o.bounce = UnitGradeBounceWeight(v.vertex); // map colour harmony (UnitGrade.cginc; off = 0 on every map but Sunshore)
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                c.rgb = UnitGradeApply(c.rgb, i.bounce);
                c.rgb = BeachRim(c.rgb, _MainTex, i.uv);
                c.rgb *= c.a;                                   // premultiplied alpha (matches Blend One OneMinusSrcAlpha)
                c.rgb = lerp(c.rgb, _FlashColor.rgb * c.a, _FlashAmount);
                return c;
            }
            ENDCG
        }
    }
}
