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
    if (_UnitGrade.w < 0.5) return rgb;
    rgb = lerp(rgb, rgb * _UnitGradeAmbient.rgb, _UnitGrade.z);          // warm beach ambient on the paint
    float l = dot(rgb, float3(0.299, 0.587, 0.114));
    rgb = lerp(l.xxx, rgb, _UnitGrade.x);                                 // saturation x0.97
    rgb = (rgb - 0.5) * _UnitGrade.y + 0.5;                               // contrast x0.98 around mid grey
    rgb = lerp(rgb, _UnitGradeBounce.rgb, bounce * _UnitGradeBounce.a);   // cool sea bounce near the shore
    return saturate(rgb);
}

#endif
