Shader "ZenoniaProto/Clockwork"
{
 Properties { [PerRendererData] _MainTex ("Plane",2D)="white" {} _Clock ("Mode time intensity phase",Vector)=(0,0,0,0) }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Cull Off ZWrite Off Lighting Off
 Blend One OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float4 _Clock;
 struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 v2f vert(float4 v:POSITION,float2 uv:TEXCOORD0)
 {
    v2f o; o.pos=UnityObjectToClipPos(v); o.uv=(uv-.5)*2.6; return o;
 }
 float band(float d,float w) {return 1-smoothstep(w*.35,w,abs(d));}
 float tooth(float2 p,float n,float a)
 {
    float k=cos(n*(atan2(p.y,p.x+.00001)+a));
    return smoothstep(.12,.22,k);
 }
 float glint(float2 p)
 {
    float2 q=abs(p);
    return saturate(1-length(p)-10*min(q.x,q.y));
 }
 float arcNoise(float u,float seed)
 {
    float k=floor(u);
    float2 n=frac(sin((float2(k,k+1)+seed)*31.731)*1247.31);
    return lerp(n.x,n.y,frac(u))-.5;
 }
 half4 frag(v2f i):SV_Target
 {
    float mode=_Clock.x,t=_Clock.y,phase=_Clock.w;
    float3 gold=float3(1,.55,.07), cyan=float3(.02,.76,1), green=float3(.05,1,.46);
    float2 p=i.uv;
    float3 col=0;
    float alpha=0;
    if(mode==17)
    {
        float u=p.x/2.6+.5, y=p.y*8.85;
        float seed=floor(t*24)*3.17;
        float envelope=saturate(6*u)*saturate(6-6*u);
        float spine=4.9*arcNoise(u*8,seed)+2.15*arcNoise(u*17,seed+5)+arcNoise(u*36,seed+11);
        float d=abs(y-spine*envelope);
        float w=.84+.24*cos(u*23+t*56);
        float white=band(d,1.03*w);
        float blue=band(d,1.62*w)+.62*exp(-d*.49);
        float fork=0;
        [unroll] for(int j=0;j<4;j++)
        {
            float f=(u-.19*j-.045)*4;
            float s=(j%2==0?1:-1);
            float b=spine*envelope+s*(f*(4+j%2)+arcNoise(f*6,seed+j)*min(3,10*abs(f)));
            fork+=band(y-b,.48)*step(0,f)*saturate(1-f);
        }
        col=float3(.015,.74,1)*(blue+fork)+float3(1.65,1.2,.55)*(white+.63*fork);
        alpha=saturate(blue+white+fork);
    }
    else if(mode>=15)
    {
        float r=length(p), a=atan2(p.y,p.x+.00001);
        float3 honey=float3(1,.48,.035);
        float3 light=float3(1,.96,.67);
        if(mode==15 || mode==19)
        {
            float ring=band(r-.9,.064);
            float marks=mode==19?0:tooth(p,12,t*3)*band(r-.91,.15);
            col=honey*(ring+marks+exp(-abs(r-.9)*13)*.56)+light*band(r-.9,.031);
            if(mode==15) col+=cyan*band(r-.68,.05)*(.8+.2*cos(6*a+t*16));
        }
        if(mode==16)
        {
            float m=tooth(p,10,t*4);
            float edge=band(r-.88-.14*m,.027)+band(r-.95,.095)*band(cos(10*(a+t*4))-.17,.16);
            float ticks=tooth(p,18,-t*3)*band(r-.78,.081);
            col=honey*(edge+ticks+.6*exp(-abs(r-.89)*10))+light*edge*.62;
            col+=cyan*(band(r-.58,.031)+band(r-.42,.037)*tooth(p,8,-t*5)+1.8*exp(-r*5));
            col+=glint(p*1.6)*1.8;
        }
        if(mode==18)
        {
            float f=saturate(t*4);
            float rays=pow(saturate(cos(13*a+sin(7*a)*2)),14)*band(r-.74,.34);
            col=cyan*(1.7*exp(-r*6)*saturate(1-t*13)+band(r-.52-.4*f,.042)*(1-f));
            col+=(honey+light*.58)*rays*(1-f);
        }
        [unroll] for(int k=0;k<9;k++)
        {
            float theta=k*2.4+t*2;
            float2 dir=float2(cos(theta),sin(theta));
            float2 q=p-dir*(mode==18?.48+.6*frac(k*.76+t*1.8):.91);
            float g=glint(q*(mode==19?6:8));
            col+=(k%3==1 && mode!=19?cyan:honey)*(g*2+exp(-length(q)*14)*.6)+light*g;
            if(mode==16 || mode==18)
            {
                float along=dot(p,dir),side=dot(p,float2(-dir.y,dir.x));
                float bolt=band(side-.14*arcNoise(along*13,k+floor(t*18)),.024)*band(along-.85,.29);
                col+=(mode==16?cyan:honey)*bolt*1.65;
            }
        }
    }
    else if(mode>=13)
    {
        // Brake throws sparks back along the track. The vortex releases a radial pulse.
        bool brake=mode==13;
        float2 q=p*float2(1,1.45);
        float r=length(q);
        float a=atan2(q.y,q.x+.0001);
        float rays=pow(saturate(cos(21*a+sin(a*9)*2)),12);
        float mask=brake?smoothstep(.04,.33,-p.x+.24*p.y)*smoothstep(-.13,.04,p.y):1;
        float flare=(rays+exp(-r*5))*saturate(1-r)*mask;
        col=gold*(flare*2.1+exp(-r*7)*1.5)+flare*.8;
        if(!brake) col+=cyan*band(r-.2-2.3*t,.05);
        [unroll] for(int k=0;k<9;k++)
        {
            float u=2.4*k;
            float2 loc=brake?float2(-.17-k*.092,.08+.1*sin(u)):float2(cos(u),sin(u)*.61)*.92;
            loc.y+=t*.42;
            float dust=band(length(p-loc),.11+t*.18)*.48;
            col+=dust*float3(1,.91,.83);
            alpha+=dust;
        }
        alpha+=flare;
    }
    else if(mode==9) // translucent upward projection under the drone
    {
        float h=saturate(p.y/2.6+.5), edge=1-h;
        float x=p.x/max(.02,edge);
        float rays=pow(saturate(.5+.5*cos(17*x+sin(t*2))),6);
        float glow=saturate((1-abs(x))*6)*(.08+.19*rays+.17*h);
        col=lerp(green,float3(1,1,.45),h)*glow;
        alpha=glow*.4;
    }
    else if(mode==10)
    {
        float d=min(max(abs(p.x)-.18,abs(p.y)-.65),max(abs(p.y)-.18,abs(p.x)-.65));
        col=green*exp(-length(p)*2)+float3(.8,1,.84)*band(max(d,0),.08);
        alpha=.8*band(max(d,0),.1);
    }
    else if(mode==11) // jet in local space, moving to the right
    {
        float u=saturate(.5+p.x/2.6);
        float v=p.y+.09*sin(t*46+u*19);
        float jets=abs(abs(v)-.22);
        float flame=exp(-jets*9)*u*2;
        float streak=pow(saturate(.5+.5*sin(38*p.y+4*u+t*27)),14)*u;
        col=cyan*flame+gold*streak+band(jets,.08)*u*u;
        alpha=.55*saturate(flame+streak);
    }
    else
    {
        float2 q=p;
        if(mode!=1 && mode!=12) q.y*=1.62;
        float r=length(q),a=atan2(q.y,q.x+.00001);
        float k=tooth(q,mode==12?8:14,t*.44);
        float ring=band(r-.9,.017)+band(r-.72,.009)*.64;
        float rim=band(r-.92-.12*k,.019)+band(r-.9,.11)*.26;
        float tick=band(r-.81,.075)*step(.97,cos(a*48+t*2));
        float cogs=band(r-.965,.086)*k;
        col=gold*(ring+rim+tick+cogs*.64+exp(-abs(r-.92)*19)*.51)+.32*(ring+rim+cogs);
        alpha=.38*saturate(ring+rim+cogs+tick);
        if(mode==4)
        {
            float s=a*3-r*6-t*5;
            float swirl=pow(saturate(.5+.5*cos(s)),14)*band(r-.56,.43);
            col+=float3(.32,.04,.68)*saturate(1-r)+cyan*(swirl+.3*band(r-.64,.06))+.09*swirl;
            alpha+=.45*saturate(1.12-r);
        }
        if(mode==7)
        {
            col=green*(ring+.8*rim+.28*step(r,.92)+exp(-abs(r-.85)*13)*.4)+.5*ring;
            alpha=.22*step(r,.91)+.4*ring;
            float ang=round((a+t*.3)*.95493)*1.04719755-t*.3;
            float2 z=(q-float2(cos(ang),sin(ang))*.84)*9;
            col+=gold*(band(length(z)-.71,.17)+band(length(z)-.87,.18)*tooth(z,8,t))+.3*tick;
        }
        if(mode==1 || mode==8)
        {
            col+=cyan*(band(r-.44,.021)+band(r-.34,.016)+glint(q*2.9)*1.8);
            col+=gold*cogs*.65;
        }
        if(mode==12) { col=gold*(ring+2*cogs+rim+band(r-.55,.05)); alpha=.3*ring; }
        [unroll] for(int j=0;j<10;j++)
        {
            float a1=2.4*j+phase,f=frac(t*.83+j*.37);
            float2 loc=float2(cos(a1),.55*sin(a1))*(.6+.1*(j%5));
            loc.y+=f*.59;
            col+=((j%2)==0?gold:cyan)*glint((p-loc)*13)*sin(f*3.14)*1.7;
        }
    }
    // Preserve the hue of brass and cyan on bright sand, including in bloom.
    if(mode==17) return half4(min(col,1.15),saturate(alpha*.84))*saturate(_Clock.z);
    float peak=max(col.r,max(col.g,col.b));
    col*=min(1.0,1.16/max(.01,peak));
    alpha=max(alpha,.8*saturate(peak));
    return half4(col,saturate(alpha))*saturate(_Clock.z);
 }
 ENDCG
 }
 }
}
