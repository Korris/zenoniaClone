// BM01 Arcane Cleave: the hand-painted crescent sprite (vfx-crescent-blade.png) as _MainTex of a SpriteRenderer, animated by this shader
// (22/12/2026 user prompt: "đừng tự vẽ lưỡi liềm bằng công thức toán học nữa", RO3 style):
//  1. original shape + colours kept 100 %: plain alpha blending (SrcAlpha OneMinusSrcAlpha), the texture's own alpha and colour;
//  2. radial swipe: polar angle (atan2) round the painted arc's circle centre _Center (uv), the crescent appears from _AngleFrom to _AngleTo
//     as _SwipeProgress goes 0 -> 1 (soft, slightly brightened leading edge);
//  3. dissolve: _DissolveAmount 0 -> 1 erodes the blade with _NoiseTex sampled in polar space (stretched along the arc = energy strands),
//     the tail (swept first) goes first; a thin hot rim glows on the eroding edge;
//  4. HDR boost: _GlowIntensity multiplies only the already bright (white / pink) parts of the sprite (hit flash, feeds BloomEffect).
// Drive _SwipeProgress / _DissolveAmount / _GlowIntensity per renderer (MaterialPropertyBlock): BattlemageArcaneCleaveSpriteSwipe.
Shader "Zenonia/ArcaneCleaveSpriteSwipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted slash sprite", 2D) = "white" {}
        _NoiseTex ("Dissolve noise (R)", 2D) = "gray" {}
        _Center ("Arc centre (uv)", Vector) = (0.0007, 0.465, 0, 0)
        _Aspect ("Texture width / height", Float) = 0.527
        _AngleFrom ("Swipe start angle (deg)", Float) = 82
        _AngleTo ("Swipe end angle (deg)", Float) = -82
        _SwipeProgress ("Swipe progress", Range(0, 1)) = 1
        _SwipeSoft ("Swipe edge softness", Range(0.01, 0.4)) = 0.12
        _DissolveAmount ("Dissolve amount", Range(0, 1)) = 0
        _NoiseScale ("Noise scale (along, across)", Vector) = (1.3, 3, 0, 0)
        [HDR] _EdgeColor ("Dissolve edge colour", Color) = (1.1, 0.35, 1.3, 1)
        _GlowIntensity ("Glow intensity (bright parts)", Range(0, 6)) = 0
        _FlowTex ("Plan C: energy flow T01 (black bg)", 2D) = "black" {}
        _FlowAlpha ("Plan C: flow overlay alpha", Range(0, 1)) = 0
        _FlowScroll ("Plan C: flow scroll (per second)", Float) = -1.8
        _RadIn ("Body inner radius (uv heights)", Float) = 0.318
        _RadOut ("Body outer radius (uv heights)", Float) = 0.568
        _BrightLo ("Bright parts from (glow width)", Range(0, 1)) = 0.7
        _DissolveDir ("Plan C2: directional dissolve (0 A, 1 C2)", Range(0, 1)) = 0
        _Thick ("Plan C3: band thickness factor", Range(0.05, 2)) = 1
        _FlowOffset ("Plan C4: flow uv offset (accumulated in C#)", Float) = 0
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

            sampler2D _MainTex, _NoiseTex, _FlowTex;
            float4 _Center, _NoiseScale, _EdgeColor;
            float _Aspect, _AngleFrom, _AngleTo, _SwipeProgress, _SwipeSoft, _DissolveAmount, _GlowIntensity, _FlowAlpha, _FlowScroll, _RadIn, _RadOut, _BrightLo, _DissolveDir, _Thick, _FlowOffset;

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
                // polar coordinates round the painted circle centre (x scaled by the aspect so the angle is the true one)
                float2 d = float2((i.uv.x - _Center.x) * _Aspect, i.uv.y - _Center.y);
                float ang = degrees(atan2(d.y, d.x));
                float rad = length(d);

                // plan C3 _Thick: the painted band seen _Thick times as thick, measured from its outer (cutting) edge inwards
                float radS = _RadOut - (_RadOut - rad) / max(_Thick, 0.05);
                float2 uvS = _Center.xy + (d / max(rad, 1e-4)) * radS * float2(1.0 / _Aspect, 1.0);
                float2 suv = _Thick == 1 ? i.uv : uvS;
                fixed4 c = tex2D(_MainTex, suv) * i.color;
                c *= step(0, suv.x) * step(suv.x, 1) * step(0, suv.y) * step(suv.y, 1); // outside the painted canvas = empty
                float t = saturate((ang - _AngleFrom) / (_AngleTo - _AngleFrom)); // 0 at the start end, 1 at the far end

                // 2. radial swipe: visible behind the moving head, soft head, a little brighter right at the head
                float head = _SwipeProgress * (1 + _SwipeSoft);
                float swipe = saturate((head - t) / _SwipeSoft);
                float lead = swipe * (1 - swipe) * 4 * step(_SwipeProgress, 0.999);

                // 3. dissolve in polar space, the tail (small t) erodes first
                // plan C2 (_DissolveDir 1, bm01-c1-score-pham-tan.txt P1): eats along the arc (U) first, noise 25 % weaker on the intact
                // body, and the noise slides along the tangent while it dissolves so the last strands trail off along the arc
                float slide = _DissolveAmount * 0.08 * _DissolveDir;
                float n = tex2D(_NoiseTex, float2((t - slide) * _NoiseScale.x, rad * _NoiseScale.y)).r;
                n = lerp(n, lerp(0.5, n, 0.75), _DissolveDir);
                float e = lerp(saturate(_DissolveAmount * 1.45 - t * 0.45), saturate(_DissolveAmount * 1.9 - t * 0.9), _DissolveDir) * 1.1;
                float keep = smoothstep(e - 0.08, e, n);
                float rim = (1 - smoothstep(e, e + 0.05, n)) * step(0.001, e) * keep;

                // 4. HDR boost of the bright parts only (white core, pink highlights, gold stars): min channel high = near-white core
                // (_BrightLo: C2 raises it 0.70 -> 0.76 = the flash ~15 % narrower)
                float bright = smoothstep(_BrightLo, 0.97, max(c.r, max(c.g, c.b))) * smoothstep(0.45, 0.85, min(c.r, min(c.g, c.b)) + 0.25);
                // plan C1 (bm01-ab-score-r3-pham-tan.txt §4): T01 energy flow scrolling along the arc INSIDE the painted body, alpha
                // _FlowAlpha (0.15-0.25), on the middle 65-80 % of the thickness, clipped by the sprite's own coverage (never over the sand)
                float bandV = saturate((rad - _RadIn) / (_RadOut - _RadIn));
                float bandMask = smoothstep(0.1, 0.25, bandV) * smoothstep(0.92, 0.78, bandV) * smoothstep(0.35, 0.8, c.a);
                float3 flow = tex2D(_FlowTex, float2(t * 1.5 + _FlowOffset + _Time.y * _FlowScroll, bandV)).rgb; // C4: offset driven from C# (speed changes)
                c.rgb = lerp(c.rgb, flow, _FlowAlpha * bandMask);

                float3 col = c.rgb * (1 + (_GlowIntensity + lead * 0.5) * bright) + _EdgeColor.rgb * rim * 0.45;

                return fixed4(col, c.a * swipe * keep);
            }
            ENDCG
        }
    }
}
