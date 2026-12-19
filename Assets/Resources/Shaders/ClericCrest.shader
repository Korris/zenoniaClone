Shader "ZenoniaProto/ClericCrest"
{
    Properties {
        _MainTex ("Rites",2D)="white" {}
        _Motif ("Relic or transmitted light",2D)="white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Motif;
            float _Age;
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
            float4 frag(F f):SV_Target
            {
                float2 uv=f.uv.xy, p=uv*2-1;
                float k=f.uv.z, a=f.color.a;
                float3 warm=float3(1,.56,.09);
                float r=saturate(1-dot(p,p));
                if(k<3.5)
                {
                    float side=step(2.5,k);
                    float2 cell=floor(float2(uv.x+uv.y,uv.x-uv.y)*9);
                    float seed=frac(sin(dot(cell,float2(51.8,17.3)))*449.21);
                    float reveal=uv.y*.47+seed*.33+side*.19;
                    a*=smoothstep(reveal,reveal+.16,_Age)*(1-smoothstep(1.87+seed*.47,2.52+seed*.24,_Age));
                    float2 q=float2(lerp(.074+uv.x*.35,.61+uv.x*.25,side),.024+uv.y*.475);
                    float4 c=tex2D(_MainTex,q);
                    c.rgb+=float3(.7,.55,.39)*saturate(1-abs(_Age-1.24+uv.y*.27)*4);
                    return float4(c.rgb,c.a*a);
                }
                if(k<5.5)
                {
                    float2 q=float2(p.x/(1-.19*p.y),p.y);
                    float3 glass=tex2D(_Motif,.5+.5*q).rgb;
                    float intensity=max(glass.r,max(glass.g,glass.b));
                    float fade=1-smoothstep(.6,1,dot(q,q));
                    float through=smoothstep(.035,.66,intensity);
                    float3 tint=lerp(float3(.14,.105,.23),glass*1.22+.09,through);
                    return float4(tint,fade*a*(.44+.45*through));
                }
                if(k>16.5)
                {
                    float radial=length(p);
                    float rim=exp(-abs(radial-.88)*85);
                    float silk=exp(-abs(radial-.84)*14);
                    float edge=exp(-abs(radial-.77)*140);
                    return float4(1,.42+.55*rim,.13+.65*rim,a*saturate(rim+.48*silk+.76*edge));
                }
                if(k>12.5 && k<13.5)
                {
                    float4 blade=tex2D(_Motif,uv);
                    float sweep=(_Age-1.02)*2.4;
                    float glint=saturate(1-abs(uv.x-sweep)*9)*step(0,sweep);
                    return float4(blade.rgb+glint*float3(.85,.72,.38),blade.a*a);
                }
                if(k<6.5) return float4(warm,r*r*a);
                if(k<7.5)
                {
                    float y=abs(p.y);
                    return float4(lerp(float3(1,.99,.77),float3(1,.18,.22),smoothstep(.02,.64,y)),a*(1-smoothstep(.14,1,y)));
                }
                if(k<8.5)
                {
                    float x=p.x/(1.0-.54*p.y);
                    float beam=exp(-6*x*x)+.38*exp(-190*(x-.48)*(x-.48));
                    return float4(1,.96,.73,a*beam*smoothstep(0,.21,uv.y)*(1-smoothstep(.64,1,uv.y)));
                }
                float2 d=abs(p);
                if(k<9.5) return float4(1,.93,.58,a*(saturate(1-d.x-d.y-9*d.x*d.y)+.33*r*r));
                if(k>11.5)
                {
                    float2 q=p;
                    if(k<12.5)
                    {
                        float angle=_Age*.52;
                        q=mul(float2x2(cos(angle),-sin(angle),sin(angle),cos(angle)),q);
                    }
                    if(k>14.5)
                    {
                        a*=k>15.5 ? step(0,p.y) : 1-step(0,p.y);
                        q.x-=.056*sin(_Age*6)*(1-abs(q.x));
                    }
                    float2 tile=float2(k>14.5 ? .5 : 0,k<13.5 ? .5 : 0);
                    float4 c=tex2D(_MainTex,tile+.25+.247*clamp(q,-1,1));
                    return float4(c.rgb,c.a*a*(1-smoothstep(.93,1,max(abs(q.x),abs(q.y)))));
                }
                float3 gem=k<10.5?float3(.32,.87,1):float3(1,.5,.88);
                return float4(lerp(gem,1,step(p.x,p.y)*.66),a*(1-smoothstep(.84,1,d.x+d.y)));
            }
            ENDCG
        }
    }
}
