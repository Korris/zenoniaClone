// BM08 Eclipse Cataclysm beam V2 (23/12/2026, ChatGPT pham tan bm08-beam-fix-pham-tan.txt): the painted core (B01) / mantle (B02) keep a FIXED
// silhouette (the sprite's own alpha, edges wobbling a little) while the energy INSIDE flows down: the same painting is sampled twice with a
// downward offset and the two samples cross-fade (flow-map trick), so the texture never shows a wrap seam and the art's RGB stays as painted.
//  _FlowTime   seconds (from C#: the cast's game clock)        _FlowSpeed  flow periods per second (each period moves the paint _FlowSpan down)
//  _EdgeNoise  silhouette width wobble (0.03 - 0.06), scrolling down with the flow
//  _Reveal     0 -> 1 top-down (the beam pours from the eclipse)      _Cut  0 -> 1: the source is cut, the top drains away downwards
//  _Dissolve   0 -> 1 noise erosion, top first                         _Glow multiplies only the near-white parts (short tick flashes)
//  _TopFade / _BottomFade  fraction of the height faded at each end (melts into the eclipse / the ground burst)
Shader "Zenonia/EclipseCataclysmBeamFlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted beam layer", 2D) = "white" {}
        _FlowTime ("Flow time (s)", Float) = 0
        _FlowSpeed ("Flow periods / s", Float) = 3.6
        _FlowSpan ("Paint moved per period", Float) = 0.5
        _EdgeNoise ("Edge wobble", Range(0, 0.2)) = 0.05
        _Reveal ("Top-down reveal", Range(0, 1)) = 1
        _Cut ("Source cut (top drains)", Range(0, 1)) = 0
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Glow ("Glow of bright parts", Range(0, 3)) = 0
        _TopFade ("Top fade", Range(0, 0.5)) = 0.12
        _BottomFade ("Bottom fade", Range(0, 0.5)) = 0.03
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _FlowTime, _FlowSpeed, _FlowSpan, _EdgeNoise, _Reveal, _Cut, _Dissolve, _Glow, _TopFade, _BottomFade;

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
                float2 uv = i.uv;
                float t = _FlowTime;

                // fixed silhouette, its width wobbling a little (noise bands travelling down the beam)
                float wob = (vnoise(float2(uv.y * 7.0 + t * 5.0, 3.7)) - 0.5) * 2.0 * _EdgeNoise;
                float2 um = float2(0.5 + (uv.x - 0.5) / (1.0 + wob), uv.y);
                fixed4 mask = tex2D(_MainTex, um);

                // the energy inside flows down: two samples half a period apart, each sliding down, cross-faded so neither reset shows
                float ph = t * _FlowSpeed;
                float p0 = frac(ph), p1 = frac(ph + 0.5);
                float w0 = 1.0 - abs(1.0 - 2.0 * p0);
                fixed4 f0 = tex2D(_MainTex, float2(um.x, frac(uv.y + p0 * _FlowSpan)));
                fixed4 f1 = tex2D(_MainTex, float2(um.x + 0.03, frac(uv.y + p1 * _FlowSpan + 0.37)));
                fixed4 flow = lerp(f1, f0, w0);

                float3 col = lerp(mask.rgb, flow.rgb, flow.a * 0.85);
                float a = mask.a * (0.5 + 0.5 * flow.a);

                // reveal from the top, source cut (top drains down), directional noise dissolve (top first), end fades
                float vis = saturate((_Reveal * 1.1 - (1.0 - uv.y)) / 0.1);
                float cut = saturate(((1.06 - _Cut * 1.06) - uv.y) / 0.06);
                float key = (1.0 - uv.y) * 0.5 + vnoise(uv * float2(6.0, 18.0) + float2(0.0, t * 2.0)) * 0.5;
                float e = _Dissolve * 1.1;
                float keep = smoothstep(e - 0.06, e, key) + step(_Dissolve, 0.0001);
                float ends = smoothstep(0.0, max(_BottomFade, 0.0001), uv.y) * (1.0 - smoothstep(1.0 - max(_TopFade, 0.0001), 1.0, uv.y));

                float bright = smoothstep(0.72, 0.98, max(col.r, max(col.g, col.b)));
                col *= 1.0 + _Glow * bright;
                return fixed4(col * i.color.rgb, a * i.color.a * vis * cut * saturate(keep) * ends);
            }
            ENDCG
        }
    }
}
