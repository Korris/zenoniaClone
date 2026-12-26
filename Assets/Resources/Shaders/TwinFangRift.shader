// Warrior Twin Fang V2 "Song Trảm Xé Không Gian" (21/12/2026, concept docs/reference/warrior-twin-fang/twin-fang-v2-concept-user.png).
// One quad per cut, driven by TwinFangRiftFx.cs (MaterialPropertyBlock). RIFT: a torn crack along the quad's length (uv.x 0..1), lens-shaped with jagged edges, opening as the cut passes (_P.y reveal),
//          a galaxy inside (procedural nebula + stars + a small spiral galaxy, or _Nebula when assigned) and a flickering energy rim (_Rim).
// Premultiplied output (Blend One OneMinusSrcAlpha): the galaxy / core is alpha-blended, the rims and glows add light on top.
Shader "ZenoniaProto/TwinFangRift"
{
    Properties { _Nebula ("Nebula (optional)", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Nebula;
            float4 _P;      // x open (0..1), y reveal (0..1 along the cut), z alpha, w time s
            float4 _Rim;    // rim colour (rgb), w = rim brightness
            float4 _Rim2;   // second accent (rgb), w = 1 when _Nebula is assigned
            float _Kind, _Seed;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p) { float s = 0, a = .5; for (int i = 0; i < 4; i++) { s += a * noise(p); p = p * 2.03 + 17.1; a *= .5; } return s; }

            // Deep-space colour at p (any scale): purple / blue nebula clouds, pink wisps, twinkling stars, a small spiral galaxy.
            float3 space(float2 p, float t)
            {
                float n = fbm(p * 1.6 + float2(t * .06, _Seed));
                float m = fbm(p * 3.1 - float2(_Seed, t * .04));
                float3 c = lerp(float3(.015, .005, .05), float3(.17, .05, .36), smoothstep(.3, .8, n));
                c = lerp(c, float3(.08, .2, .62), smoothstep(.6, .9, m) * .7);
                c += float3(.6, .2, .65) * pow(saturate(n * m * 2.1 - .45), 2) * .5;
                float2 g = p * 9;
                float st = hash(floor(g) + _Seed);
                float tw = .6 + .4 * sin(t * 7 + st * 40);
                c += step(.965, st) * smoothstep(.45, .0, length(frac(g) - .5)) * tw * float3(1, .95, .9) * 1.6;
                float2 q = p - float2(.6, .05);                            // a small spiral galaxy
                float r = length(q * float2(1, 1.8)), a = atan2(q.y * 1.8, q.x);
                float arm = pow(saturate(.5 + .5 * sin(a * 2 + log(r + .02) * 5 - t * .8)), 4) * smoothstep(.45, .03, r);
                c += float3(.85, .6, 1) * arm * .45 + float3(1, .9, .95) * smoothstep(.05, 0, r) * .8;
                return c;
            }

            float4 rift(float2 uv)
            {
                float t = _P.w, open = _P.x, reveal = _P.y, alpha = _P.z;
                float x = uv.x, y = uv.y * 2 - 1;
                float body = pow(saturate(sin(3.14159 * x)), .6);
                float jag = (noise(float2(x * 26 + _Seed, t * 3)) - .5) * .45 + (noise(float2(x * 70, _Seed)) - .5) * .25;
                float w = open * body * (1 + jag * .55) * .82;
                float shown = smoothstep(reveal + .02, reveal - .03, x);           // only the part the blade has passed
                float d = abs(y) - w;                                                // < 0 inside the crack
                float inside = smoothstep(.02, -.05, d) * shown * step(.001, open);
                float3 sky;
                if (_Rim2.w > .5)
                {   // painted galaxy (ChatGPT, tiles horizontally): drifts slowly along the cut, a little parallax between 2 samples for depth
                    float2 q = float2(frac(x * .9 + t * .025 + _Seed), y * .42 + .5);
                    sky = tex2D(_Nebula, q).rgb;
                    sky = lerp(sky, tex2D(_Nebula, float2(frac(q.x * 1.7 + .37 + t * .05), q.y * .8 + .1)).rgb, .25);
                    float2 g = float2(x * 40, y * 6);                               // a few extra twinkles over the paint
                    float st = hash(floor(g) + _Seed);
                    sky += step(.985, st) * smoothstep(.4, 0, length(frac(g) - .5)) * (.5 + .5 * sin(t * 8 + st * 50)) * .8;
                }
                else sky = space(float2(x * 3.2, y * .9), t);
                float flick = .75 + .5 * noise(float2(x * 40 - t * 20, _Seed));
                float rim = exp(-abs(d) * 34) * flick * shown * step(.001, open);
                float glow = step(0, d) * exp(-d * 7) * .5 * shown * open;
                float tip = smoothstep(.06, 0, abs(x - reveal)) * smoothstep(.35, 0, abs(y)) * step(reveal, .995) * step(.005, reveal);
                float3 rimC = _Rim.rgb * _Rim.w;
                float3 col = sky * inside + rimC * (rim * 1.6 + glow) + lerp(rimC, float3(1, 1, 1), .6) * tip * 2.2;
                col += float3(1, 1, 1) * exp(-abs(d) * 110) * shown * step(.001, open) * .5;  // hot white core of the edge
                return float4(col * alpha, inside * .96 * alpha);
            }

            float4 frag(v2f i) : SV_Target { return rift(i.uv); }
            ENDCG
        }
    }
}
