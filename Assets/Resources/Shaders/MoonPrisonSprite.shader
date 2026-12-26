// BM04 Moon Prison hybrid picture (23/12/2026): the hand-painted pieces (seal, pillar, panel, crown, garland, fragment, star) keep their own
// RGB and alpha (plain alpha blending, SrcAlpha OneMinusSrcAlpha). Motion comes only from these values (set per renderer by
// BattlemageMoonPrisonPiece through a MaterialPropertyBlock, or by the particle system's vertex colour):
//  _RevealMode 1 / 2 + _Reveal 0..1: vertical wipe from the sprite's foot up (pillars, panels rise) / angular wipe round the centre (seal);
//  _Dissolve 0..1: hash-noise erosion, a thin hot rim on the eroding edge (the cage breaks up at the release);
//  _Flow 0..1 + _FlowAmt: a soft bright band running up the painted pixels (energy running through pillars / panels), never outside the shape;
//  _Glow: multiplies only the already bright parts (short flashes, <= 0.6: more burns the sand white under Bloom).
// Vertex colour (SpriteRenderer.color / particle colour) multiplies the result: alpha envelope of the piece.
Shader "Zenonia/MoonPrisonSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted piece", 2D) = "white" {}
        _RevealMode ("Reveal mode (0 none, 1 vertical, 2 angular)", Float) = 0
        _Reveal ("Reveal", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        [HDR] _EdgeColor ("Dissolve rim colour", Color) = (1.0, 0.8, 1.2, 1)
        _Flow ("Flow band position (uv y)", Float) = 0
        _FlowAmt ("Flow band strength", Range(0, 1)) = 0
        _Glow ("Glow of bright parts", Range(0, 1)) = 0
        _Seed ("Noise seed", Float) = 0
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

            sampler2D _MainTex;
            float4 _EdgeColor;
            float _RevealMode, _Reveal, _Dissolve, _Flow, _FlowAmt, _Glow, _Seed;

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

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // value noise, two octaves: ragged crack-like erosion
            float noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i), b = hash21(i + float2(1, 0)), c = hash21(i + float2(0, 1)), d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float vis = 1.0;
                if (_RevealMode > 0.5 && _RevealMode < 1.5)            // vertical: foot (uv.y 0) first
                    vis = saturate((_Reveal * 1.12 - i.uv.y) / 0.12);
                else if (_RevealMode >= 1.5)                           // angular: from the top, clockwise
                {
                    float2 d = i.uv - 0.5;
                    float t = frac(atan2(d.x, d.y) / 6.2831853 + 1.0);
                    vis = saturate((_Reveal * 1.06 - t) / 0.06);
                }
                float a = c.a * vis;
                float3 rgb = c.rgb;

                if (_Dissolve > 0.001)
                {
                    float n = noise2(i.uv * float2(9.0, 14.0) + _Seed) * 0.65 + noise2(i.uv * float2(24.0, 36.0) + _Seed * 1.7) * 0.35;
                    float thr = _Dissolve * 1.15 - i.uv.y * 0.15;      // the top lets go first
                    float cut = n - thr;
                    float rim = 1.0 - saturate(cut / 0.07);
                    a *= saturate(cut / 0.02 + 0.5);
                    rgb = lerp(rgb, _EdgeColor.rgb, rim * 0.8 * step(0.001, a));
                }

                if (_FlowAmt > 0.001)
                {
                    float dy = (i.uv.y - _Flow) * 7.0;
                    float band = exp(-dy * dy);
                    rgb += band * _FlowAmt * (rgb * 0.7 + float3(0.25, 0.15, 0.35)) * c.a;
                }
                if (_Glow > 0.001)
                {
                    float lum = dot(rgb, float3(0.299, 0.587, 0.114));
                    rgb *= 1.0 + _Glow * smoothstep(0.62, 1.0, lum);
                }
                return fixed4(rgb, a) * i.color;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
