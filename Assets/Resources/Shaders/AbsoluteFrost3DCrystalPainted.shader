// Absolute Frost 3D V7 "Painted Crystal Volume" (AbsoluteFrost3DPaintedCrystal; ChatGPT approach review
// docs/reference/vfx-hybrid-recipe/absolute-frost-3d-approach-review-chatgpt.md): one painted crystal (ChatGPT atlas, 2x2 cells, straight alpha)
// on a quad standing at its foot. The see-through look comes from per-pixel alpha derived from the PAINTED colour (no normals, no edge lines):
//  - pale-blue inner faces (#67CBFF) alpha ~0.34, deep-blue faces (#258DDF) ~0.5, the broad white reflection facet (#E6FAFF) ~0.85,
//  - additive inner light (#65D9FF) on the bright cyan parts x _Emis, plus a soft core glow rising from the foot x _Core.
// Premultiplied (One, OneMinusSrcAlpha), no depth: sorted by sortingOrder at the foot like a sprite. Growth is the quad scale (C#);
// the break-up at the end is a noisy dissolve tip -> foot (_Dissolve). One texture sample: cheap on mobile.
Shader "ZenoniaProto/AbsoluteFrost3DCrystalPainted"
{
    Properties
    {
        _MainTex ("Crystal atlas 2x2", 2D) = "black" {}
        _Cell ("Cell rect (x, y, w, h)", Vector) = (0, 0.5, 0.5, 0.5)
        _Emis ("Inner light", Float) = 0.15
        _Core ("Core glow at the foot", Float) = 0
        _WhiteEmis ("White facet light", Float) = 0.15
        _EdgeEmis ("Selective lit edge (#C8F4FF)", Float) = 0.3
        _Alpha ("Fade", Range(0, 1)) = 1
        _Dissolve ("Dissolve tip -> foot", Range(0, 1)) = 0
        _Flip ("Mirror x (1 / -1)", Float) = 1
        _GlowColor ("Inner light colour", Color) = (0.396, 0.851, 1.0, 1)
        _CoreColor ("Core glow colour", Color) = (0.698, 0.933, 1.0, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always
        Lighting Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "PaintedGlass.cginc"

            sampler2D _MainTex;
            float4 _Cell, _GlowColor, _CoreColor;
            float _Emis, _Core, _Alpha, _Dissolve, _Flip, _WhiteEmis, _EdgeEmis;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 q : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float u = _Flip < 0.0 ? 1.0 - v.uv.x : v.uv.x;
                o.uv = _Cell.xy + float2(u, v.uv.y) * _Cell.zw;
                o.q = v.uv;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            half4 frag(v2f i) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.uv);
                float sil = t.a;
                PaintedGlassMask m = PaintedGlassOf(t);            // shared painted-glass math (PaintedGlass.cginc, same numbers as V7.3)
                // dissolve tip -> foot (break-up at the end)
                float n = Hash(floor(i.q * float2(14.0, 22.0)));
                clip(((1.0 - i.q.y) * 0.8 + n * 0.2 + 0.001) - _Dissolve * 1.02);
                float core = saturate(1.0 - i.q.y * 1.6) * saturate(1.0 - abs(i.q.x - 0.5) * 2.2);
                float rimM = m.rim;
                float3 emis = PaintedGlassLight(m, _GlowColor.rgb, _Emis, _WhiteEmis, _EdgeEmis) + _CoreColor.rgb * core * core * _Core;
                float A = m.alpha * sil * _Alpha;
                return half4(t.rgb * A + emis * max(sil, rimM) * _Alpha, max(A, rimM * 0.6 * _Alpha));
            }
            ENDCG
        }
    }
    Fallback Off
}
