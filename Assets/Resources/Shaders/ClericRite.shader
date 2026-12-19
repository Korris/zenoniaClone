// Painted Cleric rites (ForestSpirit family, 19/12/2026): Divine Ascension's phoenix + lotus field (PhoenixRebirth.cs) and
// Purification's holy bell + water + chains (HolyBellRite.cs). Quads come from ClericRiteQuads (uv0 = atlas + kind, uv1 = the quad's
// own 0..1 corners, colour = dissolve / glow / variant / opacity); the creatures are grid meshes bent here (ClericRiteArt.Creature).
Shader "ZenoniaProto/ClericRite"
{
    Properties { _MainTex ("Atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Clock;     // x: age s, y: s since the release beat, z: s since the end, w: gameplay radius / drawn pool radius
            float4 _Pose;      // phoenix: x wing fold (1 folded), y wing lift (rad), z head nod (rad), w tail swing | bell: w clapper lag (rad)
            float4 _Creature;  // x dissolve front (0..1 up the art), y glow wash, z opacity, w bell ring (mouth vibration)
            float4 _Main, _Second, _Third, _Edge;

            float2 turn(float2 p, float2 pivot, float a)
            {
                float s, c;
                sincos(a, s, c);
                p -= pivot;
                return pivot + float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            // Phoenix (phoenix-spread, 605 x 600 px): the wings fold in and lift, then beat round the shoulders; head nods; tail sways.
            float2 skinPhoenix(float2 p, float2 uv)
            {
                const float W = 605, H = 600;
                float t = _Clock.x;
                float rise = smoothstep(.36, .52, uv.y);
                float left = (1 - smoothstep(.33, .43, uv.x)) * rise, right = smoothstep(.66, .76, uv.x) * rise;
                float2 pl = float2(.41 * W, .6 * H), pr = float2(.69 * W, .61 * H);
                float fold = _Pose.x, lift = _Pose.y + .62 * fold;
                float2 squeeze = float2(lerp(1, .3, fold), lerp(1, .86, fold));
                float flutter = 5 * sin(t * 11 + p.x * .021) * (1 - fold);
                float2 l = turn(pl + (p - pl) * squeeze, pl, -lift * (.75 + .25 * saturate((pl.x - p.x) / 220)));
                float2 r = turn(pr + (p - pr) * squeeze, pr, lift * (.75 + .25 * saturate((p.x - pr.x) / 220)));
                l.y += flutter * saturate((pl.x - p.x) / 200);
                r.y += flutter * saturate((p.x - pr.x) / 200);
                float2 q = p;
                q = lerp(q, l, left);
                q = lerp(q, r, right);
                float head = smoothstep(.69, .76, uv.y) * (1 - left) * (1 - right);
                q = lerp(q, turn(q, float2(.54 * W, .68 * H), _Pose.z), head);
                float tail = 1 - smoothstep(.22, .46, uv.y);
                q.x += tail * (1 - uv.y / .46) * 26 * sin(t * 3.3 - uv.y * 6) * _Pose.w;
                q.y += tail * 6 * cos(t * 2.7 - uv.x * 5) * _Pose.w + 3 * sin(t * 4.1);
                return q;
            }

            // Holy bell (447 x 563 px, hangs from its crown): the mouth rings (breathes in and out), the clapper lags the swing.
            float2 skinBell(float2 p, float2 uv)
            {
                const float W = 447, H = 563;
                float2 pivot = float2(.75 * W, .88 * H), mouth = float2(.49 * W, .19 * H);
                float2 axis = normalize(mouth - pivot), side = float2(-axis.y, axis.x);
                float along = dot(p - pivot, axis) / length(mouth - pivot);
                float lip = smoothstep(.35, 1, along);
                float wobble = _Creature.w * sin(_Clock.x * 52) * lip;
                float2 q = p + side * dot(p - mouth, side) * wobble * .11 + axis * wobble * 7;
                float clapper = 1 - smoothstep(.55, 1, length((uv - float2(.46, .19)) / float2(.12, .17)));
                q = lerp(q, turn(q, float2(.52 * W, .37 * H), _Pose.w), clapper);
                return q;
            }

            struct V { float4 vertex : POSITION; float3 uv : TEXCOORD0; float2 local : TEXCOORD1; float4 color : COLOR; };
            struct F { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; float2 local : TEXCOORD1; float4 fx : TEXCOORD2; };

            F vert(V v)
            {
                F o;
                bool phoenix = abs(v.uv.z - 2) < .5, bell = abs(v.uv.z - 9) < .5;
                if (phoenix) v.vertex.xy = skinPhoenix(v.vertex.xy, v.local);
                if (bell) v.vertex.xy = skinBell(v.vertex.xy, v.local);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.local = v.local;
                o.fx = phoenix || bell ? float4(_Creature.x, _Creature.y, 0, _Creature.z) : v.color;
                return o;
            }

            float3 tint(float b) { return b < .5 ? lerp(_Main.rgb, _Second.rgb, b * 2) : lerp(_Second.rgb, _Third.rgb, b * 2 - 1); }

            #include "ClericRiteShapes.cginc"

            fixed4 frag(F i) : SV_Target
            {
                float kind = i.uv.z;
                float2 p = i.local * 2 - 1;
                if (kind > 8.5 || (kind > .5 && kind < 2.5)) return paintedArt(i.uv.xy, i.local, i.fx, kind > 1.5);
                if (kind > 7.5) return ring(p, i.fx);
                if (kind > 6.5) return droplet(p, i.fx);
                if (kind > 5.5) return feather(p, i.fx);
                if (kind > 4.5) return burst(p, i.fx);
                if (kind > 3.5) return sparkle(p, i.fx);
                if (kind > 2.5) return mote(p, i.fx);
                return pool(p, i.fx);
            }
            ENDCG
        }
    }
}
