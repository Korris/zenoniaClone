// BM07 Celestial Barrage (23/12/2026, Hybrid VFX): ONE shader for every painted piece (summon star, orbit, meteor tail, target seal, impact, ring,
// particle shards). The painted PNG is the shape: plain alpha blending, texture RGB x vertex colour, colours never remapped.
// Motion comes from values (per renderer MaterialPropertyBlock; particles use the defaults + vertex colour):
//  _Dissolve  0 -> 1   erodes with _NoiseTex; _DissolveTop 1 = the TOP of the picture goes first (impact crystals fade tip-first), 0 = bottom first
//                      (meteor tail eats from its far end... tail uses 1 because its far end is the top). A thin cream rim on the eroding edge.
//  _Flash     0 -> 1   brightens only the already bright parts (cream cores, white highlights) for the 25 ms hit flash; keep <= 1 (no white blob).
//  _FlowAlpha / _FlowOffset  faint lilac streaks sliding along the picture's height INSIDE the painted coverage (meteor tail speed feel).
Shader "Zenonia/CelestialBarrageSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted sprite", 2D) = "white" {}
        _NoiseTex ("Dissolve noise (R)", 2D) = "gray" {}
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _DissolveTop ("Top erodes first (1) or bottom (0)", Float) = 1
        _Flash ("Flash on bright parts", Range(0, 3)) = 0
        _FlowAlpha ("Energy flow alpha", Range(0, 0.6)) = 0
        _FlowOffset ("Energy flow offset (C#)", Float) = 0
        [HDR] _EdgeColor ("Dissolve rim colour", Color) = (1.0, 0.85, 1.0, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _NoiseTex;
            float4 _EdgeColor;
            float _Dissolve, _DissolveTop, _Flash, _FlowAlpha, _FlowOffset;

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
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;

                // directional dissolve: w = 0 where it erodes first (top or bottom), 1 at the far side; noise stretched across the width
                float w = lerp(i.uv.y, 1 - i.uv.y, step(0.5, _DissolveTop));
                float n = tex2D(_NoiseTex, float2(i.uv.x * 2.4, i.uv.y * 1.6 - _Dissolve * 0.2)).r;
                float e = (_Dissolve * 1.9 - w * 0.9) * 1.1;
                float keep = smoothstep(e - 0.08, e, n);
                float rim = (1 - smoothstep(e, e + 0.05, n)) * step(0.001, e) * keep;

                // energy flow: lilac streaks sliding along the height, only where the painting is solid
                float f = tex2D(_NoiseTex, float2(i.uv.x * 1.2, i.uv.y * 1.3 + _FlowOffset)).r;
                c.rgb = lerp(c.rgb, float3(0.93, 0.80, 1.0), _FlowAlpha * smoothstep(0.45, 0.8, f) * smoothstep(0.4, 0.85, c.a));

                float bright = smoothstep(0.78, 0.97, max(c.r, max(c.g, c.b))) * smoothstep(0.45, 0.85, min(c.r, min(c.g, c.b)) + 0.25);
                float3 col = c.rgb * (1 + _Flash * bright) + _EdgeColor.rgb * rim * 0.4;
                return fixed4(col, c.a * keep);
            }
            ENDCG
        }
    }
}
