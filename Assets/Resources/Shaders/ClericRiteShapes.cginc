// Shapes of ClericRite.shader. p: the quad's own -1..1 coordinates; fx: x dissolve, y glow wash, z variant, w opacity.

float sq(float x) { return x * x; }

// A painted piece: dissolves up the art (variant < .5) or crumbles into cells (variant >= .5), with a bright edge following the front.
fixed4 paintedArt(float2 uv, float2 L, float4 fx, bool creature)
{
    fixed4 art = tex2D(_MainTex, uv);
    float t = _Clock.x;
    float alpha = smoothstep(.1, .8, art.a) * fx.w;
    float fleck = sin(L.x * 97 + t * 5) * cos(L.y * 83 - t * 4);
    float fire = 0;
    if (fx.x > .002)
    {
        float edge;
        if (fx.z > .5)
        {
            float h = frac(sin(dot(floor(L * 18), float2(12.9898, 78.233))) * 43758.5453);
            edge = .8 * h + .1 * fleck + .12 - fx.x * 1.15;
        }
        else edge = L.y + .045 * fleck - (fx.x * 1.2 - .1);
        fire = 1 - smoothstep(0, .08, abs(edge));
        alpha *= smoothstep(-.015, .025, edge);
    }
    float3 c = lerp(art.rgb, saturate(_Main.rgb * .6 + .5), fx.y * .7);
    c = lerp(c, _Edge.rgb, fire * .8) + _Edge.rgb * fire * .3;
    return float4(c, alpha);
}

// The ground: the sacred lotus pond (variant 0) or the pure water pool (variant 1); its boundary line is the gameplay radius (_Clock.w).
float4 pool(float2 p, float4 fx)
{
    float t = _Clock.x, hit = _Clock.y, R = _Clock.w;
    float r = length(p), a = atan2(p.y, p.x + .00001);
    float soft = exp2(-r * r * 2.6);
    float inside = 1 - smoothstep(R * .97, R * 1.12, r);
    float u = saturate(hit / .38);
    float front = R * (1 - (1 - u) * (1 - u));
    float wave = hit > 0 ? exp2(-240 * (r - front) * (r - front)) * (1 - smoothstep(.3, .8, hit)) : 0;
    float gather = frac(r * 2.6 + t * 1.5);
    float charge = hit < 0 ? exp2(-70 * (gather - .5) * (gather - .5)) * smoothstep(R, R * .15, r) * smoothstep(-.9, -.4, hit) : 0;
    float3 c;
    float glow;
    if (fx.z < .5)
    {
        float rim = exp2(-1100 * sq(r - R * (1 - .03 * abs(sin(a * 8 + .3 * t)))));
        float inner = exp2(-900 * sq(r - R * (.5 - .025 * abs(sin(a * 6 - .4 * t)))));
        float petals = pow(saturate(.5 + .5 * cos(a * 16)), 3) * exp2(-60 * sq(r - R * .78));
        float shimmer = .5 + .5 * sin(13 * p.x + cos(p.y * 17 + t)) * sin(11 * p.y - t);
        c = lerp(_Third.rgb * .9, _Main.rgb, saturate(soft * 1.4 + wave + rim));
        c = lerp(c, _Second.rgb, saturate(wave + charge * .6 + rim * .5));
        glow = inside * (.1 * soft + .06 * shimmer * soft) + rim * .7 + inner * .4 + petals * .25 + wave * .75 + charge * .22;
    }
    else
    {
        float cz = sin(p.x * 13 + 1.6 * sin(p.y * 9 + t * 2.1)) * sin(p.y * 15 + 1.6 * sin(p.x * 7 - t * 1.7));
        float caustic = (1 - smoothstep(0, .22, abs(cz))) * soft;
        float rim = exp2(-700 * sq(r - R)); // 19/12 "nhìn ko rõ": wider, brighter boundary + fuller water
        float ripple = 0;
        for (int k = 1; k < 3; k++)
        {
            float h = hit - .13 * k, v = saturate(h / .5);
            float f = R * (1 - (1 - v) * (1 - v));
            ripple += h > 0 ? exp2(-300 * (r - f) * (r - f)) * (1 - v) : 0;
        }
        c = lerp(_Main.rgb, _Second.rgb, saturate(caustic + wave + ripple + rim * .6));
        glow = inside * (.48 * soft + .5 * caustic + .1) + rim * .95 + wave * .95 + ripple * .8 + charge * .35;
    }
    return float4(c, saturate(glow) * fx.w * (1 - smoothstep(.9, 1, r)));
}


// Soft light mote: white core, tinted glow.
float4 mote(float2 p, float4 fx)
{
    float r = length(p);
    float core = 1 - smoothstep(.05, .24, r), glow = exp2(-r * r * 6);
    return float4(lerp(tint(fx.z), float3(1, 1, .96), core), fx.w * saturate(core + .6 * glow) * (1 - smoothstep(.8, 1, r)));
}

// Four-point star sparkle with two faint diagonal rays.
float4 sparkle(float2 p, float4 fx)
{
    float r = length(p);
    float crossR = exp2(-abs(p.x) * 26) * (1 - abs(p.y)) + exp2(-abs(p.y) * 26) * (1 - abs(p.x));
    float2 d = float2(p.x + p.y, p.x - p.y) * .7071;
    float diag = (exp2(-abs(d.x) * 40) * saturate(1 - abs(d.y) * 1.8) + exp2(-abs(d.y) * 40) * saturate(1 - abs(d.x) * 1.8)) * .45;
    float core = exp2(-r * r * 40), glow = exp2(-r * r * 5) * .35;
    float s = saturate(crossR + diag + core + glow);
    return float4(lerp(tint(fx.z), float3(1, 1, .97), saturate(core + crossR * .6)), s * fx.w);
}

// The release burst: a soft sun, turning rays and a halo running out (_Clock.y = s since the beat).
float4 burst(float2 p, float4 fx)
{
    float hit = _Clock.y, t = _Clock.x;
    float r = length(p), a = atan2(p.y, p.x + .00001);
    float u = saturate(hit * 2.2);
    float front = .1 + .85 * (1 - (1 - u) * (1 - u));
    float halo = hit > 0 ? exp2(-160 * (r - front) * (r - front)) * (1 - u) : 0;
    float sun = exp2(-r * r * lerp(30, 8, smoothstep(-.2, .15, hit))) * (1 - .8 * smoothstep(.08, .45, hit));
    float rays = pow(saturate(.5 + .5 * cos(19 * a + sin(a * 7) + t * 2.5)), 6) * exp2(-r * r * 3) * (1 - smoothstep(.1, .6, hit));
    float shine = sun * (.8 + rays * .4) + halo * .55 + rays * .22;
    float3 c = lerp(_Main.rgb, float3(1, 1, .95), smoothstep(.6, 1.3, shine));
    return float4(c, saturate(shine) * .8 * (1 - smoothstep(.85, 1, r)) * fx.w);
}

// A drifting feather (lies along x): gold edge, ivory vane, light quill.
float4 feather(float2 p, float4 fx)
{
    float y = p.y - .18 * (1 - p.x * p.x);
    float halfW = .42 * (1 - pow(abs(p.x), 2.2)) * (p.x < 0 ? .75 + .25 * (1 + p.x) : 1);
    float barbs = .5 + .5 * sin((p.x * 2.5 + abs(y) * 4) * 9);
    float inside = 1 - smoothstep(-.05, .05, abs(y) - halfW * (.88 + .12 * barbs));
    float3 c = lerp(_Second.rgb, _Main.rgb, saturate(abs(y) / max(halfW, .01)));
    c = lerp(c, float3(1, 1, .95), 1 - smoothstep(.01, .06, abs(y)));
    return float4(c, inside * fx.w);
}

// A water droplet flying along +x: round head, tapering tail, a white glint.
float4 droplet(float2 p, float4 fx)
{
    float head = length(p - float2(.4, 0)) - .5;
    float tail = abs(p.y) - .5 * saturate((p.x + 1) / 1.4);
    float d = p.x > .4 ? head : min(head, tail);
    float inside = 1 - smoothstep(-.06, .05, d);
    float glint = exp2(-60 * dot(p - float2(.55, .2), p - float2(.55, .2)));
    float3 c = lerp(_Main.rgb, _Second.rgb, saturate(p.y * .8 + .5));
    return float4(lerp(c, float3(1, 1, 1), glint), inside * fx.w * (.75 + .25 * glint));
}

// A thin ring (sound wave, splash, seal circle).
float4 ring(float2 p, float4 fx)
{
    float r = length(p);
    float band = exp2(-320 * (r - .86) * (r - .86)), inner = exp2(-28 * (r - .78) * (r - .78)) * .28;
    return float4(lerp(tint(fx.z), float3(1, 1, .97), band * .6), saturate(band + inner) * fx.w * (1 - smoothstep(.95, 1, r)));
}
