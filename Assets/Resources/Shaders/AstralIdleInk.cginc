// The ink sprites are padded copies behind the painted layers. Sample the
// same deformed UVs as the paint, including breathing and secondary motion.
float4 _InkPad;
// Global, not a material property (InkOutlineTestKey: F12 = 1 thin, Shift+F12 = 0 the old thick ink). 24/12/2026 test of ChatGPT's
// "Soft Selective Outline" (docs/reference/mounts/astral-mount-system/outline-verdict-chatgpt.txt): the shader only adds ~0.4-0.65 px over
// the painted line, ~30 % opacity, warm plum-brown #58424C -> #A47C72 on the lit side, the lit side mostly lost (~20 % lost edge).
float _InkThin;
// Per material: 1 = no ink at all (the art paints its own outline: Mechanic R4 sheets, MechanicV4IdleTest / AstralRabbitMechanic, 24/12/2026).
float _InkMute;
float2 InkUV(float2 uv)
{
    return uv + (2 * uv - 1) * _InkPad.xy;
}

half InkAlpha(float2 uv)
{
#ifdef ASTRAL_ATLAS_ALPHA
    return AtlasAlpha(uv);
#else
    half a = tex2D(_MainTex, uv).a;
    return all(uv >= 0) && all(uv <= 1) ? a : 0;
#endif
}

half4 IdleInk(float2 uv)
{
    // A small screen-space floor keeps fine hair tips legible at gameplay zoom.
    float2 dx = ddx(uv), dy = ddy(uv);
    float radius = clamp(.75 + .004 * _InkPad.z / max(.00001, length(dy)), 1.15, 3.5);
    // Offset the ink slightly towards the cast shadow (lower right on screen).
    // The mane and tail get a lighter pen than the leather and boots.
    float fur = _InkPad.w;
    radius *= lerp(.86, .78, fur);
    radius = lerp(radius, clamp(.45 + .0015 * _InkPad.z / max(.00001, length(dy)), .55, 1.3), _InkThin);
    float2 x = dx * radius, y = dy * radius;
    float2 a = (x + y) * .7071, b = (x - y) * .7071;
    float2 p = uv - .14 * x - .19 * y;
    half2 h = half2(InkAlpha(p + x), InkAlpha(p - x));
    half2 v = half2(InkAlpha(p + y), InkAlpha(p - y));
    half2 d = half2(InkAlpha(p + a), InkAlpha(p - a));
    half2 e = half2(InkAlpha(p + b), InkAlpha(p - b));
    half2 ring = max(max(h, v), max(d, e));
    half coverage = max(InkAlpha(uv), max(ring.x, ring.y));
    // Alpha increases into the painted silhouette. Use its screen-space
    // gradient so the light stays put when the head tilts and the tail sways.
    half2 inward = half2(h.x - h.y, v.x - v.y)
                 + .7071 * half2(d.x - d.y + e.x - e.y, d.x - d.y - e.x + e.y);
    half light = smoothstep(-1.6, 1.6, dot(inward, half2(.6, .8)));
    half3 ink = lerp(half3(.220, .145, .212), half3(.422, .266, .324), light);
    half opacity = lerp(.98, .88, light) - .045 * fur;
    ink = lerp(ink, lerp(half3(.345, .259, .298), half3(.643, .486, .447), light), _InkThin);
    opacity = lerp(opacity, lerp(.48, .10, light) - .04 * fur, _InkThin);
    return half4(ink, 1) * (opacity * smoothstep(.08, .76, coverage) * (1 - _InkMute));
}
