// Map colour harmony for heroes / monsters (Sunshore Beach integration pass, 12/12/2026, ChatGPT verdict
// docs/reference/art-direction/beach-tone/sunshore-beach/sunshore-sticker-verdict-chatgpt.txt section 5 P1): NOT a full-screen grade, only the unit sprites.
// Globals set by SunshoreHarmony (all zero = off = the sprite exactly as painted; every other map leaves them at zero):
//   _UnitGrade        x saturation, y contrast, z ambient tint amount, w 1 = on
//   _UnitGradeAmbient rgb ambient light colour (beach #F2D7A6)
//   _UnitGradeBounce  rgb sea bounce colour (#A8DCE5), a = strength at full weight (0.03-0.06)
//   _UnitGradeBounceTex  R = sea-bounce weight over the map (blurred water-near-sand mask, 1 texel per tile), sampled at the unit's world position;
//                        the blur is the spatial version of the 300 ms blend (a hero at 5 tiles/s crosses the ramp in ~0.3 s)
//   _UnitGradeMap     xy = map size in world units
#ifndef UNIT_GRADE_INCLUDED
#define UNIT_GRADE_INCLUDED

float4 _UnitGrade, _UnitGradeAmbient, _UnitGradeBounce, _UnitGradeMap;
sampler2D _UnitGradeBounceTex;
// Per-renderer override for F7 units only. Foliage still uses the map grade.
float _SunshoreOriginalPaint;

// Vertex stage: bounce weight at this vertex's world position (0 when the grade is off).
float UnitGradeBounceWeight(float4 objectVertex)
{
    if (_UnitGrade.w < 0.5) return 0;
    float2 w = mul(unity_ObjectToWorld, objectVertex).xy;
    float2 uv = saturate(w / max(_UnitGradeMap.xy, 1));
    return tex2Dlod(_UnitGradeBounceTex, float4(uv, 0, 0)).r;
}

// Fragment stage, straight (not premultiplied) colour.
float3 UnitGradeApply(float3 rgb, float bounce)
{
    if (_UnitGrade.w < 0.5 || _SunshoreOriginalPaint > .5) return rgb;
    rgb = lerp(rgb, rgb * _UnitGradeAmbient.rgb, _UnitGrade.z);          // warm beach ambient on the paint
    float l = dot(rgb, float3(0.299, 0.587, 0.114));
    rgb = lerp(l.xxx, rgb, _UnitGrade.x);                                 // saturation x0.97
    rgb = (rgb - 0.5) * _UnitGrade.y + 0.5;                               // contrast x0.98 around mid grey
    rgb = lerp(rgb, _UnitGradeBounce.rgb, bounce * _UnitGradeBounce.a);   // cool sea bounce near the shore
    return saturate(rgb);
}

// F7 only. Sample toward the sun in screen space so mirrored frames keep
// the same light direction. No change to coverage or transparent pixels.
float _SunshoreAnimeRim;
// One-sided ink inside the silhouette. Weight the edge away from the sun
// more strongly, keeping the original coverage of fronds and rock chips.
half3 SunshorePropInk(sampler2D art, float2 uv, half4 c)
{
    if (_SunshoreAnimeRim <= 0) return c.rgb;
    float2 x = ddx(uv)*1.12, y = ddy(uv)*1.12;
    half4 l = tex2D(art, uv-x), r = tex2D(art, uv+x);
    half4 u = tex2D(art, uv-y), d = tex2D(art, uv+y);
    half4 avg = (l+r+u+d)*.25;
    half edge = 1-min(min(l.a,r.a),min(u.a,d.a));
    half light = saturate(.5 + .42*(r.a-l.a) + .56*(d.a-u.a));
    half3 plum = lerp(half3(.22,.145,.212),half3(.46,.30,.32),light);
    half3 paint = c.rgb + .19*clamp(c.rgb-avg.rgb,-.18,.18)*avg.a;
    return lerp(saturate(paint),plum,edge*lerp(.65,.32,light));
}
// Preserve alpha at hair tips and seams. Limit the correction on high contrast
// boundaries so sharpening painted details doesn't leave bright halos.
half3 SunshoreDetail(sampler2D art, float2 uv, half4 center)
{
    if (_SunshoreAnimeRim <= 0) return center.rgb;
    float2 x = ddx(uv), y = ddy(uv);
    half4 nearby = (tex2D(art,uv+x) + tex2D(art,uv-x) +
                    tex2D(art,uv+y) + tex2D(art,uv-y)) * .25;
    half3 detail = clamp(center.rgb - nearby.rgb, -.24, .24);
    return saturate(center.rgb + detail * (.08 * smoothstep(.8,1,min(center.a,nearby.a))));
}
float3 BeachRim(float3 rgb, sampler2D atlas, float2 uv)
{
    if (_SunshoreAnimeRim <= 0 || _UnitGrade.w < .5) return rgb;
    // Soften pure-black outlines toward the same warm ink as the beach props.
    float ink = 1 - smoothstep(.045,.28,dot(rgb,float3(.299,.587,.114)));
    rgb = lerp(rgb,float3(.235,.128,.138),ink*.47);
    float2 towardSun = -ddx(uv) * .68 - ddy(uv) * .83;
    float edge = 1 - .65 * tex2D(atlas, uv + towardSun * 1.4).a
                   - .35 * tex2D(atlas, uv + towardSun * 3.1).a;
    return rgb + (1 - rgb) * float3(1, .79, .41) * (edge * _SunshoreAnimeRim);
}

#endif
