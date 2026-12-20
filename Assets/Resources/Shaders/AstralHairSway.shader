// Astral Kin idle head / tail secondary motion (16/12/2026, ChatGPT naturalness review: mane and tail tips follow the body with a lag).
// Fragment-side sideways shift that grows with the distance from _Center (uv): the face / tail root stays put, the outer hair / tail tip
// moves by up to _Sway (uv x); _R0.._R1 = where the weight ramps 0 -> 1 (uv distance, aspect-corrected by _Aspect = width / height).
Shader "ZenoniaProto/AstralHairSway"
{
    Properties
    {
        _Color ("Unit light", Color) = (1,1,1,1)
        _MainTex ("Sprite", 2D) = "white" {}
        _Center ("Still centre (uv)", Vector) = (0.5, 0.45, 0, 0)
        _R0 ("Weight starts (uv)", Float) = 0.18
        _R1 ("Weight full (uv)", Float) = 0.5
        _Aspect ("Width / height", Float) = 1
        _Sway ("Sway (uv x)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "False" }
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
            half4 _Color;

            sampler2D _MainTex;
            #include "AstralIdleInk.cginc"
            float4 _Center;
            float _R0, _R1, _Aspect, _Sway;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float bounce : TEXCOORD1; };

            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; o.bounce = UnitGradeBounceWeight(v.vertex); return o; }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = InkUV(i.uv);
                float2 d = (uv - _Center.xy) * float2(_Aspect, 1.0);
                float w = smoothstep(_R0, _R1, length(d));
                float2 src = float2(uv.x - _Sway * w * w, uv.y);
                if (_InkPad.x > 0) return IdleInk(src);
                fixed4 c = tex2D(_MainTex, src);
                c.rgb = SunshoreDetail(_MainTex, src, c);
                c *= i.color;
                if (src.x < 0 || src.x > 1) c = 0;
                if (_UnitGrade.w > 0.5) c.rgb = UnitGradeApply(c.rgb * _Color.rgb, i.bounce);
                c.rgb = BeachRim(c.rgb, _MainTex, src);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
