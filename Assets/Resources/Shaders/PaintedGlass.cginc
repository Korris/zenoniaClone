// Shared "painted glass" look (10/12/2026) of Absolute Frost 3D V7 (AbsoluteFrost3DCrystalPainted, user approved). (The Battlemage basic-attack
// "glass" variant HybridFxGlass that also used it was removed 10/12: the user chose the hybrid render.) The see-through look comes from per-pixel alpha derived from the PAINTED colour of a
// ChatGPT texture (no normals, no edge lines): pale-blue faces ~0.34, deep-blue faces ~0.5, the broad white reflection facet ~0.85; the bright
// cyan parts carry additive inner light; a ~1 px lit rim on the edges facing the upper left comes from the alpha derivatives. One sample: cheap.
#ifndef ZENONIA_PAINTED_GLASS
#define ZENONIA_PAINTED_GLASS

struct PaintedGlassMask
{
    float alpha;   // see-through alpha of the paint (multiply by the texture alpha)
    float white;   // white reflection facet 0..1
    float glow;    // bright cyan parts that carry the inner light 0..1
    float rim;     // selective lit rim 0..1
};

PaintedGlassMask PaintedGlassOf(half4 t)
{
    PaintedGlassMask m;
    float lum = dot(t.rgb, float3(0.3, 0.59, 0.11));
    float sat = max(t.r, max(t.g, t.b)) - min(t.r, min(t.g, t.b));
    m.white = smoothstep(0.78, 0.93, lum) * (1.0 - smoothstep(0.25, 0.5, sat));
    float deep = 1.0 - smoothstep(0.42, 0.62, lum);
    m.alpha = lerp(lerp(0.34, 0.5, deep), 0.85, m.white);   // AF V7 capture: ChatGPT's 0.14 / 0.28 / 0.72 were near-invisible on sand and snow
    m.glow = smoothstep(0.55, 0.85, lum) * (1.0 - m.white * 0.6) * saturate((t.b - t.r) * 2.0 + 0.2);
    float2 g = float2(ddx(t.a), ddy(t.a));
    float gl = length(g);
    float litSide = saturate(dot(g / max(gl, 1e-4), float2(0.7, -0.7)) * 1.6 - 0.3);   // alpha rises toward the inside of an upper-left edge
    m.rim = saturate(gl * 2.5) * litSide;
    return m;
}

// Light added by the mask: inner light (glowColour x glow x emis), white facet light, lit rim.
float3 PaintedGlassLight(PaintedGlassMask m, float3 glowColour, float emis, float whiteEmis, float edgeEmis)
{
    return glowColour * m.glow * emis + float3(0.902, 0.980, 1.0) * m.white * whiteEmis + float3(0.784, 0.957, 1.0) * m.rim * edgeEmis;
}

#endif
