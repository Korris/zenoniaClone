// The ink sprites are padded copies behind the painted layers. Sample the
// same deformed UVs as the paint, including breathing and secondary motion.
float4 _InkPad;
float2 InkUV(float2 uv)
{
    return uv + (2 * uv - 1) * _InkPad.xy;
}

half InkAlpha(float2 uv)
{
    half a = tex2D(_MainTex, uv).a;
    return all(uv >= 0) && all(uv <= 1) ? a : 0;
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
    return half4(ink, 1) * (opacity * smoothstep(.08, .76, coverage));
}
