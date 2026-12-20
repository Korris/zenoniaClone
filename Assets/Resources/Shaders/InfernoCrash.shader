// Warrior ultimate INFERNO CRASH V3.0 "Cinematic Fire" (19/12/2026, ChatGPT guide docs/reference/inferno-crash-v2/inferno-crash-v3-guide-chatgpt.txt + paint-overs).
// Rules dropped by the user: only the look matters. Premultiplied blend (Blend One OneMinusSrcAlpha): rgb carries the translucent flame body (colour * alpha)
// PLUS an additive HDR core (values above 1, the camera is HDR and BloomLite blooms them), alpha is the body only, so the same pass gives the red-orange
// body that reads on white snow AND the white-hot glow. Everything is procedural (no painted flame stickers):
//   1 painted piece (debris / smoke from the atlas)   3 ember / long spark (stretched by the quad)   7 flame slash arc   8 shock ring
//   9 molten cracks   10 fire-rune ring   11 scorch band   12 impact flash   13 trail ribbon (mesh)   14 ring of swirling flame curtains (back / front)
//   15 radial starburst   16 warm light pool   17 curling flame wisp
Shader "ZenoniaProto/InfernoCrash"
{
    Properties { _MainTex ("Atlas", 2D) = "white" {} }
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
            sampler2D _MainTex;
            float4 _Clock; // x: age s
            float4 _Geo;   // flame ring: x ring radius, y ground squash, z max height (units), w quad half width (units)
            float4 _Geo2;  // flame ring: x quad half height, y quad centre above the ring centre (units)
            float4 _Fire;  // flame ring: x height grow 0..1, y emission power (HDR), z surge wash, w ms since the finale

            static const float3 CORE = float3(1.0, 0.992, 0.914);     // #FFFDE9
            static const float3 YEL  = float3(1.0, 0.827, 0.365);     // #FFD35D
            static const float3 ORNG = float3(1.0, 0.549, 0.141);     // #FF8C24
            static const float3 RED  = float3(0.953, 0.267, 0.098);   // #F34419
            static const float3 DEEP = float3(0.557, 0.153, 0.110);   // #8E271C

            struct V { float4 vertex : POSITION; float3 uv : TEXCOORD0; float2 local : TEXCOORD1; float4 color : COLOR; };
            struct F { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; float2 local : TEXCOORD1; float4 fx : TEXCOORD2; };

            F vert(V v)
            {
                F o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv; o.local = v.local; o.fx = v.color;
                return o;
            }

            float sq(float x) { return x * x; }
            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }
            float fbm(float2 p) { return .52 * vnoise(p) + .3 * vnoise(p * 2.1 + 7.3) + .18 * vnoise(p * 4.3 + 3.1); }

            // Body colour of a flame at heat 0 (deep red edge) .. 1 (yellow); the white core is added separately (additive, HDR)
            float3 body(float heat)
            {
                heat = saturate(heat);
                if (heat < .5) return lerp(DEEP, RED, heat * 2);
                return lerp(RED, lerp(ORNG, YEL, saturate(heat * 2 - 1.4)), saturate((heat - .5) * 2.2));
            }

            // Premultiplied output: translucent body + additive HDR core
            float4 fire(float heat, float a, float coreMask, float power)
            {
                float3 b = body(heat) * a;
                float3 add = CORE * coreMask * a * power + YEL * coreMask * a * power * .25;
                return float4(b + add, a);
            }

            // Ring of swirling flame curtains standing on the 3-tile circle: tall at the back, low in front (fx.z = 1 front layer). Every pixel is mapped back
            // to the ground ellipse (front / back arc) it could belong to, its height above the ground gives s = 0..1 up the flame, and thin curling filaments
            // (ridged noise, leaning along the swirl as they rise) make the wispy tongues. Sectors die one after another after the finale.
            float4 ringfire(float2 p, float4 fx)
            {
                float t = _Clock.x, R = _Geo.x, sqz = _Geo.y, Hmax = _Geo.z;
                float wx = p.x * _Geo.w, wy = p.y * _Geo2.x + _Geo2.y;
                float cx = wx / R;
                if (abs(cx) >= .999) return float4(0, 0, 0, 0);
                float front = fx.z, sn = sqrt(1 - cx * cx), sgn = front > .5 ? -1 : 1;
                float yg = sgn * sqz * R * sn, h = wy - yg;
                float grow = _Fire.x * (front > .5 ? .22 : 1);
                float Hm = Hmax * grow;
                if (h < -3 || h > Hm || Hm < 1) return float4(0, 0, 0, 0);
                float theta = atan2(sgn * sn, cx);
                float s = h / Hm;
                // per-sector height (tall tongues and gaps) and the moment the sector dies
                float env = fbm(float2(theta * 2.1 + 4.0, t * .35 + 2.0));
                float tall = .3 + .7 * smoothstep(.35, .7, env);
                float sec = hash(float2(floor((theta + 3.1416) * 1.2732), 5.3));
                float burn = saturate((_Fire.w - (520 + 520 * sec)) / 520);
                float s2 = s / max(tall * (1 - burn * .95), .05);
                if (s2 > 1.05) return float4(0, 0, 0, 0);
                float th2 = theta + s * .65 + t * .55;                   // the flames lean round the ring as they rise: a vortex
                float n1 = fbm(float2(th2 * 3.0, s * 1.5 - t * 1.7));
                float ridge = pow(1 - abs(2 * n1 - 1), 7);                 // thin curling ribbons (contour lines of the noise)
                float n3 = fbm(float2(th2 * 5.5 + 3.0, s * 2.4 - t * 2.0));
                float ridge2 = pow(1 - abs(2 * n3 - 1), 5);
                float n2 = fbm(float2(th2 * 8 + 9.1, s * 3.2 - t * 2.6));
                float fil = pow(1 - abs(2 * n2 - 1), 7);                   // very fine bright filaments
                float taper = pow(saturate(1 - s2), .75);
                float dens = taper * (ridge * 2.4 + ridge2 * 1.5 + fil * .8) + pow(taper, 1.6) * .3 * smoothstep(.3, .6, env);
                float cut = smoothstep(1.0, .55, s2 + (n1 - .5) * .35);
                float foot = smoothstep(-3, 2, h);
                float a = saturate(dens * cut * foot) * .85;
                float heat = taper * .85 + fil * .45 + ridge * .22 + _Fire.z * .5 - s2 * .15;
                float core = smoothstep(.75, 1.1, heat + ridge * .35) * (1 - s2 * .7);
                return fire(heat, a * .85, core, _Fire.y * .06);
            }

            // Radial starburst of sharp fire streaks lying on the ground (landing / finale): a white-hot centre, rays of varying length, hot tips.
            // fx: x progress 0..1 (the rays shoot out), y wash, w opacity.
            float4 burst(float2 p, float4 fx)
            {
                float r = length(p), a = atan2(p.y, p.x);
                float prog = max(fx.x, .05), rr = r / prog;
                const float N = 30;
                float ang = (a / 6.2832 + .5) * N, id = floor(ang);
                float fr = abs(frac(ang) - .5);
                float L = .35 + .65 * hash(float2(id, 3.3)), wob = (hash(float2(id, 8.1)) - .5) * .5;
                float ray = smoothstep(.2 + rr * .2, 0, fr + wob * .05) * smoothstep(L, L * .25, rr);
                ray += smoothstep(.1, 0, abs(frac(ang * .5 + .25) - .5)) * smoothstep(L * .6, 0, rr) * .6;
                float core = exp(-rr * rr * 28);
                float edge = 1 - smoothstep(.85, 1, r);
                float amt = saturate(ray) * edge;
                float heat = .55 + (1 - rr) * .5 + fx.y * .3;
                float al = saturate(amt * .85 + core * .5) * fx.w;
                return fire(heat, al, saturate(core * .8 + amt * sq(1 - rr) * .4), 1.5);
            }

            // A curling ribbon of flame: base at the quad's bottom, a sinuous centre line, tapering to a sharp tip, scrolling brightness, white-hot spine.
            // fx: x grow 0..1 (length), y curl (-1..1), z seed, w opacity.
            float4 wisp(float2 p, float4 fx)
            {
                float t = _Clock.x, u = saturate((p.y + 1) * .5), seed = fx.z * 40;
                float len = max(fx.x, .02);
                if (u > len) return float4(0, 0, 0, 0);
                float uu = u / len;
                float best = 0, spineBest = 0, flick = .6 + .4 * sin(t * 14 + seed + uu * 9);
                for (int j = 0; j < 3; j++)
                {
                    float sj = seed + j * 2.7, cj = fx.y * (.55 + .3 * j) * (j == 1 ? -1 : 1);
                    float xc = cj * .8 * sin(uu * (3.2 + j * .6) + sj + t * (2.0 + j * .5)) * uu + .3 * (vnoise(float2(uu * 3 + j, sj + t * 1.5)) - .5) * uu + (j - 1) * .22 * (1 - uu);
                    float w = (.3 - j * .06) * pow(saturate(1 - uu), 1.1) * (.4 + .6 * smoothstep(0, .18, uu));
                    float d = abs(p.x - xc) / max(w, .002);
                    best = max(best, (1 - smoothstep(.5, 1, d)) * (1 - j * .18));
                    spineBest = max(spineBest, 1 - smoothstep(0, .3, d));
                }
                float a = best * smoothstep(0, .05, u) * (1 - smoothstep(.85, 1, uu)) * fx.w;
                float heat = .3 + spineBest * .3 + (1 - uu) * .2;
                return fire(heat, a, spineBest * (1 - uu * .7) * flick, .9);
            }

            // A flame slash: a crescent arc over the top of the quad (~12..170 deg), its hot head sweeping from the right end (fx.x 0 -> 1) with a long
            // tail of thin filaments dying behind it. fx: x sweep, y wash, z seed, w opacity.
            float4 slash(float2 p, float4 fx)
            {
                float t = _Clock.x;
                float r = length(p), a = atan2(p.y, p.x);
                float u = saturate((a - .2) / 2.75);
                float valid = step(.2, a) * step(a, 2.95);
                float head = fx.x * 1.12, behind = head - u;
                float tail = saturate(1 - behind * 1.45) * step(u, head);
                float th = .12 * pow(max(sin(3.14159 * u), 0), .65) * (.5 + tail * .7) + .008;
                float nn = (fbm(float2(u * 6 - t * 3.5, r * 4 + fx.z * 9)) - .5) * .14;
                float dd = abs(r - .74 + nn) / max(th, .001);
                float inside = (1 - smoothstep(.55, 1, dd)) * valid * tail;
                float spine = (1 - smoothstep(0, .35, dd)) * valid * pow(tail, 2.2);
                float fil = pow(1 - abs(2 * fbm(float2(u * 14 - t * 5, r * 11 + fx.z * 7)) - 1), 5) * valid * tail * (1 - smoothstep(.5, 2.2, dd));
                float al = saturate(inside * .6 + fil * .45) * fx.w;
                return fire(.2 + saturate(1 - dd) * .45 + fx.y * .25, al, saturate(spine + fil * .4), 1.3);
            }

            // Molten cracks radiating from the centre (fx: x cooled 0 hot..1 dark, y pulse on each hit, z reach 0..1, w opacity): HDR hot lines + a red glow.
            float4 crack(float2 p, float4 fx)
            {
                float ln = 0, halo = 0;
                for (int i = 0; i < 10; i++)
                {
                    float ang = i * .6283 + (hash(float2(i, 4.7)) - .5) * .5;
                    float2 dir = float2(cos(ang), sin(ang)), nrm = float2(-dir.y, dir.x);
                    float along = dot(p, dir), len = (.55 + .45 * hash(float2(i, 1.9))) * fx.z;
                    float perp = dot(p, nrm) + .05 * sin(along * 18 + i * 5.3) * along + .03 * sin(along * 41 + i) * along;
                    float w = .009 + .008 * saturate(1 - along / max(len, .01)) + .004 * fx.y;
                    float reach = step(0, along) * smoothstep(len, len - .16, along);
                    ln = max(ln, exp(-sq(perp / w)) * reach);
                    halo = max(halo, exp(-sq(perp / .07)) * reach);
                }
                float heat = saturate(lerp(1, .1, fx.x) + fx.y * .6);
                float edge = (1 - smoothstep(.88, 1, length(p))) * fx.w;
                float a = saturate(halo * .35 * (1 - fx.x * .6)) * edge;
                float3 rgb = DEEP * a + (lerp(RED, ORNG, heat) * ln * .9 + YEL * ln * heat * fx.y * .35) * edge;
                return float4(rgb, a);
            }

            // Fire shockwave ring: a white-hot leading edge at p-radius .9 with a flame-red trail inside. fx.y = trail thickness, fx.z = cream amount.
            float4 ring(float2 p, float4 fx)
            {
                float r = length(p), a = atan2(p.y, p.x + .00001);
                float d = r - .9, th = max(fx.y, .02);
                float lick = .75 + .25 * sin(a * 13 + _Clock.x * 4) * sin(a * 5 - _Clock.x * 2.3);
                float inner = d < 0 ? exp(-(-d) / (th * lick) * 2.4) : 0;
                float outer = d > 0 ? exp(-sq(d / (.012 + th * .1))) : 1;
                float edge = exp(-sq(d / .018));
                float al = saturate(inner * outer * .42) * (1 - smoothstep(.97, 1, r)) * fx.w;
                float3 rgb = body(.35 + inner * .4) * al + (CORE * edge * (.55 + fx.z * .4) + YEL * inner * outer * .06) * fx.w;
                return float4(rgb, al);
            }

            // The fire-rune ring on the exact 3-tile radius (thin crisp lines, no fill); draws itself in (fx.x), brightens with the barrage (fx.y).
            float4 runes(float2 p, float4 fx)
            {
                float r = length(p), a = atan2(p.y, p.x + .00001) + 3.14159, t = _Clock.x;
                float drawn = step(a / 6.28318, fx.x);
                float seg = a * 8 / 6.28318 + t * .05, f = frac(seg), id = floor(seg);
                float gap = smoothstep(.04, .09, f) * (1 - smoothstep(.86, .93, f));
                float outer = exp(-sq((r - .9) / .012)) * gap;
                float inner = exp(-sq((r - .8) / .007)) * (.5 + .5 * step(.5, frac(a * 16 / 6.28318 + t * .08)));
                float tick = exp(-sq((r - .85) / .03)) * exp(-sq((f - .5) * 14)) * step(.5, hash(float2(id, 2.3)));
                float ln = saturate(outer + inner * .5 + tick * .8) * drawn;
                float3 c = lerp(RED, YEL, fx.y * .8);
                float al = ln * fx.w * (1 - smoothstep(.97, 1, r));
                return float4(c * al + CORE * ln * fx.y * fx.w * .8, al * .6);
            }

            // Scorched ground band on the 3-tile edge, cooling orange -> dark red -> ash (fx.y heat 1..0), faint inside; no area wash.
            float4 scorch(float2 p, float4 fx)
            {
                float r = length(p), a = atan2(p.y, p.x);
                float rag = .84 + .035 * sin(a * 9 + _Clock.x * 1.3) + .025 * sin(a * 17 - _Clock.x * 1.9);
                float bnd = exp(-sq((r - rag) / .07)), inner = .08 * smoothstep(.35, .8, r) * (1 - smoothstep(rag, rag + .05, r));
                float h = saturate(fx.y);
                float3 c = lerp(float3(.28, .2, .19), lerp(DEEP, ORNG, h), saturate(h * 1.4));
                float al = (bnd * .65 + inner) * fx.w * (1 - smoothstep(.93, 1, r));
                return float4(c * al + ORNG * bnd * h * fx.w * .35, al);
            }

            // Warm light pool cast on the snow / stones / hero: orange body (not additive: additive on white snow only whitens) + a hot additive heart.
            // fx: y strength of the hot heart, w opacity.
            float4 glowpool(float2 p, float4 fx)
            {
                float r = length(p), g = exp(-r * r * 3.0) * (1 - smoothstep(.8, 1, r));
                float a = g * .5 * fx.w;
                return float4(lerp(RED, ORNG, .55) * a + YEL * g * g * fx.y * fx.w * .05, a);
            }

            // Ember / long spark (the quad is stretched along the flight): white-hot head, orange tail, additive HDR (fx.z 0 hot .. 1 cooled red).
            float4 mote(float2 p, float4 fx)
            {
                float r = length(p);
                float core = 1 - smoothstep(.0, .5, r), glow = exp2(-r * r * 6);
                float tailx = saturate((p.x + 1) * .5);                 // head on +x
                float a = saturate(core + glow * .5) * fx.w * (.35 + .65 * tailx) * (1 - smoothstep(.8, 1, r));
                float3 c = lerp(lerp(YEL, ORNG, 1 - tailx), RED, fx.z);     // warm yellow -> orange, never white: white zigzags read as lightning
                return float4(c * a * (1 + core * .6), a * .5);
            }

            // The impact core: a very hot flash, HDR cream centre, ragged orange edge (the one blinding point; bloom does the rest).
            float4 flash(float2 p, float4 fx)
            {
                float a = atan2(p.y, p.x + .00001);
                float r = length(p) / (.9 + .1 * sin(a * 7 + _Clock.x * 9));
                float k = 1 - smoothstep(.0, 1, r), al = (1 - smoothstep(.55, 1, r)) * fx.w;
                return float4(lerp(ORNG, CORE, k * k) * al * (1 + k * 3.2), al * .8);
            }

            // A painted piece (debris, smoke). fx.x dissolve (fine cells), fx.y wash toward cream, fx.w opacity.
            float4 painted(float2 uv, float2 L, float4 fx)
            {
                fixed4 art = tex2D(_MainTex, uv);
                float alpha = smoothstep(.08, .7, art.a) * fx.w;
                float3 c = lerp(art.rgb, CORE, fx.y * .75);
                if (fx.x > .002)
                {
                    float h = hash(floor(L * 38));
                    float edge = .8 * h + .1 * sin(L.x * 70 + _Clock.x * 6) + .14 - fx.x * 1.2;
                    alpha *= smoothstep(-.02, .03, edge);
                    c += YEL * (1 - smoothstep(0, .09, abs(edge))) * .7;
                }
                return float4(c * alpha, alpha);
            }

            // The leap trail ribbon (mesh): uv1 = (along 0 head .. 1 tail, across 0..1), fx.w opacity. Flame noise scrolls along it, white-hot spine.
            float4 trail(float2 L, float4 fx)
            {
                float t = _Clock.x, across = abs(L.y * 2 - 1), along = L.x;
                float n = fbm(float2(along * 6 + t * 5, L.y * 3 + fx.z * 9));
                float core = 1 - across;
                float shape = core + (n - .5) * .55 - along * .3;
                float al = smoothstep(.04, .3, shape) * (1 - smoothstep(.5, 1, along)) * fx.w;
                float spine = smoothstep(.45, .9, shape) * (1 - along * .8);
                return fire(.3 + shape * .5, al, spine, 1.6);
            }

            // A painted flipbook frame (ChatGPT V4 sheets, black background): the picture is light, so alpha comes from its brightness (fire covers the snow
            // with its own orange / yellow where bright, stays clear where black). fx.y adds brightness (flash on the beat), fx.w opacity.
            float4 flip(float2 uv, float4 fx)
            {
                float3 c = max(tex2D(_MainTex, uv).rgb - .07, 0) * 1.075;       // the sheets' "black" is not exactly 0: its faint tint made rectangular patches at the cell edges
                float m = max(c.r, max(c.g, c.b));
                // fx.z = "solid" (V5 fire sheets): the dim red / orange edges of the painted flames were half transparent and turned a washed brown on
                // white snow. Solid fire covers more (alpha rises faster) and keeps its full hue (colour un-premultiplied by brightness, then by alpha).
                float a = saturate(m * (1.35 + 1.6 * fx.z));
                float3 hue = c / max(m, .001) * a;
                float3 col = lerp(c, lerp(c, hue, .75), fx.z);
                return float4(col * (1 + fx.y) * fx.w, a * fx.w);
            }

            // The same painted frame, purely additive and tinted warm yellow (alpha 0 = adds light, never covers): the hot core / halo of the fire.
            float4 flipAdd(float2 uv, float4 fx)
            {
                float3 c = max(tex2D(_MainTex, uv).rgb - .07, 0) * 1.075 * float3(1, .75, .35);
                return float4(c * fx.w, 0);
            }

            float4 frag(F i) : SV_Target
            {
                int k = (int)(i.uv.z + .5);
                float2 p = i.local * 2 - 1;
                if (k == 18) return flip(i.uv.xy, i.fx);
                if (k == 19) return flipAdd(i.uv.xy, i.fx);
                if (k == 14) return ringfire(p, i.fx);
                if (k == 15) return burst(p, i.fx);
                if (k == 17) return wisp(p, i.fx);
                if (k == 7) return slash(p, i.fx);
                if (k == 8) return ring(p, i.fx);
                if (k == 9) return crack(p, i.fx);
                if (k == 10) return runes(p, i.fx);
                if (k == 11) return scorch(p, i.fx);
                if (k == 12) return flash(p, i.fx);
                if (k == 13) return trail(i.local, i.fx);
                if (k == 16) return glowpool(p, i.fx);
                if (k == 3) return mote(p, i.fx);
                return painted(i.uv.xy, i.local, i.fx);
            }
            ENDCG
        }
    }
}
