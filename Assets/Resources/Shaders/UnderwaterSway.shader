// Swaying kelp / sea fan sprite (Lunar Reef Temple, 05/12/2026; ChatGPT design F5): the foot stays fixed, the tip bends side to side with the current.
// Mesh = a vertical strip with several rows (UnderwaterAmbience.KelpMesh), uv.y 0 at the foot .. 1 at the tip. Alpha-blended like Sprites/Default.
//   _Amp     tip sideways swing in world units (design 0.12-0.25 tile = 2-4 units)
//   _Period  seconds per sway (design 3.5-6 s); _Phase per renderer (MaterialPropertyBlock) so neighbours do not move in step
Shader "ZenoniaProto/UnderwaterSway"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Amp ("Tip swing (units)", Float) = 3
        _Period ("Period (s)", Float) = 4.5
        _Phase ("Phase (0..1)", Float) = 0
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
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float _Amp, _Period, _Phase;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                float t = _Time.y / max(0.5, _Period) + _Phase;
                float h = v.uv.y * v.uv.y;                                     // foot fixed, the tip moves most
                float bend = sin(t * 6.2831853) + 0.35 * sin(t * 6.2831853 * 2.3 + 1.7);
                float4 p = v.vertex;
                p.x += bend * _Amp * h;
                p.y -= abs(bend) * _Amp * 0.12 * h;                            // the tip dips a little when it leans
                o.pos = UnityObjectToClipPos(p);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
