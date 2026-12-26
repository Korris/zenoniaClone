// BM02 Astral Lance (23/12/2026, Hybrid VFX): ONE shader for every painted piece of the lance (spear, tail, crescent, ring, impact star, particles).
// The painted PNG is the shape: plain alpha blending (SrcAlpha OneMinusSrcAlpha), texture RGB x vertex colour, colours never remapped.
// Motion comes only from values (drive per renderer with a MaterialPropertyBlock; particles use the defaults + vertex colour):
//  _Reveal    0 -> 1   shows the piece along its length u (0 = left edge of the texture): _RevDir +1 grows from the left (spear charge: tail ->
//                      tip), -1 grows from the right (tail: head first). Soft edge, so the painting appears instead of being wiped.
//  _Dissolve  0 -> 1   erodes with _NoiseTex, the LEFT end (the tail) goes first, then the rest, a thin cream rim on the eroding edge.
//  _Flash     0 ->     brightens only the already bright parts (cream core, white highlights) for the 25 ms hit flash; keep <= 1 (no white sand).
//  _FlowAlpha / _FlowOffset  a faint lilac energy streak scrolling along u INSIDE the painted coverage (offset accumulated in C#).
Shader "Zenonia/AstralLanceSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted sprite", 2D) = "white" {}
        _NoiseTex ("Dissolve noise (R)", 2D) = "gray" {}
        _Reveal ("Reveal", Range(0, 1)) = 1
        _RevDir ("Reveal direction (+1 from left, -1 from right)", Float) = 1
        _RevSoft ("Reveal edge softness", Range(0.02, 0.5)) = 0.18
        _Dissolve ("Dissolve (tail first)", Range(0, 1)) = 0
        _Flash ("Flash on bright parts", Range(0, 3)) = 0
        _FlowAlpha ("Energy flow alpha", Range(0, 0.6)) = 0
        _FlowOffset ("Energy flow offset (C#)", Float) = 0
        [HDR] _EdgeColor ("Dissolve rim colour", Color) = (1.0, 0.85, 1.0, 1)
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

            sampler2D _MainTex, _NoiseTex;
            float4 _EdgeColor;
            float _Reveal, _RevDir, _RevSoft, _Dissolve, _Flash, _FlowAlpha, _FlowOffset;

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
                float u = i.uv.x;
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;

                // reveal along the length (soft edge; at _Reveal = 1 the whole piece is fully visible)
                float edge = _RevDir >= 0 ? (_Reveal * (1 + _RevSoft) - u) : (u - (1 - _Reveal * (1 + _RevSoft)));
                float shown = saturate(edge / _RevSoft);

                // tail-first dissolve: u small erodes first; noise stretched along the length so the last strands trail off along the flight
                float n = tex2D(_NoiseTex, float2(u * 1.6 - _Dissolve * 0.25, i.uv.y * 3.2)).r;
                float e = (_Dissolve * 1.9 - u * 0.9) * 1.1;
                float keep = smoothstep(e - 0.08, e, n);
                float rim = (1 - smoothstep(e, e + 0.05, n)) * step(0.001, e) * keep;

                // energy flow: lilac streaks scrolling along u, only where the painting is solid
                float f = tex2D(_NoiseTex, float2(u * 1.3 + _FlowOffset, i.uv.y * 1.5)).r;
                float3 flowCol = float3(0.93, 0.80, 1.0);
                c.rgb = lerp(c.rgb, flowCol, _FlowAlpha * smoothstep(0.45, 0.8, f) * smoothstep(0.4, 0.85, c.a));

                float bright = smoothstep(0.78, 0.97, max(c.r, max(c.g, c.b))) * smoothstep(0.45, 0.85, min(c.r, min(c.g, c.b)) + 0.25);
                float3 col = c.rgb * (1 + _Flash * bright) + _EdgeColor.rgb * rim * 0.4;
                return fixed4(col, c.a * shown * keep);
            }
            ENDCG
        }
    }
}
