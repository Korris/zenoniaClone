Shader "ZenoniaProto/ButtercupBloom"
{
    Properties { _MainTex ("Buttercups and wings", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _BloomTime;
            float _ReleaseTime;
            struct V {float4 vertex:POSITION; float3 uv:TEXCOORD0; float4 color:COLOR;};
            struct F {float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float4 color:COLOR;};
            F vert(V v)
            {
                F o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            float bloomStroke(float d,float w) {return 1-smoothstep(w,w+.009,abs(d));}
            fixed4 frag(F i):SV_Target
            {
                float2 p=i.uv.xy*2-1;
                float t=_BloomTime.x, beat=_BloomTime.y, burst=_BloomTime.z;
                if(i.uv.z>4.5)
                {
                    float dt=_ReleaseTime;
                    float dist=length(p);
                    float travel=saturate((dt+.04)*1.95);
                    float frontRadius=.12+.83*(1-(1-travel)*(1-travel));
                    float rim=exp2(-145*(dist-frontRadius)*(dist-frontRadius));
                    float core=exp2(-dot(p,p)*lerp(23,4,smoothstep(-.25,.18,dt)));
                    float rays=pow(saturate(.5+.5*cos(atan2(p.y,p.x)*27+dist*5)),7);
                    float shine=core*(1.38+.32*rays)+rim*.52;
                    float3 lightColor=lerp(float3(.17,1,.54),float3(1,.99,.89),smoothstep(.25,1.08,shine));
                    return float4(lightColor,saturate(shine+.38*rim)*(1-smoothstep(.8,1,dist))*i.color.a);
                }
                if(i.uv.z>3.5)
                {
                    float drift=saturate((_BloomTime.w+1.2)*.95);
                    float haze=1-smoothstep(.06,.98,length(p)+.05*sin(p.x*11+t)*cos(p.y*9));
                    return float4(lerp(float3(.47,.79,.12),float3(1,.96,.56),drift),haze*i.color.a);
                }
                if(i.uv.z>2.5)
                {
                    float2 q=float2(abs(p.x),p.y);
                    float upper=length((q-float2(.47,.31))*float2(1,.98))-.47;
                    float lower=length((q-float2(.36,-.39))*float2(1,.96))-.36;
                    float wing=min(upper,lower);
                    float body=length(q*float2(1,.22))-.105;
                    float3 tint=i.uv.z<3.05 ? float3(1,.93,.49) :
                        (i.uv.z<3.15 ? float3(1,.68,.82) : float3(.63,.88,1));
                    float3 color=lerp(float3(.43,.31,.23),tint,smoothstep(.02,.19,min(-wing,body)));
                    return float4(color,(1-smoothstep(-.05,.06,min(body,wing)))*i.color.a);
                }
                if(i.uv.z<.5)
                {
                    fixed4 art=tex2D(_MainTex,i.uv.xy);
                    art.a=smoothstep(.29,.83,art.a);
                    return art*i.color;
                }
                if(i.uv.z>1.5)
                {
                    float x=abs(p.x), h=i.uv.y;
                    float halo=exp2(-12*x*x-32*(h-.26)*(h-.26));
                    float shaft=halo*.67+exp2(-x*x*8)*.64+exp2(-x*x*68)*.47;
                    float thread=pow(.5+.5*cos(x*42+t*3),6)*.27;
                    return float4(lerp(float3(1,1,.86),float3(.35,1,.57),smoothstep(.16,.83,x)),
                        saturate(shaft+thread)*smoothstep(0,.12,h)*(1-smoothstep(.6,1,x))*(1-smoothstep(.68,1,h))*i.color.a);
                }
                float r=length(p), a=atan2(p.y,p.x);
                float meadow=sin(p.x*13+t*.8)*cos(p.y*12)+.53*cos(19*a+r*18);
                float live=1-smoothstep(.86,1.02,r+.035*meadow);
                float front=saturate((t-.68)*.81);
                float garden=live*(1-smoothstep(front-.16,front+.1,r+.045*meadow));
                float pulse=bloomStroke(r-frac(t*.5)*1.08,.009)*live;
                float2 q=float2(cos(a+t*.24),sin(a+t*.24))*r;
                float side=abs(q.x)*.866;
                float star=max(bloomStroke(max(q.y,side-.5*q.y)-.325,.003),
                               bloomStroke(max(-q.y,side+.5*q.y)-.325,.003));
                float ink=max(max(bloomStroke(r-.95,.006),bloomStroke(r-.88,.003)),max(star,bloomStroke(r-.65,.004)));
                float3 lawn=lerp(float3(.24,.72,.15),float3(.67,1,.32),saturate(.54+.2*meadow+beat*.22));
                float3 c=lerp(float3(.12,.85,.56),lawn,garden);
                c=lerp(c,float3(.86,1,.71),saturate(ink+pulse*.55+burst*.84+beat*.16));
                float opening=1-smoothstep(-.35,.07,_ReleaseTime);
                float marks=bloomStroke(r-.785,.034)*smoothstep(.76,.93,cos(a*30-t*3));
                c=lerp(c,float3(.05,.56,.34),marks);
                ink=max(ink,marks);
                float alpha=opening*(live*.43+ink*.72+pulse*.47)
                    +garden*(.18+.12*meadow+beat*.12)*(1-smoothstep(.56,1,r))
                    +live*burst*.62;
                return float4(c,saturate(alpha)*i.color.a);
            }
            ENDCG
        }
    }
}
