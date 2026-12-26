// BM05 Phase Step hybrid VFX (23/12/2026, plan 261223-0041-battlemage-hybrid-vfx): one alpha-blended shader for every painted piece
// (portal, ribbon, pillar, spiral) and for the hero afterimage. SHAPE + RGB = the painted sprite, never remapped; motion comes from values:
//   _Reveal   0 -> 1 uncovers the sprite along _Axis (0 = uv.x, the ribbon from tail to head; 1 = uv.y, the pillar / spiral from the base up);
//   _Dissolve 0 -> 1 erodes it with world-space noise; _DissolveAlong > 0 makes the erosion travel with the axis (tail / base first), so the
//             ribbon and pillar burn away in the direction of the motion; the afterimage uses 0 (plain noise);
//   _TintAmt  pulls the colour toward _TintColor keeping the sprite's own light / dark (the violet afterimage of the real hero sprite);
//   _Glow     small HDR lift of the already bright parts only (flash at the pillar's peak; keep it under 0.4, Bloom whitens the sand).
// Drive per element through its own Material (SpriteRenderer feeds _MainTex itself): BattlemagePhaseStepHybridFx.
Shader "Zenonia/PhaseStepSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted sprite", 2D) = "white" {}
        _NoiseTex ("Dissolve noise (R)", 2D) = "gray" {}
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Reveal ("Reveal along the axis", Range(0, 1)) = 1
        _Axis ("Reveal axis (0 uv.x, 1 uv.y)", Float) = 0
        _Soft ("Reveal edge softness", Range(0.01, 0.5)) = 0.15
        _Dissolve ("Dissolve amount", Range(0, 1)) = 0
        _DissolveAlong ("Dissolve travels along the axis", Range(0, 1)) = 0
        [HDR] _EdgeColor ("Dissolve edge colour", Color) = (1.0, 0.45, 1.3, 1)
        _TintColor ("Tint colour", Color) = (0.62, 0.38, 1, 1)
        _TintAmt ("Tint amount", Range(0, 1)) = 0
        _Glow ("Glow (bright parts)", Range(0, 1)) = 0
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
            float4 _EdgeColor, _TintColor;
            float _Alpha, _Reveal, _Axis, _Soft, _Dissolve, _DissolveAlong, _TintAmt, _Glow;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 wpos : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xy;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                float coord = lerp(i.uv.x, i.uv.y, _Axis);

                // reveal: soft head running along the axis (1 = fully shown, skipped so atlas uvs never clip a finished sprite)
                float rev = _Reveal >= 0.999 ? 1.0 : saturate((_Reveal * (1.0 + _Soft) - coord) / _Soft);

                // dissolve: noise in world space; with _DissolveAlong the low-coord end (tail / base) erodes first
                float n = tex2D(_NoiseTex, i.wpos * 0.045).r;
                float e = saturate(_Dissolve * (1.0 + 0.8 * _DissolveAlong) - coord * 0.8 * _DissolveAlong) * 1.12;
                float keep = smoothstep(e - 0.08, e, n);
                float rim = (1.0 - smoothstep(e, e + 0.05, n)) * step(0.001, e) * keep;

                // afterimage tint: keeps the sprite's own light / dark
                float l = dot(c.rgb, float3(0.3, 0.59, 0.11));
                c.rgb = lerp(c.rgb, _TintColor.rgb * (0.55 + 0.9 * l), _TintAmt);

                float bright = smoothstep(0.7, 0.97, max(c.r, max(c.g, c.b)));
                float3 col = c.rgb * (1.0 + _Glow * bright) + _EdgeColor.rgb * rim * 0.35;
                return fixed4(col, c.a * rev * keep * _Alpha);
            }
            ENDCG
        }
    }
}
