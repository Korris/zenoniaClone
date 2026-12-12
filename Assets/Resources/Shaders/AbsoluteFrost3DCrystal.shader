// Absolute Frost 3D crystal spikes (AbsoluteFrost3DCrystal + AbsoluteFrost3DSpikeMesh; design docs/reference/vfx-hybrid-recipe/absolute-frost-3d-design-chatgpt.md C).
// Built-in pipeline, gamma, transparent queue sorted with the sprites by sortingOrder, NO depth write / test (AbsoluteFrost3DSpace): a cluster's
// spikes are convex and appended back to front, faces turned away from the camera are dropped here (both windings drawn).
// Blue + white GLASS ICE (10/12 ice pass + V5 see-through glass, see the frag comments): facet shading from a fixed key light in frame space, white edges / frosted tip /
// snow foot, painted ice-surface texture (_VeinTex: ice-surface.png, else the A1 veins, else code noise) with a UV pushed by the facet normal
// (cheap fake refraction, no GrabPass), white specular + weak Fresnel, a white glint band sweeping up the spikes; dissolve tip -> foot with a
// bright edge (per spike group: colour.g = 1 breaks early with the shard burst).
// Growth: every spike scales from its own foot (uv1 = foot x, y, lead ms, height) on the ChatGPT keyframes, peak exactly at _T = 0 (hit 2).
// Premultiplied output (One, OneMinusSrcAlpha): body alpha _Alpha, emission adds on top.
Shader "ZenoniaProto/AbsoluteFrost3DCrystal"
{
    Properties
    {
        _VeinTex ("Interior veins (tileable)", 2D) = "gray" {}
        _VeinRect ("Vein cell in the atlas (x, y, w, h)", Vector) = (0, 0, 1, 1)
        _T ("ms since the peak (hit 2)", Float) = 0
        _Dissolve ("Dissolve (main spikes)", Range(0, 1)) = 0
        _Break ("Dissolve (early-break spikes)", Range(0, 1)) = 0
        _Emis ("Emission", Float) = 0.35
        _Fres ("Fresnel intensity", Float) = 0.85
        _Glint ("Glint band height (-1 off)", Float) = -1
        _Refract ("Fake refraction UV offset", Float) = 0.03
        _Alpha ("Body alpha", Range(0, 1)) = 1
        _Edge ("Additive edge light", Float) = 0.35
        _ViewL ("Toward the camera (frame space)", Vector) = (0, -0.71, -0.7, 0)
        _CamL ("Camera position (frame space), w = 1 perspective", Vector) = (0, 0, 0, 0)
        _KeyL ("Toward the key light (frame space)", Vector) = (-0.5, -0.2, -0.8, 0)
        _Dark ("Shadow face", Color) = (0.090, 0.310, 0.580, 1)
        _Body ("Body", Color) = (0.153, 0.553, 0.804, 1)
        _Light ("Light face", Color) = (0.271, 0.835, 1.0, 1)
        _Rim ("Fresnel rim", Color) = (0.647, 0.937, 1.0, 1)
        _High ("Highlight", Color) = (0.925, 0.980, 1.0, 1)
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

            sampler2D _VeinTex;
            float4 _VeinRect, _ViewL, _CamL, _KeyL, _Dark, _Body, _Light, _Rim, _High;
            float _T, _Dissolve, _Break, _Emis, _Fres, _Glint, _Refract, _Alpha, _Edge;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; float4 c : TEXCOORD3; };

            // ChatGPT keyframes (ms from the peak; Y refined by review r2): Y 0.03 / 0.08 / 0.30 / 0.52 / 0.80 / 1.00 / 0.94 / 0.98, X 0.45 / 0.70 / 0.84 / 1.00
            float GrowY(float t)
            {
                if (t < -150.0) return 0.0;
                if (t < -60.0) return lerp(0.03, 0.08, (t + 150.0) / 90.0);
                // review r2: the force lands in the last 20 ms (740 0.08, 770 0.30, 780 0.52, 790 0.80, 800 1.00)
                if (t < -30.0) return lerp(0.08, 0.30, (t + 60.0) / 30.0);
                if (t < -20.0) return lerp(0.30, 0.52, (t + 30.0) / 10.0);
                if (t < -10.0) return lerp(0.52, 0.80, (t + 20.0) / 10.0);
                if (t < 0.0) return lerp(0.80, 1.0, (t + 10.0) / 10.0);
                if (t < 50.0) return lerp(1.0, 0.94, t / 50.0);
                if (t < 130.0) return lerp(0.94, 0.98, (t - 50.0) / 80.0);
                return 0.98;
            }
            float GrowX(float t)
            {
                if (t < -150.0) return 0.45;
                if (t < -60.0) return lerp(0.45, 0.70, (t + 150.0) / 90.0);
                if (t < -30.0) return lerp(0.70, 0.84, (t + 60.0) / 30.0);
                if (t < 0.0) return lerp(0.84, 1.0, (t + 30.0) / 30.0);
                return 1.0;
            }

            v2f vert(appdata v)
            {
                v2f o;
                float lead = max(60.0, v.uv1.z);
                float t = _T < 0.0 ? _T * 150.0 / lead : _T;      // every spike starts at its own lead, all peak at 0
                float gy = GrowY(t), gx = GrowX(t);
                float3 foot = float3(v.uv1.xy, 0.0);
                float3 rel = v.vertex.xyz - foot;
                rel.xy *= gx;
                rel.z *= gy;
                float3 p = foot + rel;
                o.pos = UnityObjectToClipPos(float4(p, 1.0));
                o.uv = v.uv;
                o.n = v.normal;
                o.p = p;
                o.c = v.color;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            // ICE material (user 10/12: "phải có xanh và trắng", ChatGPT recipe docs/reference/vfx-hybrid-recipe/absolute-frost-3d-ice-material-chatgpt.md):
            // 3-level facet shading dark #174F94 / mid #278DCD / light face #A5EFFF (cyan desaturated 15 %), a darker core in the thick middle,
            // white facet EDGES from the face-local uv (0.45), frosted white TIP (0.35-0.5), milky SNOW crust at the foot (0.65-0.75 up to ~0.2 H),
            // white cracks / milky clouds / bubbles from the painted ice-surface texture (0.22 / 0.12), sharp WHITE Blinn specular on lit faces
            // (power 60, 0.65), Fresnel now near-white and weak (power 5.2), emission a seasoning only (0.08 hold, ~0.7 peak). Opaque.
            static const float3 kDark = float3(0.090, 0.310, 0.580), kDarkFace = float3(0.145, 0.427, 0.647), kMid = float3(0.153, 0.553, 0.804), kLightFace = float3(0.647, 0.937, 1.0);
            static const float3 kWhite = float3(0.925, 0.980, 1.0), kSnow = float3(0.969, 0.992, 1.0);
            static const float kShoulder = 0.78;  // AbsoluteFrost3DSpikeMesh.TipStart: the last ring, the tip triangle above

            half4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.n);
                float3 V = _CamL.w > 0.5 ? normalize(_CamL.xyz - i.p) : normalize(_ViewL.xyz);
                float facing = dot(N, V);
                clip(facing + 0.02);                               // back faces: the front of the convex spike covers them

                float h = i.uv.y;
                float n = Hash(floor(i.uv * float2(9.0, 14.0)) + i.c.b * 37.0);
                // dissolve tip -> foot (group 1 = early break with the shards)
                float d = i.c.g > 0.5 ? _Break : _Dissolve;
                float cut = (1.0 - h) * 0.82 + n * 0.18 + 0.001;
                clip(cut - d * 1.02);
                float edgeBurn = d > 0.001 ? 1.0 - smoothstep(0.0, 0.05, cut - d * 1.02) : 0.0;

                // facet shading, 3 levels
                float3 L = normalize(_KeyL.xyz);
                float nl = saturate(dot(N, L) * 0.75 + 0.25);
                float3 col = lerp(kDarkFace, kMid, smoothstep(0.22, 0.45, nl));   // review r1: dark faces #256DA5 (not steel grey), #174F94 only in the core
                col = lerp(col, kLightFace, smoothstep(0.62, 0.86, nl));
                col = lerp(col, dot(col, float3(0.3, 0.59, 0.11)).xxx * float3(0.92, 0.98, 1.06), 0.15);
                col *= 0.94 + 0.12 * i.c.r;                        // per-spike value variation

                // face-local across coordinate (0 / 1 = the two edges), also on the tip triangle whose edges converge to the apex
                float s = saturate((h - kShoulder) / (1.0 - kShoulder));
                float uN = (i.uv.x - 0.5 * s) / max(1.0 - s, 0.04);
                float edgeD = min(uN, 1.0 - uN);
                float core = saturate(1.0 - abs(uN - 0.5) * 2.0) * smoothstep(0.15, 0.4, h) * (1.0 - smoothstep(0.55, 0.8, h));
                col = lerp(col, kDark, core * 0.22);               // thick middle reads deeper blue

                // painted ice surface: white cracks, milky clouds, bubbles (world-ish mapping: every face differs)
                float2 vuv = float2(i.p.x + i.p.y, -i.p.z) * 0.035 + N.xy * (_Refract * 0.5) + float2(sin(_Time.y * 1.3 + i.p.z * 0.2), 0.0) * _Refract * 0.3 + i.c.b;   // V6 fake distortion 0.008-0.015
                vuv = _VeinRect.xy + frac(vuv) * _VeinRect.zw;
                float lum = dot(tex2D(_VeinTex, vuv).rgb, float3(0.3, 0.59, 0.11));
                float crack = smoothstep(0.74, 0.88, lum), milky = smoothstep(0.64, 0.8, lum);   // ice-surface.png: median luma 0.63, cracks ~top 10 %

                float wv = 0.85 + 0.3 * i.c.r;                       // review r1: white coverage +-15 % per spike
                float baseM = 1.0 - smoothstep(0.08, 0.18 + n * 0.06, h);
                float tipM = smoothstep(0.70, 0.94, h + (n - 0.5) * 0.15);
                col = lerp(col, kWhite, crack * 0.42 * (1.0 - baseM));   // review r1: 0.22 did not read at game size
                col = lerp(col, kWhite, milky * 0.25 * saturate(baseM + tipM + 0.4));
                col = lerp(col, kWhite, saturate(tipM * (0.6 + 0.1 * milky) * wv));   // frosted tip (review r1: 0.65)
                col = lerp(col, kSnow, saturate(baseM * (0.55 + 0.1 * milky) * wv));  // snow crust on the foot (0.60)
                // V6 GLASS PLATES (user: "chưa có độ trong giống trong hình tui chụp"; ChatGPT "Glass Shard Ice"): the body is nearly clear
                // (alpha body 0.21, dark 0.29, lit 0.23, tip 0.45, foot 0.34, veins / cracks 0.5); what reads is ADDITIVE light: a 2-band edge
                // (outer #ECFAFF 5.5 % + inner #A5EFFF), 1-2 slightly wavy face veins, a soft inner glow from the face centre (#7FDFFF + white
                // core, _Emis 0.12 / 0.33 peak), weak Fresnel (power 6), white spec; the vein texture UV wobbles 0.008-0.015 (fake distortion)
                float edgeOut = (1.0 - smoothstep(0.0, 0.055, edgeD)) * (0.85 + 0.15 * n);
                float edgeIn = (1.0 - smoothstep(0.04, 0.12, edgeD)) * (1.0 - edgeOut);
                float vein = 1.0 - smoothstep(0.0, 0.022, abs(uN - 0.5 - 0.14 * sin(h * 7.0 + i.c.b * 20.0)));
                vein = max(vein, (1.0 - smoothstep(0.0, 0.018, abs(uN - 0.28 - 0.08 * sin(h * 9.0 + i.c.r * 13.0)))) * step(0.5, i.c.r));
                vein *= smoothstep(0.05, 0.2, h) * (1.0 - tipM);
                float lit = smoothstep(0.62, 0.86, nl), darkW = 1.0 - smoothstep(0.22, 0.45, nl);
                float ga = lerp(0.21, 0.29, darkW);
                ga = lerp(ga, 0.23, lit);
                ga = lerp(ga, 0.5, max(crack * 0.7, vein * 0.8) * (1.0 - baseM));
                ga = lerp(ga, 0.45, saturate(tipM * wv));
                ga = lerp(ga, 0.34, saturate(baseM * wv));
                ga = max(ga, edgeOut * 0.55);

                float3 Hh = normalize(L + V);
                float spec = pow(saturate(dot(N, Hh)), 64.0) * 0.5 * smoothstep(0.55, 0.9, nl);
                float fres = pow(saturate(1.0 - facing), 6.0) * _Fres;
                float glowM = saturate(1.0 - abs(uN - 0.5) * 2.0 / 0.55) * smoothstep(0.05, 0.35, h);   // centre 55 % of the face
                float3 emis = kWhite * spec + kWhite * fres
                            + (kWhite * edgeOut + float3(0.647, 0.937, 1.0) * edgeIn * 0.6) * _Edge
                            + float3(0.874, 0.969, 1.0) * vein * 0.38
                            + lerp(float3(0.498, 0.875, 1.0), kWhite, glowM * glowM) * glowM * _Emis;
                if (_Glint > -0.5)
                {
                    float band = 1.0 - smoothstep(0.0, 0.032, abs(h + i.uv.x * 0.25 - _Glint));
                    emis += float3(1.0, 1.0, 1.0) * 0.35 * band;
                }
                emis += _Rim.rgb * 1.4 * edgeBurn;

                float a = ga * _Alpha;                             // _Alpha = fade in
                return half4(col * a + emis * _Alpha, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
