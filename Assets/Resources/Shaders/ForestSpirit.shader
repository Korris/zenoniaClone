Shader "ZenoniaProto/ForestSpirit"
{
    Properties { _MainTex ("Forest", 2D) = "white" {} }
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
            float4 _Grove, _Pose;
            float _Spread;

            float2 pivotTurn(float2 p,float2 pivot,float angle)
            {
                float sn,cs;
                sincos(angle,sn,cs);
                p-=pivot;
                return pivot+float2(cs*p.x-sn*p.y,sn*p.x+cs*p.y);
            }

            float2 skinStag(float2 p)
            {
                float t=_Grove.x;
                float shoulder=smoothstep(210,416,p.x);
                float planted=1-smoothstep(382,584,p.y);
                float2 stepOffset=float2(16,9+36*shoulder)*_Pose.x;
                float idle=smoothstep(1.55,2.53,t);
                float farewell=smoothstep(-2,-.86,_Grove.w);
                float breath=sin(2.85*t-.6*shoulder);
                stepOffset.y+=lerp(4*sin(5*t+.002*p.x),breath*(3+4*shoulder),idle);
                stepOffset.x+=idle*5*sin(2.2*t);
                float2 q=p;
                // Two short ear flicks, independent of the slower neck movement.
                float ear=1-smoothstep(.56,1.16,length((p-float2(391,183))/float2(46,26)));
                float flick=exp2(-95*(t-3.24)*(t-3.24))+exp2(-130*(t-5.66)*(t-5.66));
                q=lerp(q,pivotTurn(q,float2(422,194),.32*flick),ear);
                // Head and antlers turn as a unit. The poll is carried by the neck.
                float head=1-smoothstep(242,303,p.y);
                float neck=(1-smoothstep(241,393,p.y))*max(1-smoothstep(230,286,p.y),smoothstep(285,390,p.x));
                float lift=lerp(.105*sin(5.6*t),.058*breath+.047*sin(1.65*t)-.07,idle)*(1-_Pose.y);
                lift=lerp(lift,.18,farewell);
                q.x+=head*idle*(1-farewell)*9*sin(2.07*t);
                q=lerp(q,pivotTurn(q,float2(439,212),.53*_Pose.z-lift*.4),head);
                q=lerp(q,pivotTurn(q,float2(385,342),.79*_Pose.y-lift),neck);
                q+=stepOffset*planted;
                // Foreknees flex while the fetlocks remain planted.
                float knee=saturate(1-abs(p.y-473)/113);
                q.x+=knee*shoulder*_Pose.x*(14+18*smoothstep(371,407,p.x));
                float tail=(1-smoothstep(108,182,p.x))*smoothstep(324,516,p.y);
                q+=tail*float2(18*sin(t*3.7-p.y*.012),-15+14*cos(t*3.1-p.y*.01));
                return q;
            }
            sampler2D _MainTex;
            struct V {float4 vertex:POSITION; float3 uv:TEXCOORD0; float4 color:COLOR;};
            struct F {float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float4 color:COLOR;};
            F vert(V v)
            {
                F o;
                bool deer=v.uv.z>.5 && v.uv.z<1.5 && v.uv.y>.5;
                if(deer) v.vertex.xy=skinStag(v.vertex.xy);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.color=deer ? float4(1,1,1,_Pose.w) : v.color;
                return o;
            }



            fixed4 frag(F i):SV_Target
            {
                float2 p=i.uv.xy*2-1;
                float r=length(p), a=atan2(p.y,p.x+.00001);
                float t=_Grove.x, phase=_Grove.y, hit=_Grove.z;
                float alpha=i.color.a;
                float3 honey=float3(1,.78,.15), mint=float3(.23,1,.78), whiteGold=float3(1,1,.8);
                if(i.uv.z>5.5)
                {
                    float y=p.y-.24*(1-p.x*p.x);
                    float edge=abs(y)-.57*(1-abs(p.x)*abs(p.x));
                    float3 blade=lerp(float3(.12,.54,.22),float3(.91,1,.35),saturate(.58+y));
                    if(i.uv.z>6.24) blade=lerp(float3(1,.52,.07),whiteGold,saturate(.56+y));
                    blade=lerp(blade,whiteGold,1-smoothstep(.01,.09,abs(y)));
                    return float4(blade,(1-smoothstep(-.05,.06,edge))*alpha);
                }
                if(i.uv.z>4.5)
                {
                    float u=saturate(hit*1.85);
                    float front=.11+.83*(1-(1-u)*(1-u));
                    float halo=exp2(-155*(r-front)*(r-front));
                    float sun=exp2(-r*r*_Spread*_Spread*lerp(33,7,smoothstep(-.18,.19,hit)))*(1-.79*smoothstep(.09,.35,hit));
                    float shaft=exp2(-p.x*p.x*_Spread*_Spread*122)*(1-smoothstep(.59,1,abs(p.y)))*(1-smoothstep(.05,.33,hit));
                    float rays=pow(saturate(.5+.5*cos(21*a+sin(a*7)+t*3)),6);
                    float shine=sun*(1.37+rays*.53)+shaft*.92+halo*.74;
                    float3 tint=lerp(float3(.18,1,.65),float3(1,.91,.35),saturate(shine));
                    tint=lerp(tint,float3(1,1,.95),smoothstep(.62,1.28,shine));
                    return float4(tint,saturate(shine)*(1-smoothstep(.84,1,r))*alpha);
                }
                if(i.uv.z>2.5)
                {
                    float core=1-smoothstep(.05,.22,r);
                    float glow=exp2(-r*r*6);
                    if(i.uv.z>3.5) core=max(core,1-smoothstep(.68,1,r+abs(p.x*p.y)*23));
                    return float4(lerp(honey,whiteGold,core),alpha*saturate(core+.61*glow));
                }
                if(i.uv.z>1.5)
                {
                    float rays=pow(saturate(.5+.5*cos(a*15+sin(9*a)+t)),5);
                    float glow=exp2(-r*r*5)*(1+.52*rays);
                    return float4(lerp(mint,whiteGold,saturate(glow*1.25)),alpha*saturate(glow*1.4)*(1-smoothstep(.74,1,r)));
                }
                if(i.uv.z>.5)
                {
                    fixed4 art=tex2D(_MainTex,i.uv.xy);
                    float stag=step(.5,i.uv.y);
                    float shimmer=exp2(-hit*hit*42);
                    if(stag>.5)
                    {
                        float height=(i.uv.y-.511)/.489;
                        float antlers=smoothstep(.69,.78,height);
                        float pulse=exp2(-phase*7)*smoothstep(1.4,2,t);
                        float fleck=sin(i.uv.x*230+t*4)*cos(i.uv.y*179-t*3);
                        float edge=height+.057*fleck-(_Grove.w+1.09)/.95;
                        float fire=1-smoothstep(.01,.17,abs(edge));
                        art.rgb=lerp(art.rgb,whiteGold,saturate(shimmer*.65+antlers*pulse*.87+fire*.8));
                        art.rgb+=honey*(antlers*pulse*.35+fire*.46);
                        alpha*=smoothstep(-.08,.04,edge);
                    }
                    return float4(art.rgb,smoothstep(.12,.86,art.a)*alpha);
                }
                float d=1.28*r+.034*sin(11*a+t)+.026*cos(7*a-t)+.013*sin(32*a+t);
                float leaf=sin(17*p.x+cos(p.y*26+t))*sin(21*p.y+t);
                float edge=1-smoothstep(.78,1.09,d+.042*leaf);
                float pool=exp2(-d*d*2.5);
                float wave=exp2(-105*(d-phase)*(d-phase))*(1-phase*.68);
                // Mark the gameplay radius inside the wider foliage.
                float vines=exp2(-420*pow(abs(1.325*r*_Spread-1+.032*sin(a*6+t)),2));
                float bud=pow(saturate(.5+.5*cos(24*a+4*t)),4);
                float3 c=lerp(float3(.02,.44,.3),float3(.49,.94,.38),saturate(.41+leaf*.24+wave+pool*.33));
                c=lerp(c,whiteGold,saturate(wave*.67+vines*(.76+bud*.3)));
                return float4(c,alpha*saturate(edge*(.47+.16*leaf+wave*.35)+vines*(.34+.55*bud)));
            }
            ENDCG
        }
    }
}
