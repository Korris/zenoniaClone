// Painted VFX sprite (Built-in pipeline) for the hybrid skill FX (docs/sprite-rules.md "HƯỚNG VFX MỚI TỪ 09/12/2026": sprite + trail + particle).
// _MainTex = a ChatGPT-painted RGBA texture (premultiplied off: straight alpha, keyed by Tools/build-vfx-hybrid-atlas.py), used by:
//  - ParticleSystemRenderer (billboards / texture-sheet flipbooks: the system writes the cell uv, vertex colour = start colour x colour over life),
//  - TrailRenderer ribbons (Stretch uv: x along the trail, y across),
//  - ClericLightFx quads (per-renderer _Fade / _Dissolve through LightSkillAssets.Set, cell uv through _MainTex_ST of a cached material).
// Pass 1 alpha-blends the painted colours (the dark rim + saturated body keep the shape on snow and bright sand: Sổ lỗi 2026-11-16 / 12-08),
// pass 2 adds _Glow x the bright part of the picture (luma^2) so only the white-hot core passes the BloomLite threshold on dark ground.
Shader "ZenoniaProto/HybridFxSprite"
{
    Properties
    {
        _MainTex ("Painted sprite (RGBA)", 2D) = "white" {}
        _Glow ("Additive glow of the bright part", Float) = 0.8
        _BodyAlpha ("Alpha of the painted body", Float) = 1
        _Fade ("Fade", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _MainTex_ST;
        float _Glow, _BodyAlpha, _Fade, _Dissolve;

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
        // 1 = kept, 0 = gone (procedural value noise over the quad uv, soft 0.08 edge), like LightBlob's dissolve
        float Kept(float2 q)
        {
            if (_Dissolve <= 0.0) return 1.0;
            float n = Noise(q * 6.0) * 0.65 + Noise(q * 13.0) * 0.35;
            return smoothstep(_Dissolve - 0.08, _Dissolve + 0.001, n);
        }
        ENDCG

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBody
            half4 fragBody(v2f i) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.uv);
                float a = saturate(t.a * i.color.a * _Fade * _BodyAlpha * Kept(i.q));
                return half4(t.rgb * i.color.rgb, a);
            }
            ENDCG
        }
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragGlow
            half4 fragGlow(v2f i) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.uv);
                float a = t.a * i.color.a * _Fade * Kept(i.q);
                float luma = dot(t.rgb, float3(0.3, 0.5, 0.2));
                return half4(t.rgb * i.color.rgb * a * _Glow * luma * luma, 1.0);
            }
            ENDCG
        }
    }
}
