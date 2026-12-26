// Warrior Twin Fang V4 step 3 "Lệch không gian" (21/12/2026, concept docs/reference/warrior-twin-fang/twin-fang-v3-concept-user.png):
// the X of the two cuts splits the picture behind it into four pieces that slide apart along the cut lines (the ground, props and monsters
// with them), a dark sliver of space shows in each gap, the cut edges glow gold / blue. GrabPass of what is already drawn; one quad over
// the X (TwinFangRiftFx). _LineA / _LineB = cut ends in the quad's uv (xy -> zw); _S: x slide (uv), y gap (uv), z alpha, w time.
Shader "ZenoniaProto/TwinFangShift"
{
    Properties { _Nebula ("Galaxy", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        GrabPass { "_TwinFangGrab" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _TwinFangGrab, _Nebula;
            float4 _LineA, _LineB, _S, _ColA, _ColB;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 grab : TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.grab = ComputeGrabScreenPos(o.pos);
                return o;
            }

            // signed side of the line, the unit direction along it, the 0..1 position along it
            void lineOf(float4 L, float2 uv, out float s, out float2 dir, out float along)
            {
                float2 d = L.zw - L.xy;
                float len = max(length(d), 1e-4);
                dir = d / len;
                float2 n = float2(-dir.y, dir.x);
                s = dot(uv - L.xy, n);
                along = dot(uv - L.xy, dir) / len;
            }

            float4 frag(v2f i) : SV_Target
            {
                float slide = _S.x, gap = _S.y, alpha = _S.z;
                float sa, sb, la, lb; float2 da, db;
                lineOf(_LineA, i.uv, sa, da, la);
                lineOf(_LineB, i.uv, sb, db, lb);
                // the region the cut reaches: fades out toward the quad edges so the slide blends into the untouched world
                float2 e = min(i.uv, 1 - i.uv);
                float region = smoothstep(0, .16, min(e.x, e.y));
                // each of the 4 pieces moves along both cuts, away from the other side
                float2 offUV = (da * sign(sa) + db * sign(sb)) * slide * region;
                // uv offset -> grab-texture offset (inverse of the uv derivatives)
                float2 g = i.grab.xy / i.grab.w;
                float2 gx = ddx(g), gy = ddy(g), ux = ddx(i.uv), uy = ddy(i.uv);
                float det = ux.x * uy.y - uy.x * ux.y;
                float2 sx = float2(uy.y, -ux.y) / det, sy = float2(-uy.x, ux.x) / det;   // screen steps per uv unit (x, y)
                float2 offG = gx * dot(float2(sx.x, sy.x), offUV) + gy * dot(float2(sx.y, sy.y), offUV);
                float3 col = tex2D(_TwinFangGrab, g - offG).rgb;
                // the gaps: a dark sliver of space with a few stars, edges glowing in the cut's colour
                float inA = smoothstep(gap, gap * .4, abs(sa)) * smoothstep(-.03, .04, la) * smoothstep(1.03, .96, la);
                float inB = smoothstep(gap, gap * .4, abs(sb)) * smoothstep(-.03, .04, lb) * smoothstep(1.03, .96, lb);
                float hole = saturate(max(inA, inB)) * region;
                float3 space = tex2D(_Nebula, float2(frac(i.uv.x * 1.3 + _S.w * .03), i.uv.y)).rgb * .8;
                col = lerp(col, space, hole);
                float edgeA = exp(-abs(abs(sa) - gap) / max(gap * .25, 1e-4)) * smoothstep(-.03, .04, la) * smoothstep(1.03, .96, la);
                float edgeB = exp(-abs(abs(sb) - gap) / max(gap * .25, 1e-4)) * smoothstep(-.03, .04, lb) * smoothstep(1.03, .96, lb);
                col += _ColA.rgb * edgeA * 1.4 * region + _ColB.rgb * edgeB * 1.4 * region;
                float shown = saturate(region * step(1e-4, slide + gap));
                return float4(col, shown * alpha);
            }
            ENDCG
        }
    }
}
