// Painted-map sprite (ground chunks + occluder pieces) with the per-map atmosphere grade (11/12/2026): saturation / contrast about a pivot,
// and an optional canopy sway that leans the TOP of a piece sideways (weight 0 below _SwayStart of the piece height, so the trunk base never moves).
// Same blend as Sprites/Default (premultiplied output), vertex colour = SpriteRenderer.color (the occluder fade writes it).
// _SwayH (piece height, units) and _SwayPhase / _SwayPeriod are set per renderer through a MaterialPropertyBlock; batching is off so object space is per piece.
Shader "ZenoniaProto/AtmosphereMapSprite"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Saturation ("Saturation", Float) = 1
        _Contrast ("Contrast", Float) = 1
        _Pivot ("Contrast pivot", Float) = 0.45
        _Exposure ("Exposure multiplier", Float) = 1
        _HiComp ("Highlight compression", Float) = 0
        _YellowSat ("Yellow saturation", Float) = 1
        _GreenSat ("Green saturation", Float) = 1
        _OrangeSat ("Orange saturation", Float) = 1
        _RedSat ("Red saturation", Float) = 1
        _BlueSat ("Blue saturation", Float) = 1
        _CyanSat ("Cyan saturation", Float) = 1
        _UvPerUnit ("UV per world unit (ground chunk)", Vector) = (0,0,0,0)
        _WarmColor ("Fire warm colour", Color) = (1,0.77,0.55,1)
        _Ambient ("Indoor ambient multiplier", Color) = (1,1,1,1)
        _EmTex ("Emissive mask (R face / G glyph)", 2D) = "black" {}
        _EmColor ("Emissive colour", Color) = (1,1,1,1)
        _EmAmt ("Emissive amount R", Float) = 0
        _EmAmt2 ("Emissive amount G", Float) = 0
        _EmGain ("Emissive gain", Float) = 1
        _EmLit ("Emissive 1 = mix colour in, 0 = headroom add", Float) = 0
        _WarmDirX ("Prop light response: direction to the source (-1..1)", Float) = 0
        _WarmHalfW ("Prop light response: half width (0 = old low-body mask)", Float) = 0
        _WarmBright ("Warm brightness gain", Float) = 0.6
        _WarmStrength ("Fire warm strength", Float) = 0
        _SwayAmp ("Sway (tan of angle)", Float) = 0
        _SwayStart ("Sway start fraction", Float) = 0.35
        _SwayH ("Piece height", Float) = 1
        _SwayPhase ("Sway phase", Float) = 0
        _SwayPeriod ("Sway period", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ GD_HEAT_HAZE   // heat haze variant: only the small local quads over the haze regions use it, the map itself runs the plain variant
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float _AtmGust, _AtmSway;
            fixed4 _WarmColor, _Ambient, _EmColor; float _WarmStrength, _WarmBright, _WarmDirX, _WarmHalfW, _EmAmt, _EmAmt2, _EmGain, _EmLit; sampler2D _EmTex;
            float Prof(float h) { h = saturate(h); return h < 0.25 ? lerp(0.8, 1.0, h / 0.25) : h < 0.5 ? lerp(1.0, 0.85, (h - 0.25) / 0.25) : h < 0.75 ? lerp(0.85, 0.55, (h - 0.5) / 0.25) : lerp(0.55, 0.3, (h - 0.75) / 0.25); }   // campfire light on a prop: low branches / trunk only (weight falls with height)
            // heat haze (V1 desert): up to two regions displace the MAP picture (ground only: _UvPerUnit > 0). Set by MapHeatHaze each frame.
            float4 _UvPerUnit;
            float _HazeN;
            float4 _HazeClamp;          // total displacement limit in reference px (x, y): two overlapping regions never exceed it
            float4 _Haze0, _Haze1;      // centre xy, half size zw (world units)
            float4 _HazeP0, _HazeP1;    // gain, gamma, weight x intensity, unused
            float4 _HazeM0, _HazeM1;    // max displacement x / y (reference px), unused
            sampler2D _HazeTex0, _HazeTex1;
            float _Saturation, _Contrast, _Pivot, _Exposure, _HiComp, _YellowSat, _GreenSat, _OrangeSat, _RedSat, _BlueSat, _CyanSat, _SwayAmp, _SwayStart, _SwayH, _SwayPhase, _SwayPeriod;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 wp : TEXCOORD1; float hy : TEXCOORD2; float lx : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                float4 p = v.vertex;
                if (_SwayAmp > 0 && _AtmSway > 0.5)
                {
                    float w = saturate((p.y / max(_SwayH, 0.001) - _SwayStart) / max(1 - _SwayStart, 0.001));
                    float ph = _Time.y * 6.2831853 / max(_SwayPeriod, 0.1) + _SwayPhase;
                    float wave = sin(ph) + 0.2 * sin(ph * 2.2 + 1.3);              // main + secondary wave (weight 0.2)
                    p.x += wave * _SwayAmp * (1 + 0.7 * _AtmGust) * _SwayH * w * w; // gust: x1.7
                }
#if defined(GD_HEAT_HAZE)
                o.wp = mul(unity_ObjectToWorld, p).xy;
#else
                o.wp = 0;
#endif
                o.hy = v.vertex.y / max(_SwayH, 0.001);
                o.lx = v.vertex.x / max(_WarmHalfW, 0.001);
                o.pos = UnityObjectToClipPos(p);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            // hue in turns (0 = red, 1/6 = yellow, 1/3 = green), plain RGB -> hue
            float Hue(float3 c)
            {
                float mx = max(c.r, max(c.g, c.b)), d = mx - min(c.r, min(c.g, c.b));
                if (d < 1e-4) return 0;
                float h = mx == c.r ? fmod((c.g - c.b) / d + 6, 6) : mx == c.g ? (c.b - c.r) / d + 2 : (c.r - c.g) / d + 4;
                return h / 6;
            }

#if defined(GD_HEAT_HAZE)
            // displacement (map UV units) of one haze region at world point wp; spec 3.4 wave formula in reference pixels (0.3 world units per 720p px)
            float2 Heat(float2 wp, float4 reg, float4 par, float4 mx, sampler2D tex)
            {
                float2 q = (wp - reg.xy) / max(reg.zw, 0.001) * 0.5 + 0.5;            // 0..1 inside the region
                if (q.x < 0 || q.x > 1 || q.y < 0 || q.y > 1) return 0;
                float edge = smoothstep(0, 0.2, q.x) * smoothstep(0, 0.2, 1 - q.x) * smoothstep(0, 0.2, q.y) * smoothstep(0, 0.2, 1 - q.y);   // soft border ~20 %
                float m = pow(saturate(tex2Dlod(tex, float4(q, 0, 0)).r * par.x), par.y) * par.z * edge;
                float2 p = wp / 0.3;
                float t = _Time.y;
                float w1 = sin((p.y + t * 18.0) * 0.08976 + p.x * 0.025), w2 = sin((p.y + t * 11.0) * 0.17952 - p.x * 0.04 + 1.7);
                float2 offPx = float2((w1 * 0.7 + w2 * 0.3) * mx.x, sin(p.x * 0.10 + t * 1.5) * mx.y) * m;
                return offPx * 0.3 * _UvPerUnit.xy;
            }

#endif

            half4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
#if defined(GD_HEAT_HAZE)
                if (_UvPerUnit.x > 0 && _HazeN > 0.5)
                {
                    float2 disp = Heat(i.wp, _Haze0, _HazeP0, _HazeM0, _HazeTex0);
                    if (_HazeN > 1.5) disp += Heat(i.wp, _Haze1, _HazeP1, _HazeM1, _HazeTex1);
                    float2 lim = _HazeClamp.xy * 0.3 * _UvPerUnit.xy;
                    uv = clamp(uv + clamp(disp, -lim, lim), 0.0005, 0.9995);
                }
#endif
                half4 c = tex2D(_MainTex, uv);
                c.rgb *= _Exposure;
                float g = dot(c.rgb, float3(0.299, 0.587, 0.114));
                float h = Hue(c.rgb);
                float wY = smoothstep(0.08, 0.12, h) * (1 - smoothstep(0.16, 0.21, h));   // yellow band ~ 30-70 deg
                float wG = smoothstep(0.19, 0.23, h) * (1 - smoothstep(0.40, 0.45, h));   // green band ~ 70-155 deg
                float hr = min(h, 1 - h);
                float wR = 1 - smoothstep(0.02, 0.06, hr);                                   // red ~ -20..+20 deg
                float wO = smoothstep(0.03, 0.06, h) * (1 - smoothstep(0.09, 0.12, h));       // orange ~ 20-40 deg
                float sat = _Saturation * lerp(1, _YellowSat, wY) * lerp(1, _GreenSat, wG) * lerp(1, _OrangeSat, wO) * lerp(1, _RedSat, wR)
                          * lerp(1, _BlueSat, smoothstep(0.56, 0.60, h) * (1 - smoothstep(0.69, 0.74, h))) * lerp(1, _CyanSat, smoothstep(0.44, 0.48, h) * (1 - smoothstep(0.55, 0.59, h)));
                c.rgb = lerp(g.xxx, c.rgb, sat);
                c.rgb = (c.rgb - _Pivot) * _Contrast + _Pivot;
                float l = dot(c.rgb, float3(0.299, 0.587, 0.114));
                float nl = l - max(0, l - 0.7) * _HiComp * 2;                              // compress highlights above 0.7
                c.rgb *= nl / max(l, 0.001);
                // prop light response: V1.1 (dungeon) = soft height profile x facing the source (far side 25 %); old = low body only (campfire)
                float prof = _WarmHalfW > 0 ? Prof(i.hy) * lerp(0.25, 1.0, saturate(0.5 + 0.5 * clamp(i.lx * _WarmDirX * 1.5, -1, 1))) : saturate(1 - i.hy * 1.6);
                float ww = _WarmStrength * prof;
                c.rgb *= lerp(float3(1, 1, 1), _WarmColor.rgb, ww) * (1 + _WarmBright * ww);
                c.rgb *= _Ambient.rgb;                                                     // dungeon indoor ambient (map art only)
                if (_EmAmt + _EmAmt2 > 0)   // emissive of a light-source prop, after the ambient so it is never dulled twice
                {
                    half4 em = tex2D(_EmTex, i.uv); float a = saturate(em.r * _EmAmt + em.g * _EmAmt2); float3 e = _EmColor.rgb * _EmGain;
                    c.rgb = _EmLit > 0.5 ? lerp(c.rgb, e, a) : c.rgb + e * a * saturate(1 - c.rgb);
                }
                c *= i.color;
                c.rgb = saturate(c.rgb) * c.a;
                return c;
            }
            ENDCG
        }
    }
}
