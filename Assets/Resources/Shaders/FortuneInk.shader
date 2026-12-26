Shader "ZenoniaProto/FortuneInk"
{
 Properties { [PerRendererData] _MainTex("Paint",2D)="white" {} }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Cull Off ZWrite Off Lighting Off
 Blend One OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "UnitGrade.cginc"
 sampler2D _MainTex;
 struct v2f {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 light:TEXCOORD1;};
 v2f vert(float4 v:POSITION,float2 uv:TEXCOORD0,float4 color:COLOR)
 {
    v2f o;
    o.pos=UnityObjectToClipPos(v);
    o.uv=uv;
    o.light=float2(UnitGradeBounceWeight(v),color.a);
    return o;
 }
 half4 frag(v2f i):SV_Target
 {
    float4 paint=tex2D(_MainTex,i.uv);
    float3 c=paint.rgb;
    float l=dot(c,float3(.30,.59,.11));
    // Plum ink in shadow, warm leather and brass in the midtones.
    float brass=smoothstep(.08,.52,c.r-c.b)*smoothstep(.04,.32,c.g);
    c=lerp(l.xxx,c,.83);
    c=lerp(c,c*float3(.94,.94,.85)+float3(.02,.03,.15),brass);
    c=lerp(c,float3(.23,.105,.185)+.42*c,1-smoothstep(.025,.34,l));
    c=lerp(c,float3(1,.95,.84),.52*smoothstep(.76,1,l));
    float2 d=ddy(i.uv)*1.25;
    float rim=saturate(paint.a-tex2D(_MainTex,i.uv-d).a);
    c=lerp(c,float3(.54,.29,.27),rim*.38);
    float alpha=paint.a*i.light.y;
    return half4(UnitGradeApply(c,i.light.x)*alpha,alpha);
 }
 ENDCG
 }
 }
}
