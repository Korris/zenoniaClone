Shader "ZenoniaProto/AstralDeer"
{
 Properties {
    [PerRendererData] _MainTex("Cleric",2D)="white" {}
    _Color("Unit light",Color)=(1,1,1,1)
    _Frame("Bounds",Vector)=(0,0,1,1)
    _Deer("Pose and lotus",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Cull Off Lighting Off ZWrite Off
 Blend One OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "UnitGrade.cginc"
 sampler2D _MainTex;
 float4 _Frame,_Deer,_Color;
 half AtlasAlpha(float2 uv)
 {
    half a=tex2D(_MainTex,uv).a;
    if(any(uv<_Frame.xy)||any(uv>_Frame.zw)) return 0;
    // Trim the extra tuft outside the skirt in the three rear walk poses.
    float2 p=float2(uv.x,1-uv.y)*1254;
    if(_Deer.x>=8 && _Deer.x<=10 && p.y>772 && p.y<844)
    {
        float x=p.x-(_Deer.x==8?160:_Deer.x==9?474:787);
        if(x>48+(p.y-790)*.43) return 0;
    }
    return smoothstep(.23,.82,a);
 }
 #define ASTRAL_ATLAS_ALPHA
 #include "AstralIdleInk.cginc"
 struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float bounce:TEXCOORD1; };
 v2f vert(float4 v:POSITION,float2 uv:TEXCOORD0)
 {
    v2f o; o.pos=UnityObjectToClipPos(v); o.uv=uv; o.bounce=UnitGradeBounceWeight(v); return o;
 }
 half4 frag(v2f i):SV_Target
 {
    float2 p=float2(i.uv.x,1-i.uv.y)*1254;
    // Sample both sides before selecting the alternate rear boot lead. Switching
    // UVs before ddx/ddy makes the outline span the whole hem at the seam.
    half4 ink=IdleInk(i.uv);
    float a=AtlasAlpha(i.uv);
    float3 paint=tex2D(_MainTex,i.uv).rgb;
    if(_Deer.x==10)
    {
        float2 other=float2(1574.0/1254-i.uv.x,i.uv.y);
        half4 otherInk=IdleInk(other);
        float otherA=AtlasAlpha(other);
        float3 otherPaint=tex2D(_MainTex,other).rgb;
        if(p.y>888) { ink=otherInk; a=otherA; paint=otherPaint; }
    }
    float3 c=UnitGradeApply(paint*_Color.rgb,i.bounce);
    if(_Deer.y>0)
    {
        float2 tip=_Deer.x==3?float2(1100,142):_Deer.x==7?float2(1198,435):
                   _Deer.x==11?float2(1196,719):_Deer.x==12?float2(245,989):
                   _Deer.x==4?float2(224,430):float2(94,742);
        float2 d=p-tip;
        float glow=_Deer.y*exp(-dot(d,d)/1024);
        c+=float3(1,.78,.26)*glow;
        ink+=float4(1,.72,.24,.72)*glow*.75;
    }
    return half4(c*a,a)+ink*(1-a);
 }
 ENDCG
 }
 }
}
