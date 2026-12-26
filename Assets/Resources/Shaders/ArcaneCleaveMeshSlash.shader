// BM01 Arcane Cleave "cách 3" (ChatGPT pham tan plan ASTERIA ARCANE CLEAVE VFX MODERNIZATION V1.0, 22/12/2026): one layer of the
// procedural crescent mesh (BattlemageArcaneCleaveMeshLayer). Mesh uv: x = along the arc (0 tail -> 1 head), y = across (0 inner -> 1 outer edge).
// Hand-painted textures (ChatGPT) on pure black, brightness = coverage:
//  _FlowTex  T01 energy flow (tileable along x), scrolled along the arc  -> L02 body; T06 wisp for the secondary trails (L03)
//  _EdgeTex  T02 edge mask (cutting edge at the top, tapered ends)       -> L01 cutting edge (black texture = layer without edge)
//  _NoiseTex tileable noise                                               -> L06 dissolve (tail first) + slight uv distortion
// R2 (review bm01-ab-score-r1-pham-tan.txt: B "hồng trắng, cháy sáng, giống dải lụa"): the BODY is alpha blended (premultiplied, opacity
// _BodyAlpha at peak); only the thin cutting edge (#D9B0FF, white core #FFF0FF at its very top) is ADDED as light. No HDR body.
// R3 (bm01-ab-score-r2-pham-tan.txt): body keeps the painted RGB of T01 R3 (the R2 luminance -> palette remap made it flat lavender),
// inner edge with fixed energy spikes, edge -22 %, thinner white core, slower scroll / distortion.
// _Reveal 0 -> 1 grows the slash from the tail to the head along the swing, _Dissolve 0 -> 1 erodes it from the tail.
Shader "Zenonia/ArcaneCleaveMeshSlash"
{
    Properties
    {
        _FlowTex ("Energy flow (black bg)", 2D) = "black" {}
        _EdgeTex ("Edge mask (black bg)", 2D) = "black" {}
        _NoiseTex ("Noise (R)", 2D) = "gray" {}
        _FlowRepeat ("Flow repeats along the arc", Float) = 1.5
        _FlowScroll ("Flow scroll (per second)", Float) = -1.8
        _Distort ("Noise uv distortion", Range(0, 0.1)) = 0.008
        _BodyTint ("Body tint (neutral)", Color) = (1, 1, 1, 1)
        _EdgeLight ("Edge light", Color) = (0.851, 0.690, 1.0, 1)
        _WhiteCore ("White core", Color) = (1.0, 0.941, 1.0, 1)
        _EdgeGain ("Edge brightness", Range(0, 2)) = 0.7
        _BodyAlpha ("Body opacity at peak", Range(0, 1)) = 0.95
        _LumCut ("Coverage from brightness (from, to)", Vector) = (0.02, 0.12, 0, 0)
        _Reveal ("Reveal", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Opacity ("Opacity", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _FlowTex, _EdgeTex, _NoiseTex;
            float _FlowRepeat, _FlowScroll, _Distort, _EdgeGain, _BodyAlpha, _Reveal, _Dissolve, _Opacity;
            float4 _BodyTint, _EdgeLight, _WhiteCore, _LumCut;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float u = i.uv.x, v = i.uv.y;
                float reveal = max(_Reveal, 0.001);
                clip(reveal - u);
                float s = u / reveal;                                         // 0 tail .. 1 moving head

                // pointed moving head: near the head only the outer (cutting) side is shown, so the growing slash never ends in a flat cut
                float headTaper = saturate((1 - s) / 0.18);
                float headMask = smoothstep(0.96 - headTaper, 1.04 - headTaper, v);
                float n = tex2D(_NoiseTex, float2(u * 1.3 + _Time.y * 0.35, v * 0.7)).r; // v * 0.7: coarse across (v * 2 striped the dissolve)
                float2 duv = float2(0, (n - 0.5) * _Distort);

                // R3 (bm01-ab-score-r2-pham-tan.txt): inner edge with 3-5 asymmetric energy spikes swept towards the head (8-18 % of the
                // thickness), fixed in the slash (no running noise), outer edge smooth and sharp
                float inner = 0.16;
                const float4 C = float4(0.22, 0.4, 0.6, 0.79), A = float4(0.13, 0.17, 0.11, 0.15);
                for (int t = 0; t < 4; t++)
                {
                    float x = s - C[t];
                    float tooth = saturate(x < 0 ? 1 + x / 0.13 : 1 - x / 0.035); // long rise towards the head, sharp drop
                    inner -= A[t] * tooth;
                }
                float shape = smoothstep(inner, inner + 0.03, v) * smoothstep(1.0, 0.9, v);

                // L02 body: the painted RGB of T01 R3 as is (no palette remap any more), neutral tint, alpha blended at _BodyAlpha
                float3 f = tex2D(_FlowTex, float2(u * _FlowRepeat + _Time.y * _FlowScroll, v) + duv).rgb;
                float lum = max(max(f.r, f.g), f.b);
                float3 body = f * _BodyTint.rgb;
                // _LumCut: coverage from the painted brightness; C3 wisps use 0.15..0.6 so their dark margins stay clear (they drew dark lines)
                float bodyA = saturate(smoothstep(_LumCut.x, _LumCut.y, lum) * shape * _BodyAlpha);

                // L01 cutting edge: added light, lilac with a thin white core (top 3-5 %) only
                float3 et = tex2D(_EdgeTex, float2(s, v)).rgb;
                float e2 = max(max(et.r, et.g), et.b);
                float3 edge = lerp(_EdgeLight.rgb, _WhiteCore.rgb, smoothstep(0.88, 1.0, e2)) * e2 * _EdgeGain;

                // L06 dissolve: tail first
                float e = saturate(_Dissolve * 1.4 - s * 0.4) * 1.1;
                float keep = smoothstep(e - 0.08, e, n);

                float k = keep * headMask * _Opacity;
                // _LumCut.z = 1: pure added light (C3 wisps: a covering violet strand read as a grey smear on the sand)
                return fixed4(body * bodyA * k + edge * k, bodyA * k * (1 - _LumCut.z));
            }
            ENDCG
        }
    }
}
