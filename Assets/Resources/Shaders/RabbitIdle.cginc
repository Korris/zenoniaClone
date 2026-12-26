// Front-facing rabbit. The scarf is the neck pivot and ear hinges sit behind the goggles.
float4 _RabbitFace, _RabbitToy;
float2 RabbitUV(float2 uv)
{
    float2 p=float2(uv.x,1-uv.y)*1254;
    float head=(1-smoothstep(168,197,p.y))*(1-smoothstep(279,294,p.x)*smoothstep(115,135,p.y));
    float2 v=p-float2(234,180);
    p+=head*float2(v.y,-v.x)*(.092*_RabbitFace.z);
    float ear=1-smoothstep(12,77,p.y);
    p.x+=ear*(p.x<221?-12:16)*_RabbitFace.w;
    p.y-=ear*max(0,_RabbitFace.w)*7;
    return float2(p.x/1254,1-p.y/1254);
}
float3 RabbitSmile(float3 rgb,float2 uv)
{
    float2 p=float2(uv.x,1-uv.y)*1254;
    float close=p.x<234?_RabbitFace.x:_RabbitFace.y;
    float2 q=p-float2(p.x<234?213:255,149);
    float patch=1-smoothstep(.86,1.09,length(q/float2(15.5,13)));
    float lash=1-smoothstep(1.1,2.9,abs(q.y+1-.043*q.x*q.x)+max(0,abs(q.x)-9));
    float3 skin=lerp(float3(.97,.62,.44),float3(1,.86,.66),saturate((q.y+11)/17));
    rgb=lerp(rgb,lerp(skin,float3(.24,.09,.13),lash),patch*close);
    float blush=1-smoothstep(.2,1,length((q-float2(0,11))/float2(10,5)));
    return lerp(rgb,float3(1,.39,.39),blush*close*.52);
}
float coat(float d,float aa){return 1-smoothstep(-aa,aa,d);}
half4 RabbitProp(float2 uv,float bounce)
{
    float2 p=2*uv-1;
    float aa=max(.014,fwidth(p.x));
    float3 outline=float3(.29,.12,.18);
    float3 c=0;
    float a=0;
    if (_RabbitToy.x==1)
    {
        float wing=.53+.42*sin(_RabbitToy.y*46);
        float2 w=float2(abs(p.x),p.y)-float2(.42,.34);
        float d=length(float2(w.x-.32*w.y,w.y/wing))-.34;
        a=coat(d,aa);
        c=lerp(outline,float3(.74,1,1),coat(d+.064,aa));
        float r=length(p);
        c=lerp(c,outline,coat(r-.45,aa));
        c=lerp(c,float3(1,.65,.18),coat(r-.365,aa));
        c=lerp(c,float3(.08,.38,.53),coat(r-.268,aa));
        c+=float3(.65,1,1)*coat(length(p-float2(-.05,.04))-.17,aa);
        a=max(a,coat(r-.45,aa));
    }
    else if (_RabbitToy.x==2)
    {
        float2 q=float2(abs(p.x),p.y-.56);
        float leaf=min(length(q*float2(2.1,1)),length(float2(q.x-.23-q.y*.6,q.y*.9)*float2(1.7,1)))-.32;
        a=coat(leaf,aa);
        c=lerp(outline,float3(.51,.83,.21),coat(leaf+.064,aa));
        float y=clamp(p.y,-.74,.12);
        float d=length(p-float2(0,y))-(.086+.302*(y+.74));
        a=max(a,coat(d,aa));
        c=lerp(c,outline,coat(d,aa));
        float3 flesh=lerp(float3(.88,.26,.055),float3(1,.69,.17),saturate(.56-p.x*2));
        flesh+=.28*coat(length((p-float2(-.15,.16))*float2(1,.58))-.068,aa);
        c=lerp(c,flesh,coat(d+.072,aa));
    }
    else
    {
        p.x=abs(p.x);
        float d=min(length(p-float2(.32,.23))-.44,max(p.y-.23,(p.x-p.y-.76)*.707));
        a=coat(d,aa);
        c=lerp(outline,float3(1,.3,.4),coat(d+.092,aa));
        c+=.6*coat(length(p-float2(.35,.43))-.1,aa);
    }
    return half4(UnitGradeApply(c,bounce)*a,a);
}
