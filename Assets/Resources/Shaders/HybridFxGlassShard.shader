// Painted GLASS sprite of the hybrid skill FX kit (10/12/2026, Cryo Punch V2 "Glacial Cannon Fist": ChatGPT picked HYBRID for the flying fist and
// GLASS for the explosion shards + the ice left on the ground, docs/reference/vfx-hybrid-recipe/cryo-punch-glass-vs-hybrid-chatgpt.md).
// Same see-through look as Absolute Frost 3D V7.3 (shared math PaintedGlass.cginc: alpha from the PAINTED colour, inner light on the bright cyan,
// white facet light, lit upper-left rim), but usable like HybridFxSprite:
//  - ParticleSystemRenderer (texture-sheet cells, vertex colour = start colour x colour over life),
//  - ClericLightFx quads (cell uv through _MainTex_ST of a cached material, per-renderer _Fade / _Dissolve via LightSkillAssets.Set).
// Premultiplied (One, OneMinusSrcAlpha), no depth. _AlphaMul scales the painted alpha (ChatGPT: shards 0.40-0.75, ground ice 0.20-0.45).
Shader "ZenoniaProto/HybridFxGlassShard"
{
    Properties
    {
        _MainTex ("Painted sprite (RGBA)", 2D) = "white" {}
        _AlphaMul ("Painted alpha x", Float) = 1
        _Emis ("Inner light", Float) = 0.35
        _WhiteEmis ("White facet light", Float) = 0.2
        _EdgeEmis ("Lit rim", Float) = 0.45
        _GlowColor ("Inner light colour", Color) = (0.396, 0.851, 1.0, 1)
        _Fade ("Fade", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off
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
            float4 _MainTex_ST, _GlowColor;
            float _AlphaMul, _Emis, _WhiteEmis, _EdgeEmis, _Fade, _Dissolve;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 q : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.q = v.uv;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.uv);
                float kept = 1.0;
                if (_Dissolve > 0.0)
                {
                    float n = Noise(i.q * 6.0) * 0.65 + Noise(i.q * 13.0) * 0.35;
                    kept = smoothstep(_Dissolve - 0.08, _Dissolve + 0.001, n);
                }
                PaintedGlassMask m = PaintedGlassOf(t);
                float k = i.color.a * _Fade * kept;
                float A = saturate(m.alpha * _AlphaMul) * t.a * k;
                float3 emis = PaintedGlassLight(m, _GlowColor.rgb, _Emis, _WhiteEmis, _EdgeEmis) * max(t.a, m.rim) * k;
                return half4(t.rgb * i.color.rgb * A + emis, max(A, m.rim * 0.6 * k));
            }
            ENDCG
        }
    }
    Fallback Off
}
