// BM08 Eclipse Cataclysm hybrid (23/12/2026): the ChatGPT-painted pieces (eclipse, seal, beam, burst, shockwave, debris, stars) keep their own RGB and
// alpha (plain alpha blend, vertex colour = tint white + alpha from SpriteRenderer.color). Motion only through values (MaterialPropertyBlock):
//  _Reveal     0 -> 1: radial from the centre outwards (_RevealMode 0, the seal), or top-down (_RevealMode 1, the beam striking from the eclipse);
//  _Dissolve   0 -> 1: erodes by ANGLE round the centre (noise 20 %), thin gold rim on the eroding edge (the seal dissolving);
//  _TopFade    fraction of the height faded to 0 at the top edge (the beam art touches the image edge);
//  _Glow       multiplies only the already near-white / bright parts (35-40 ms ultimate flash; stays <= ~0.9 so the sand never burns white).
Shader "Zenonia/EclipseCataclysmSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted sprite", 2D) = "white" {}
        _Reveal ("Reveal", Range(0, 1)) = 1
        _RevealMode ("0 radial from centre, 1 top-down", Float) = 0
        _RevealSoft ("Reveal edge softness", Range(0.02, 0.5)) = 0.14
        _Dissolve ("Angular dissolve", Range(0, 1)) = 0
        _TopFade ("Top edge fade (fraction of height)", Range(0, 0.5)) = 0
        _Glow ("Glow of bright parts", Range(0, 3)) = 0
        _DarkAlpha ("Alpha of the dark fill (1 = as painted)", Range(0, 1)) = 1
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
            float _Reveal, _RevealMode, _RevealSoft, _Dissolve, _TopFade, _Glow, _DarkAlpha;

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

            float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                float2 p = (i.uv - 0.5) * 2.0; // -1..1 round the sprite centre

                // reveal: radial (centre out) or top-down; soft leading edge
                float rv = lerp(length(p), 1.0 - i.uv.y, step(0.5, _RevealMode));
                float vis = saturate((_Reveal * (1.0 + _RevealSoft) - rv) / _RevealSoft);

                // angular dissolve with a little noise; key 0 (left) erodes first and sweeps round the circle
                float ang = atan2(p.y, p.x) / 6.2831853 + 0.5;
                float key = ang * 0.8 + vnoise(i.uv * 14.0) * 0.2;
                float e = _Dissolve * 1.08 - 0.02;
                float keep = smoothstep(e, e + 0.06, key);
                float rim = (1.0 - smoothstep(e + 0.01, e + 0.08, key)) * keep * step(0.001, _Dissolve);

                float topFade = 1.0 - smoothstep(1.0 - max(_TopFade, 0.0001), 1.0, i.uv.y) * step(0.0001, _TopFade);

                float bright = smoothstep(0.72, 0.98, max(c.r, max(c.g, c.b)));
                float3 col = c.rgb * (1.0 + _Glow * bright) + float3(1.0, 0.78, 0.35) * rim * 0.4;
                // _DarkAlpha < 1: the dark galaxy fill of the seal goes see-through, the bright gold lines / stars stay (the ground shows through)
                float lum = dot(c.rgb, float3(0.3, 0.59, 0.11));
                float fill = lerp(_DarkAlpha, 1.0, smoothstep(0.42, 0.72, lum));
                return fixed4(col, c.a * vis * keep * topFade * fill);
            }
            ENDCG
        }
    }
}
