Shader "ZenoniaProto/RocketDash"
{
 Properties { [PerRendererData] _MainTex ("Plane",2D)="white" {} _State("Phase time opacity facing",Vector)=(0,0,0,1) }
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
 float4 _State;
 struct v2f {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
 v2f vert(float4 vertex:POSITION,float2 uv:TEXCOORD0) {
    v2f o; o.pos=UnityObjectToClipPos(vertex); o.uv=uv; return o;
 }
 float edge(float d,float w){return 1-smoothstep(.18*w,w,abs(d));}
 float star(float2 q){return saturate(1-length(q)-9*min(abs(q.x),abs(q.y)));}
 float cog(float2 q,float angle){
    float r=length(q),a=atan2(q.y,q.x+.00001)+angle;
    float k=smoothstep(.05,.2,cos(a*12));
    return smoothstep(-.03,.04,q.y)*(edge(r-.74,.039)+edge(r-.86-.12*k,.044)+.17*edge(r-.82,.14));
 }
 half4 frag(v2f i):SV_Target
 {
    float mode=_State.x,t=_State.y;
    float2 p=2*i.uv-1;
    float3 gold=float3(1,.51,.055),ice=float3(.035,.78,1);
    float3 col=0; float alpha=0;
    if(mode==0 || mode==4 || mode==5)
    {
        float u=mode==4?saturate((t-.42)*1.55):0;
        float r=length(p),a=atan2(p.y,p.x+.000001);
        float radius=mode==0?.54+.26*smoothstep(0,.14,t):.76+.11*u;
        float k=cos(12*a);
        float rim=edge(r-radius,.021)+.46*edge(r-radius+.07,.013);
        float sparkle=pow(saturate(k),6)*edge(r-radius,.12);
        if(mode==4) rim*=smoothstep(u-.2,u+.12,.53+.46*sin(9*a+u*4));
        col=gold*(rim+sparkle+exp(-abs(r-radius)*24)*.42)+.55*sparkle;
        if(mode==0)
        {
            float2 v=float2(abs(p.x)-radius,p.y);
            col+=gold*edge(v.x,.014)*step(0,v.y)*saturate(1-v.y*1.4);
            col+=star(v*5);
        }
        if(mode==5) col+=ice*(edge(r-.47,.2)+exp(-r*2));
    }
    else if(mode==1 || mode==6)
    {
        // Broad light close to the sole, irregular pointed tongues away from it.
        float x=.94-i.uv.x;
        float life=saturate((t-.16)*4);
        float y=p.y+x*(mode==1?.28:-.20);
        float roll=sin(x*19-t*88)+.55*sin(x*34-t*103);
        y+=.048*x*roll;
        float d=abs(y);
        float width=.04+.21*saturate(1-x*1.32)+.058*roll;
        float mask=smoothstep(-.055,.018,x)*(1-smoothstep(.42,.91,x));
        float core=(1-smoothstep(width*.21,width+.02,d))*mask;
        float halo=exp(-d*4.3)*mask;
        float3 blue=float3(.005,.56,1);
        col=blue*halo*1.23+float3(.04,.95,1)*core+.88*core*saturate(1-x*3);
        [unroll] for(int j=0;j<7;j++)
        {
            float v=frac(j*.618);
            float f=x/(.44+.48*frac(v*4+life*.4));
            float dist=y-(v-.5)*(.31+.78*x)-x*.05*sin(j*24+t*64);
            float wave=edge(dist,.012+.052*saturate(1-f))*saturate(1-f*f)*step(0,x);
            col+=(j%3==0?ice:float3(1,.56,.09))*wave*1.58;
        }
        col+=float3(.66,1,1)*star(float2(x,y)*float2(7,1.4));
        alpha=max(core,.46*halo);
    }
    else if(mode==7)
    {
        float2 v=p*float2(_State.w,1);
        v.y+=v.x*.22+.053*sin(v.x*11+t*16);
        float shape=4, lit=4;
        [unroll] for(int j=0;j<7;j++)
        {
            float a=2.4*j+t*2.8;
            float2 c=float2(.48*cos(a),.26*sin(a)-.18*cos(a));
            float radius=.32+.17*frac(j*.618);
            float2 delta=(v-c)*float2(1.45,1);
            shape=min(shape,length(delta)-radius);
            lit=min(lit,length(delta-float2(.08,.16))-radius*.92);
        }
        float body=1-smoothstep(-.09,.06,shape);
        float light=1-smoothstep(-.19,.07,lit);
        alpha=body*.69;
        col=lerp(float3(.58,.51,.59),float3(1,.94,.88),light)*alpha;
        col+=float3(.98,.80,.55)*.28*body*edge(lit,.055);
    }
    else if(mode==2)
    {
        // Distances in game units, behind and above the trailing boot.
        float2 q=p*float2(31.5,18*_State.w)-float2(12,-9);
        float life=saturate((t-.16)/.26);
        float x=-q.x;
        float2 hub=(q-float2(-4,15)) / 6.4;
        hub.y-=hub.x*.09;
        float rim=cog(hub,life*.88);
        float glint=edge(q.y-15-.09*(q.x+4),.26)*saturate(1-abs(q.x+4)*.044);
        col=(gold+.22)*(rim*1.56+glint*1.8);
        col+=gold*.34*exp(-abs(length(hub)-.87)*7)*smoothstep(-.12,.12,hub.y);
        [unroll] for(int k=0;k<12;k++)
        {
            float seed=frac(k*.618);
            float u=frac(seed+life*(.58+.25*seed));
            float h=k<8?1.6+seed*10:14+seed*3;
            float2 dotpos=float2(34*u-9,h+.065*(34*u-9));
            float2 v=float2(x,q.y)-dotpos;
            v.y-=v.x*.065;
            float f=saturate(1-abs(v.x)/(6+13*seed));
            float stroke=edge(v.y,.05+.31*f)*f;
            float3 tint=k<8?float3(.02,.77,1):gold;
            float shine=star(v*float2(.39,.55));
            col+=tint*(stroke*1.6+shine+exp(-abs(v.y)*1.52)*.38*f)*sin(u*3.14);
            col+=shine*.62;
        }
        [unroll] for(int n=0;n<12;n++)
        {
            float f=frac(n*.382);
            float u=frac(f+life*1.18);
            float d=q.y-(f-.48)*(.6+x*.33);
            float trail=saturate(1-abs(x-u*32)/(3+8*f));
            col+=(gold+.13)*edge(d,.08+.23*trail)*trail*1.62;
            col+=gold*star(float2(x-u*32,d)*float2(.43,.75));
        }
    }
    else
    {
        const bool brake=true;
        if(brake) p.x*=_State.w;
        float age=brake?saturate((t-.42)*2.6):saturate((t-.16)*4);
        float2 origin=brake?float2(.485,-.465):float2(.39,-.38);
        float2 q=p-origin;
        float dust=0,shade=0;
        [unroll] for(int j=0;j<10;j++)
        {
            float s=frac(j*.618);
            float2 c=float2(-.19-.54*s-age*.14,-.47+.21*sin(j*4.1)+age*.19);
            float2 v=(p-c)*float2(1.65,1);
            float radius=(.1+.07*frac(j*.37))*(.48+age);
            dust=max(dust,1-smoothstep(radius*.78,radius,length(v)));
            shade=max(shade,1-smoothstep(radius*.56,radius,length(v-float2(.018,.058))));
        }
        alpha=dust*.73;
        col=lerp(float3(.49,.43,.49),float3(1,.94,.87),shade)*alpha;
        float2 hub=(p-(brake?float2(-.09,.13):float2(.08,.26)))*float2(3.9,2.1);
        col+=(gold+.18)*cog(hub,t*3.2)*1.65;
        float rays=0;
        [unroll] for(int k=0;k<16;k++)
        {
            float seed=frac(k*.61803);
            float h=frac(k*.397);
            float x=-q.x;
            float dist=x/(.34+seed*.97);
            float slope=brake?(.1+2.38*h*h):(.016+.13*h);
            float y=q.y-x*slope;
            float phase=frac(seed+age*.87);
            float f=saturate(1-dist)*step(0,x);
            rays+=edge(y,.016+.049*f)*f*(.44+.78*edge(dist-phase,.31));
            if(brake) rays+=edge(y,.02)*edge(dist-phase,.2)*step(0,x);
            rays+=star(float2(dist-phase,y)*float2(9,11));
            if(!brake)
            {
                float2 v=float2(p.x+.84-h*1.23+age*.2,p.y+.37-seed*.85);
                col+=(h>.52?ice:gold)*(edge(v.y,.014)*edge(v.x,.59)+star(v*float2(8,5)));
            }
        }
        float flash=exp(-length(q*float2(1,1.45))*8);
        col+=gold*(rays+flash*2)+.74*flash+.42*max(0,rays-1);
    }
    float peak=max(col.r,max(col.g,col.b));
    float fade=saturate(_State.z)*smoothstep(0,.07,1-max(abs(p.x),abs(p.y)));
    return half4(min(col,1.42),max(alpha,.85*saturate(peak)))*fade;
 }
 ENDCG
 }
 }
}
