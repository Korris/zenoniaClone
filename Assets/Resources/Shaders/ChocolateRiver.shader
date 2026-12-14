// Sweet Citadel chocolate river surface (14/12/2026, living world plan section 2.1: thick slow chocolate, NOT the beach water recoloured).
// Mesh = the river's 'w' tiles (SweetChocolateRiver), vertices on tile corners in world units, over the painted river bed (layer L0).
//   TEXCOORD1.xy  flow direction (world, unit) at the vertex = tangent of the river centre line there (follows bends)
//   TEXCOORD2.x   distance to the bank in tiles (0 on the bank edge): fades the surface into the painted bank and drives the bank ripples
// Layers: L1 chocolate body (_FlowTex, scrolled downstream 0.035-0.055 UV/s), L2 sheen streaks (_HighTex, slower 0.018-0.028 UV/s, alpha 0.15-0.25,
// a 6-9 s swell), L3 noise distortion 0.008-0.015 UV + soft swirl alpha 0.10-0.18, L5 bank ripples every 3-4.5 s. The texture frame turns with the flow
// (v = downstream), so the painted north-south swirls run along every bend. Alpha blended, no glow: chocolate stays matte and heavy.
Shader "ZenoniaProto/ChocolateRiver"
{
    Properties
    {
        _FlowTex ("Chocolate surface (tileable, swirls along v)", 2D) = "white" {}
        _HighTex ("Sheen streaks (grey)", 2D) = "black" {}
        _NoiseTex ("Noise (grey, tileable)", 2D) = "grey" {}
        _Tint ("Body tint", Color) = (1, 1, 1, 1)
        _Sheen ("Sheen colour", Color) = (1, 0.86, 0.72, 1)
        _Repeat ("Tiles per texture repeat", Float) = 5
        _Speed ("Body flow (UV/s)", Float) = 0.045
        _SheenSpeed ("Sheen flow (UV/s)", Float) = 0.023
        _Distort ("Noise distortion (UV)", Float) = 0.012
        _SheenAlpha ("Sheen alpha", Float) = 0.2
        _SwirlAlpha ("Swirl alpha", Float) = 0.14
        _RippleAlpha ("Bank ripple alpha", Float) = 0.22
        _RipplePeriod ("Bank ripple period (s)", Float) = 3.75
        _Opacity ("Body opacity", Float) = 0.92
        _BankFade ("Bank fade (tiles)", Float) = 0.45
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _FlowTex, _HighTex, _NoiseTex;
            fixed4 _Tint, _Sheen;
            float _Repeat, _Speed, _SheenSpeed, _Distort, _SheenAlpha, _SwirlAlpha, _RippleAlpha, _RipplePeriod, _Opacity, _BankFade;

            struct appdata { float4 vertex : POSITION; float2 flow : TEXCOORD1; float2 bank : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float2 local : TEXCOORD0; float2 world : TEXCOORD1; float bank : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float2 t = v.vertex.xy / 16.0;                         // tiles
                float2 along = normalize(v.flow + float2(0, -1e-4));    // downstream
                float2 across = float2(-along.y, along.x);
                o.local = float2(dot(t, across), -dot(t, along)) / _Repeat;   // v grows upstream, so scrolling +v moves the picture downstream
                o.world = t / _Repeat;
                o.bank = v.bank.x;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                float n = tex2D(_NoiseTex, i.world * 0.6 + float2(0.013, -0.021) * t).r - 0.5;            // L3 distortion
                float n2 = tex2D(_NoiseTex, i.world * 0.35 + float2(-0.008, 0.011) * t + 0.37).r - 0.5;
                float2 d = float2(n, n2) * (_Distort * 2.0);
                fixed4 body = tex2D(_FlowTex, i.local + float2(0, _Speed * t) + d);                         // L1
                fixed3 c = body.rgb * _Tint.rgb;
                float big = tex2D(_NoiseTex, i.world * 0.09 + float2(0.004, -0.006) * t).r;                  // low-frequency light / dark (ChatGPT P1: no visible repeat)
                c *= 0.88 + 0.24 * big;
                float swell = 0.85 + 0.15 * sin(t * 6.2831853 / 7.5);                                     // 6-9 s big cycle
                float sheen = tex2D(_HighTex, i.local * float2(1.3, 0.8) + float2(0.21, _SheenSpeed * t) + d * 1.5).r;   // L2
                c = lerp(c, _Sheen.rgb, saturate(sheen * _SheenAlpha * swell));
                float swirl = smoothstep(0.08, 0.32, n2 + 0.12 * sin(t * 0.7 + i.world.y * 9.0));          // L3 soft lighter swirl
                c = lerp(c, c * 1.25 + 0.04, swirl * _SwirlAlpha);
                float shore = 1.0 - smoothstep(0.0, 1.3, i.bank);                                          // L5 bank ripples
                float ring = 0.5 + 0.5 * sin((i.bank * 2.4 - t / _RipplePeriod) * 6.2831853);
                c = lerp(c, _Sheen.rgb * 0.9, shore * smoothstep(0.6, 1.0, ring) * _RippleAlpha);
                float a = _Opacity * smoothstep(0.0, _BankFade, i.bank) * body.a;
                return fixed4(c, a);
            }
            ENDCG
        }
    }
}
