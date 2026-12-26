// BM06 Rune Ward hybrid VFX (23/12/2026, plan pham tan bm-hybrid-plan-pham-tan.txt "BM06"): one alpha-blended sprite shader for every painted piece
// (shell T01, orbit T02, rune T03, hit T04, crack T05, rebound ring T06, shards T07 on particles). RGB of the painted sprite is kept; the shader only
// changes ALPHA / geometry of coverage:
//  _Shell 1 : the keyed T01 sphere face is translucent paint with leftover alpha. Face alpha is forced to _FaceAlpha (0.12-0.22 LOCK), rim, facet
//             lines (high-pass of brightness), saturated paint and gold stars stay 0.75-0.95. _Shimmer slides a soft band over the FACE only.
//  _Ring 1  : T02 orbit ring turned by _Spin round its own centre in circle-normalised coordinates (the art is an ellipse that fills its box, so
//             the ring + 4 stars slide round the ellipse); _Half +1 draws only the back (upper) half, -1 only the front half: the hero sits between.
//  _Dissolve: 0 -> 1 erodes with hashed noise, top first (shell break); a thin hot edge rides the erosion.
//  _Glow    : small HDR lift of bright parts (hit flash). Vertex colour (particles) and _Color multiply.
Shader "Zenonia/RuneWardSprite"
{
    Properties
    {
        _MainTex ("Painted sprite", 2D) = "white" {}
        _Color ("Tint (a = opacity)", Color) = (1, 1, 1, 1)
        _Shell ("Shell mode", Float) = 0
        _FaceAlpha ("Shell face alpha", Range(0, 0.4)) = 0.17
        _Shimmer ("Shell shimmer phase", Float) = 0
        _Ring ("Orbit mode", Float) = 0
        _Spin ("Orbit spin (rad)", Float) = 0
        _Half ("Orbit half (1 back, -1 front, 0 all)", Float) = 0
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Glow ("Glow", Range(0, 2)) = 0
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
            float4 _MainTex_TexelSize, _Color;
            float _Shell, _FaceAlpha, _Shimmer, _Ring, _Spin, _Half, _Dissolve, _Glow;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float lum(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float halfMask = 1;
                if (_Ring > 0.5)
                {
                    // back half = upper part of the picture (v > 0.5), front = lower; soft 6 % seam, the two halves sum to 1
                    halfMask = _Half > 0.5 ? smoothstep(0.47, 0.53, uv.y) : _Half < -0.5 ? 1 - smoothstep(0.47, 0.53, uv.y) : 1;
                    float2 q = (uv - 0.5) * 2;           // the ellipse fills the box: this makes it a unit circle
                    float s = sin(_Spin), c = cos(_Spin);
                    q = float2(c * q.x - s * q.y, s * q.x + c * q.y);
                    uv = q * 0.5 + 0.5;
                    halfMask *= step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                }
                fixed4 t = tex2D(_MainTex, uv);
                float3 rgb = t.rgb;
                float a = t.a;

                if (_Shell > 0.5)
                {
                    float2 d = (uv - 0.5) * 2;
                    float r = length(d);
                    float rim = smoothstep(0.76, 0.88, r) * (1 - smoothstep(0.97, 1.05, r));
                    // facet lines: brightness above the local average (thin bright ridges), 8 taps ~1.2 % of the box
                    float2 o = float2(0.012, 0.012);
                    float avg = 0;
                    avg += lum(tex2D(_MainTex, uv + float2(o.x, 0)).rgb); avg += lum(tex2D(_MainTex, uv - float2(o.x, 0)).rgb);
                    avg += lum(tex2D(_MainTex, uv + float2(0, o.y)).rgb); avg += lum(tex2D(_MainTex, uv - float2(0, o.y)).rgb);
                    avg += lum(tex2D(_MainTex, uv + o).rgb); avg += lum(tex2D(_MainTex, uv - o).rgb);
                    avg += lum(tex2D(_MainTex, uv + float2(o.x, -o.y)).rgb); avg += lum(tex2D(_MainTex, uv + float2(-o.x, o.y)).rgb);
                    float ridge = saturate((lum(rgb) - avg / 8) * 5);
                    float sat = max(rgb.r, max(rgb.g, rgb.b)) - min(rgb.r, min(rgb.g, rgb.b));
                    float paint = saturate((sat - 0.28) * 3.5);        // violet rim bands, gold stars
                    float feat = saturate(max(rim, max(ridge, paint)));
                    a = smoothstep(0.0, 0.3, a);                         // leftover translucency of the key counts as covered
                    float shim = 0.5 + 0.5 * sin((uv.x * 0.8 + uv.y) * 7.0 - _Shimmer);
                    float face = _FaceAlpha + 0.05 * shim;               // 0.12 .. 0.22 lock
                    a *= lerp(face, 0.9, feat);
                    rgb = lerp(lerp(rgb, float3(0.74, 0.58, 0.98), 0.45), rgb, feat); // face tinted lilac, never milky white
                }

                if (_Dissolve > 0.001)
                {
                    float n = vnoise(i.uv * 16);
                    float thr = _Dissolve * 1.5 - (1 - i.uv.y) * 0.5 - 0.1;   // top of the picture erodes first
                    float keep = smoothstep(thr, thr + 0.08, n);
                    float edge = (1 - smoothstep(thr + 0.08, thr + 0.2, n)) * keep;
                    rgb += float3(0.75, 0.45, 1.0) * edge * 0.5;
                    a *= keep;
                }

                float bright = smoothstep(0.6, 0.95, max(rgb.r, max(rgb.g, rgb.b)));
                rgb *= 1 + _Glow * bright;
                return fixed4(rgb * i.color.rgb, a * i.color.a * halfMask);
            }
            ENDCG
        }
    }
}
