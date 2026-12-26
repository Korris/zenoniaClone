Shader "ZenoniaProto/TripleGearMine"
{
    Properties {
        [PerRendererData] _MainTex ("Plane",2D) = "white" {}
        _State ("Landing, burst, lens, triggered",Vector) = (0,-1,0,0)
    }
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
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(float4 vertex:POSITION,float2 uv:TEXCOORD0)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(vertex);
                o.uv=(uv-.5)*3.6;
                return o;
            }
            float star(float2 p)
            {
                float2 d=abs(p);
                return saturate(1-length(d)-12*min(d.x,d.y));
            }
            half4 frag(v2f i):SV_Target
            {
                float2 p=i.uv;
                float t=_State.x, age=_State.y;
                float3 gold=float3(1,.58,.105), ice=float3(.05,.78,1);
                float pulse=.82+.18*sin(t*9);
                if (_State.z>.5)
                {
                    p.y-=.09;
                    float beam=exp(-abs(p.x)*63)*saturate(1-p.y)*step(0,p.y);
                    float glow=exp(-length(p)*8);
                    float flash=star((p-float2(0,.46+.09*pulse))*float2(8,3));
                    return half4((gold*(beam+flash*2)+ice*(glow*2+beam*.6))*pulse,glow*.55+flash*.4)*smoothstep(.56,.69,t);
                }
                float2 q=p*float2(1,1.62);
                float r=length(q), a=atan2(q.y,q.x+.00001);
                float teeth=smoothstep(.01,.19,cos(a*12));
                float3 rgb=0;
                float alpha=0;
                if(age<0)
                {
                    float start=smoothstep(.04,.24,t);
                    float dist=abs(r-lerp(.36,1,start));
                    float ticks=step(.975,cos(a*24))*step(abs(r-.95),.065);
                    float2 axis=abs(q);
                    float tri=abs(min(axis.x,axis.y)+.64*(max(axis.x,axis.y)-1.11));
                    float marker=step(.94,r)*step(r,1.13)*saturate(1-tri*38);
                    float wire=saturate(1-dist*46)+ticks*.75+marker*1.5;
                    rgb=(gold*(wire+exp(-dist*13)*.44+.1*step(r,1))+.37*wire)*start*pulse;
                    alpha=(wire*.45+.08*step(r,1))*start;
                    float dust=saturate(1-t*4.4)*smoothstep(.15,.85,sin(9*a)+.45*cos(17*a))*exp(-abs(r-.35-t*2)*9);
                    rgb+=float3(1,.92,.79)*dust;
                    alpha+=dust;
                }
                else
                {
                    float burst=_State.w*(1-smoothstep(.07,.38,age));
                    float dist=abs(r-(.84+.17*teeth)*lerp(.93,1.16,burst));
                    float wire=saturate(1-dist/(.024+.075*burst));
                    rgb=gold*(wire*(.9+burst)+exp(-dist*14)*burst)+wire*burst*.6;
                    alpha=.48*wire;
                    [unroll] for(int k=0;k<12;k++)
                    {
                        float angle=k*2.4;
                        float2 pos=float2(cos(angle),.62*sin(angle))*(.45+.14*(k%4)+age*.64);
                        pos.y+=age*(.18+.17*(k%3));
                        float glint=star((p-pos)*8)*(.55+.45*sin(age*20+k));
                        rgb+=((k%2)==0?ice:gold)*glint*2;
                    }
                    return half4(rgb,alpha)*(1-smoothstep(.26,.95,age));
                }
                return half4(rgb,saturate(alpha));
            }
            ENDCG
        }
    }
}
