// Cryo Punch V2 flying fist drawn as Absolute Frost PAINTED GLASS (10/12/2026 test, user: "cái đấm xài shader glass cho giống skill Absolute Frost
// thử xem"; switch DevStartConfig.CryoFistGlass, dev-start cryoFistStyle / --cryo-fist glass|hybrid). Same see-through math as Absolute Frost 3D
// V7.3 (PaintedGlass.cginc: alpha from the PAINTED colour, inner light on the bright cyan, white facet light, lit upper-left rim) plus the
// AF crystal's core glow and an (off by default) inner light pulse. ChatGPT warned a glass fist gets lost on snow / sand (basic-attack test 10/12: deep faces read as
// "blue-black stone / metal", pale faces vanish), so like that boost:
//  - _MinAlpha floor on the painted alpha (pale faces stay solid enough to read the silhouette in a 0.15-0.3 s flight),
//  - the painted dark outline stays nearly opaque (_OutlineAlpha), colour a little richer (_Sat): the snow capture washed it to a white ghost,
//  - _DeepLift mixes the deep-blue faces toward cyan (no dark stone look),
//  - brighter lit rim (_EdgeEmis) + a thin deep-blue rim on the shadow side (_EdgeDark) so the shape reads on white snow.
// Usable on a ClericLightFx / LightSkillAssets quad: cell uv through _MainTex_ST, per-renderer _Fade / _Dissolve. Premultiplied, no depth.
// PaintedGlass.cginc stays untouched (Absolute Frost 3D is approved).
Shader "ZenoniaProto/HybridFxGlassFist"
{
    Properties
    {
        _MainTex ("Painted sprite (RGBA)", 2D) = "white" {}
        _AlphaMul ("Painted alpha x", Float) = 1
        _MinAlpha ("Painted alpha floor", Float) = 0.78
        _LightAlpha ("Light facet alpha", Float) = 0.68
        _DarkAlpha ("Dark facet alpha", Float) = 0.88
        _WhiteAlpha ("White reflection alpha", Float) = 0.78
        _Contrast ("Colour contrast x", Float) = 1.1
        _DeepLift ("Deep faces -> cyan", Range(0, 1)) = 0.24
        _OutlineAlpha ("Painted outline alpha", Float) = 0.95
        _Sat ("Colour saturation x", Float) = 1.2
        _LiftColor ("Lift colour", Color) = (0.42, 0.80, 1.0, 1)
        _Emis ("Inner light", Float) = 0.22
        _Pulse ("Inner light pulse (+/- x)", Float) = 0
        _PulseHz ("Pulse per second", Float) = 7
        _Core ("Core glow", Float) = 0.1
        _WhiteEmis ("White facet light", Float) = 0.15
        _EdgeEmis ("Lit rim", Float) = 0.5
        _EdgeDark ("Shadow-side rim", Range(0, 1)) = 0.55
        _EdgeColor ("Shadow-side rim colour", Color) = (0.11, 0.36, 0.66, 1)
        _GlowColor ("Inner light colour", Color) = (0.396, 0.851, 1.0, 1)
        _CoreColor ("Core glow colour", Color) = (0.698, 0.933, 1.0, 1)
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
            float4 _MainTex_ST, _GlowColor, _CoreColor, _LiftColor, _EdgeColor;
            float _AlphaMul, _MinAlpha, _LightAlpha, _DarkAlpha, _WhiteAlpha, _Contrast, _OutlineAlpha, _Sat, _DeepLift, _Emis, _Pulse, _PulseHz, _Core, _WhiteEmis, _EdgeEmis, _EdgeDark, _Fade, _Dissolve;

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
                float lum = dot(t.rgb, float3(0.3, 0.59, 0.11));
                // r1 capture on snow: the painted dark-blue OUTLINE went see-through with the faces and the fist washed out to a white ghost.
                // The outline (darkest paint) stays nearly opaque and un-lifted; only the faces are glass.
                float outline = 1.0 - smoothstep(0.22, 0.4, lum);
                // ChatGPT glass review 10/12 (v1 7.1/10 "white ghost, no weight"): THICK crystal, not airy glass: dark facets 0.88, light 0.68,
                // white reflection 0.78, floor 0.78, outline 0.95 (the AF numbers 0.34 / 0.5 / 0.85 of PaintedGlassOf are for a slow, big crystal)
                float deep = 1.0 - smoothstep(0.42, 0.62, lum);
                float facet = lerp(lerp(_LightAlpha, _DarkAlpha, deep), _WhiteAlpha, m.white);
                float A = lerp(max(saturate(facet * _AlphaMul), _MinAlpha), _OutlineAlpha, outline) * t.a * k;
                // deep-blue faces lifted toward cyan (the glass basic-attack fist read as dark stone on sand), colour a little richer (snow greys it)
                float3 col = lerp(t.rgb, _LiftColor.rgb, deep * (1.0 - outline) * _DeepLift);
                col = saturate(lerp(lum.xxx, col, _Sat));
                col = saturate((col - 0.5) * _Contrast + 0.5);
                // shadow-side rim: every silhouette edge that is not the lit upper-left one gets a thin deep-blue line (reads on snow)
                float2 g = float2(ddx(t.a), ddy(t.a));
                float edge = saturate(length(g) * 2.5);
                float dark = edge * (1.0 - saturate(m.rim * 3.0)) * _EdgeDark;
                col = lerp(col, _EdgeColor.rgb, dark);
                // inner light pulse + soft core glow in the middle of the painting (AF crystal _Core)
                float pulse = 1.0 + _Pulse * sin(_Time.y * _PulseHz * 6.2832);
                float2 c = (i.q - 0.5) * float2(1.6, 2.2);
                float core = saturate(1.0 - dot(c, c));
                float3 emis = PaintedGlassLight(m, _GlowColor.rgb, _Emis * pulse, _WhiteEmis, _EdgeEmis) * max(t.a, m.rim)
                            + _CoreColor.rgb * core * core * _Core * t.a * pulse;
                emis *= k;
                float aOut = max(A, max(m.rim * 0.6 * k, dark * 0.85 * k));
                return half4(col * i.color.rgb * max(A, dark * 0.85 * k) + emis, aOut);
            }
            ENDCG
        }
    }
    Fallback Off
}
