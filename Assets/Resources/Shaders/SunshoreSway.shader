// Wind sway of the Sunshore Beach palms / bushes / grass / flowers (12/12/2026, living map spec layers 15-16: palms +-3-5 deg base, +-6-9 deg in a gust,
// 2.8-4.2 s; bushes +-4-8 deg, 1.8-3.0 s). Mesh = a vertical strip with rows (SunshoreAmbience.StripMesh), uv.y 0 at the foot .. 1 at the top;
// the foot stays put, the bend grows with height above _Pivot (0 = from the ground, 0.35 = a palm on a rock: the rock never moves).
//   _Amp    top sideways swing in world units at rest;  _Period seconds per sway;  _Phase per renderer (MaterialPropertyBlock)
//   _Gust   how much of the global _SunshoreGust (0..1, SunshoreAmbience: one gust every 7-12 s, blowing east) this plant takes
// 13/12/2026 depth pass (ChatGPT P2 "one ambient light over ground and sprites"): the plants take the same UnitGrade as heroes / monsters
// (beach ambient + sea bounce near the shore; all zero = off on --beach-harmony off).
Shader "ZenoniaProto/SunshoreSway"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Amp ("Top swing (units)", Float) = 3
        _Period ("Period (s)", Float) = 3.5
        _Phase ("Phase (0..1)", Float) = 0
        _Pivot ("Bend starts at uv.y", Float) = 0
        _Gust ("Gust share", Float) = 1
        _Fade ("Opacity (Sweet Citadel: thinned while the hero is behind)", Float) = 1
        _Tint ("Colour multiply (Sweet Citadel: the blocking hedge rows a little darker)", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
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
            float _Amp, _Period, _Phase, _Pivot, _Gust, _Fade;
            fixed4 _Tint;
            float _SunshoreGust;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float bounce : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                float t = _Time.y / max(0.5, _Period) + _Phase;
                float k = saturate((v.uv.y - _Pivot) / max(0.05, 1 - _Pivot));
                float h = k * k;                                                       // stiff base, the crown moves most
                float bend = sin(t * 6.2831853) + 0.3 * sin(t * 6.2831853 * 2.1 + 1.3);
                bend = bend * (1 + 0.6 * _SunshoreGust * _Gust) + 1.2 * _SunshoreGust * _Gust;   // a gust leans everything east and widens the swing
                float4 p = v.vertex;
                p.x += bend * _Amp * h;
                p.y -= abs(bend) * _Amp * 0.10 * h;                                    // the top dips a little when it leans
                o.pos = UnityObjectToClipPos(p);
                o.uv = v.uv;
                o.bounce = UnitGradeBounceWeight(v.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                c.rgb = SunshorePropInk(_MainTex, i.uv, c);
                c.rgb = UnitGradeApply(c.rgb * _Tint.rgb, i.bounce);
                c.a *= _Fade;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
