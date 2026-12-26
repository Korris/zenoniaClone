// Battlemage cat (AstralCatBattlemage): the painted sheet frame + the same screen-space ink outline the Mechanic rabbit gets
// (AstralIdleInk.cginc, same colour / weight), so both heroes read with the same outer line at game size (user 22/12/2026:
// "sao cái nét viền ở ngoài tui vẫn thấy mỏng"). Only what the cat needs: atlas frame clip, ink, unit grade.
Shader "ZenoniaProto/AstralCat"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sheet", 2D) = "white" {}
        _Color ("Unit light", Color) = (1,1,1,1)
        _Frame ("Atlas limits", Vector) = (0,0,1,1)
        _InkPad ("Ink weight", Vector) = (0,0,.3,.5)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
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
            half4 _Color;
            float4 _Frame;
            // Alpha of the current frame only: neighbouring poses on the sheet never leak into the ink ring.
            half AtlasAlpha(float2 uv)
            {
                if (any(uv < _Frame.xy) || any(uv > _Frame.zw)) return 0;
                return tex2D(_MainTex, uv).a;
            }
            #define ASTRAL_ATLAS_ALPHA
            #include "AstralIdleInk.cginc"
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float bounce:TEXCOORD1; half4 tint:COLOR; };
            v2f vert(float4 vertex:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = uv;
                o.bounce = UnitGradeBounceWeight(vertex);
                o.tint = color;
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                half4 ink = IdleInk(i.uv);
                half4 c = tex2D(_MainTex, i.uv);
                c.a = AtlasAlpha(i.uv);
                c.rgb *= _Color.rgb * i.tint.rgb;
                if (_UnitGrade.w > .5) c.rgb = UnitGradeApply(c.rgb, i.bounce);
                half4 o = half4(c.rgb * c.a, c.a) + ink * (1 - c.a);
                return o * i.tint.a; // SpriteRenderer.color alpha (fades, death) dims paint and ink together
            }
            ENDCG
        }
    }
}
