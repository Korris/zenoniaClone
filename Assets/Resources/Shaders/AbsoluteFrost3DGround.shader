// Absolute Frost 3D ground decal (AbsoluteFrost3DGround; design docs/reference/vfx-hybrid-recipe/absolute-frost-3d-design-chatgpt.md E / F).
// ONE mesh lying on the ground (a polar grid conformed to the terrain height on a 3D map, flat elsewhere), uv0 = frame ground position / radius
// (-1..1). Layers composited here in one pass, premultiplied output (One, OneMinusSrcAlpha) so the alpha layers cover and the light layers add:
//  - frost layer (atlas cell A2) revealed from the centre out to _Frost (0..1 of the radius) with a ragged edge, alpha _FrostA;
//  - snowflake magic circle (A3), scale _CircleScale, turning _CircleRot (rad), alpha _CircleA (+ emissive on its bright lines);
//  - glowing ice fissures (A4) revealed out to _CrackR, alpha _CrackA, glow _CrackGlow;
//  - cold point light pool: (1 - r^2)^2 x _Light x #65DFFF added (the "dynamic light" tinting the ground; sprites are unlit);
//  - shockwaves 1 / 2: thin bright rings at radius _Shock.x / _Shock.z (0..1), alpha _Shock.y / _Shock.w;
//  - anticipation flicker _Pulse (cyan over the frozen area).
// No depth write / test: drawn in the ground FX band by sortingOrder (under every unit) like the 2D rings. Fade _Fade.
Shader "ZenoniaProto/AbsoluteFrost3DGround"
{
    Properties
    {
        _MainTex ("Ground atlas 2x2 (veins, frost, circle, cracks)", 2D) = "black" {}
        _Frost ("Frost reveal radius", Range(0, 1.2)) = 0
        _FrostA ("Frost alpha", Range(0, 1)) = 0
        _CircleA ("Circle alpha", Range(0, 1)) = 0
        _CircleRot ("Circle turn (rad)", Float) = 0
        _CircleScale ("Circle scale", Float) = 1
        _CrackR ("Crack reveal radius", Range(0, 1.2)) = 0
        _CrackA ("Crack alpha", Range(0, 1)) = 0
        _CrackGlow ("Crack glow", Float) = 0.25
        _Light ("Cold light pool", Float) = 0
        _LightColor ("Cold light colour", Color) = (0.396, 0.875, 1.0, 1)
        _Shock ("Shock 1 radius, alpha, shock 2 radius, alpha", Vector) = (0, 0, 0, 0)
        _Pulse ("Anticipation flicker", Float) = 0
        _Disc ("V7 blue light area alpha, rim alpha", Vector) = (0, 0, 0, 0)
        _Fade ("Fade", Range(0, 1)) = 1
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
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _LightColor, _Shock, _Disc;
            float _Frost, _FrostA, _CircleA, _CircleRot, _CircleScale, _CrackR, _CrackA, _CrackGlow, _Light, _Pulse, _Fade;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 g : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.g = v.uv;
                return o;
            }

            // cell 0..3 of the 2x2 atlas (row-major from the top), p in -1..1 of the cell
            float4 Cell(int cell, float2 p)
            {
                float2 uv = clamp(p * 0.5 + 0.5, 0.004, 0.996);
                float inside = step(max(abs(p.x), abs(p.y)), 1.0);
                float2 o = float2(cell == 1 || cell == 3 ? 0.5 : 0.0, cell >= 2 ? 0.0 : 0.5);
                return tex2D(_MainTex, o + uv * 0.5) * inside;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.g;
                float r = length(p);
                float ang = atan2(p.y, p.x);
                float rag = Hash(float2(floor(ang * 9.0), 3.0)) * 0.08 + Hash(float2(floor(ang * 23.0), 7.0)) * 0.05;

                float3 col = 0; float a = 0; float3 add = 0;
                // frost layer
                float4 f = Cell(1, p / 1.02);
                float reveal = 1.0 - smoothstep(_Frost - 0.12, _Frost, r + rag);
                float fa = f.a * _FrostA * reveal;
                col = f.rgb * fa; a = fa;
                // cracks over it
                float4 c = Cell(3, p / 0.96);
                float creveal = 1.0 - smoothstep(_CrackR - 0.1, _CrackR, r + rag * 0.5);
                float ca = c.a * _CrackA * creveal;
                col = c.rgb * 0.8 * ca + col * (1.0 - ca); a = ca + a * (1.0 - ca);   // review r3: deep-blue fissures +20 % contrast
                add += c.rgb * c.a * creveal * _CrackGlow * _CrackA;
                // magic circle (turning)
                float s = sin(_CircleRot), k = cos(_CircleRot);
                float2 q = float2(k * p.x - s * p.y, s * p.x + k * p.y) / max(0.05, _CircleScale * 0.97);
                float4 m = Cell(2, q);
                float ma = m.a * _CircleA;
                col = m.rgb * ma + col * (1.0 - ma); a = ma + a * (1.0 - ma);
                float bright = saturate((max(m.r, max(m.g, m.b)) - 0.75) * 4.0);
                add += _LightColor.rgb * bright * ma * 0.45;
                // cold light pool (the dynamic point light on the ground)
                float rp = r / 0.33; float pool = saturate(1.0 - rp * rp);                   // V6: soft aura 1.2-1.8 H under the centre
                add += _LightColor.rgb * pool * pool * _Light * 0.1;   // review r2: decal emission <= 0.15
                // shockwaves: thin bright rings
                float s1 = 1.0 - smoothstep(0.0, 0.05, abs(r - _Shock.x));
                float s2 = 1.0 - smoothstep(0.0, 0.028, abs(r - _Shock.z));                                   // V6: 0.10-0.16 H wide
                float s2e = 1.0 - smoothstep(0.0, 0.012, abs(r - _Shock.z - 0.02));                           // white-cyan leading edge
                add += (float3(0.65, 0.94, 1.0) * s1 * _Shock.y * 0.8 + (float3(0.271, 0.835, 1.0) * s2 + float3(0.647, 0.937, 1.0) * s2e) * _Shock.w) * step(r, 1.08);
                // V7 (ChatGPT approach review): a soft blue light AREA (#258FD9, alpha 0.18-0.28, covers) inside a bright rim (#A5E9FF 0.65-0.85)
                float disc = (1.0 - smoothstep(0.82, 0.98, r)) * (0.75 + 0.25 * (1.0 - r));
                float da = disc * _Disc.x;
                col = float3(0.145, 0.561, 0.851) * da + col * (1.0 - da); a = da + a * (1.0 - da);
                float rim = 1.0 - smoothstep(0.0, 0.03, abs(r - 0.97));
                float ra = rim * _Disc.y;
                col = float3(0.647, 0.914, 1.0) * ra + col * (1.0 - ra); a = ra + a * (1.0 - ra);
                add += float3(0.647, 0.914, 1.0) * ra * 0.35;
                // anticipation flicker over the frozen area
                add += _LightColor.rgb * _Pulse * reveal * 0.22;

                float fade = _Fade;
                return half4((col + add) * fade, a * fade);
            }
            ENDCG
        }
    }
    Fallback Off
}
