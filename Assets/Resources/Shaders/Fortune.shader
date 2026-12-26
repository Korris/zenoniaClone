Shader "ZenoniaProto/Fortune"
{
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white" {} _Fortune("Phase",Vector)=(0,0,0,0) }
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
 float4 _Fortune;
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 v2f vert(float4 v:POSITION,float2 uv:TEXCOORD0)
 {v2f o;o.pos=UnityObjectToClipPos(v);o.uv=2*uv-1;return o;}
 float band(float v,float w){return 1-smoothstep(.3*w,w,abs(v));}
 float3 prism(float x){return .54+.46*cos(6.283*x+float3(0,4.19,2.09));}
 half4 frag(v2f i):SV_Target
 {
    float2 p=i.uv;
    float mode=_Fortune.x,t=_Fortune.y,k=_Fortune.z;
    float r=length(p),a=atan2(p.y,p.x+.00001);
    float3 gold=float3(1,.54,.045),cyan=float3(.025,.81,1);
    float3 tint=k==0?float3(.68,.86,1):k==2?cyan:gold;
    float3 c=0;
    if(mode==1)
    {
        float rays=pow(saturate(cos(19*a+t*4+sin(3*a))),10);
        c=gold*(exp(-3*r)*2+rays*band(r-.46,.41));
        c+=float3(1,.92,.55)*band(r-.53,.019)*saturate(.55+.5*cos(4*a+t*7));
    }
    if(mode==2)
    {
        float u=.5+.5*p.x;
        float h=p.y*(1.14-.32*u+.78*(1-smoothstep(0,.17,u)));
        float edge=abs(h);
        float tail=1-smoothstep(.82,1,u);
        float3 hue=k==4?prism(h*.96+.03*sin(u*13-t*26)):tint;
        float filaments=pow(saturate(cos(74*h+sin(u*13+t*28))),8);
        c=hue*(1.08+filaments*.45)*(1-smoothstep(.39,.59,edge));
        c+=hue*.58*exp(-edge*2.4)+float3(.9,1,1)*band(h,.20);
        c+=gold*band(edge-.61-.03*sin(t*35+u*15),.03)*(.62+.38*cos(11*u-t*32));
        c+=band(edge-.46,.018)*.68;
        c*=tail*(1-smoothstep(.73,1,abs(p.y)))*smoothstep(0,.035,u);
    }
    if(mode==5)
    {
        float rays=pow(saturate(cos(12*a+sin(3*a)+t*7)),10);
        c=(k==4?gold:cyan)*(band(r-.35,.062)+rays*band(r-.41,.49));
        c+=float3(.61,1,1)*exp(-r*4)*3;
    }
    if(mode==6)
    {
        float shade=.37*(1-smoothstep(.16,1,r));
        return half4(.23,.12,.23,1)*shade*_Fortune.w;
    }
    if(mode==1)
    {
        [unroll] for(int j=0;j<12;j++)
        {
            float theta=j*2.4+t*1.3;
            float2 q=p-float2(cos(theta),sin(theta))*(.55+.17*sin(j+t*4));
            float phi=atan2(q.y,q.x+.00001);
            float star=1-smoothstep(.036,.052,length(q)*(1.15-.47*cos(5*phi-6*t)));
            c+=gold*(star+exp(-length(q)*22))+.5*star;
        }
    }
    return half4(min(c,1.15),saturate(max(c.r,max(c.b,c.g))*.9))*_Fortune.w;
 }
 ENDCG
 }
 }
}
