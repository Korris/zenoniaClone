Shader "ZenoniaProto/StarTide"
{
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
            float4 _Tide;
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

            float band(float d,float w){return 1-smoothstep(w,w+.009,abs(d));}
            fixed4 frag(F i):SV_Target
            {
                float2 p=i.uv.xy*2-1;
                float d=length(p), a=atan2(p.y,p.x+.00001);
                float t=_Tide.x, phase=_Tide.y, release=_Tide.z;
                float alpha=i.color.a;
                float3 milk=float3(1,.99,.88), gold=float3(1,.73,.16);
                if(i.uv.z>3.5)
                {
                    float rays=pow(saturate(.5+.5*cos(5*a-1.57)),6);
                    float glow=exp2(-d*d*7)+rays*exp2(-d*d*3);
                    return float4(lerp(float3(.21,1,.96),milk,saturate(glow*1.45)),
                        saturate(glow*1.8)*(1-smoothstep(.72,1,d))*alpha);
                }
                if(i.uv.z>2.5)
                {
                    float glint=saturate(1-abs(p.x*p.y)*14-d*.8);
                    return float4(lerp(gold,milk,glint),alpha*glint*(1-smoothstep(.7,1,d)));
                }
                if(i.uv.z>1.5)
                {
                    float3 pearl=lerp(float3(.09,.64,.81),milk,saturate(.55+.5*p.y-.26*p.x));
                    pearl=lerp(pearl,milk,band(d-.68,.073)+.03);
                    float spec=1-smoothstep(.095,.24,length(p-float2(-.25,.31)));
                    return float4(lerp(pearl,1,spec),alpha*(1-smoothstep(.74,.95,d)));
                }
                if(i.uv.z>.5)
                {
                    // Rounded arms with a stippled ridge and an amber rim.
                    float b=abs(frac((a-1.5708)/1.25664+.5)-.5)*1.25664;
                    float2 q=d*float2(cos(b),sin(b));
                    float edge=length(q-float2(clamp(q.x-.07,.18,.78),0))-(.34-.31*q.x);
                    float3 c=lerp(float3(.68,.24,.08),float3(1,.49,.13),smoothstep(-.072,-.015,-edge-.06));
                    c=lerp(c,gold,saturate(.65+p.y*.43-q.y*3));
                    c=lerp(c,milk,band(edge+.062,.017)*.83);
                    float spots=length(float2(frac(q.x*6)-.5,q.y*6));
                    c=lerp(c,milk,(1-smoothstep(.15,.3,spots))*step(.25,q.x));
                    c=lerp(c,milk,1-smoothstep(.07,.17,d));
                    return float4(c,alpha*(1-smoothstep(-.02,.022,edge)));
                }
                float r=d*1.24;
                float curl=5*(a-.32*t-1.5708)+4*(1-r);
                float ripple=.036*sin(curl)+.016*sin(18*a+5*t)+.011*sin(37*a-3*t);
                float surge=smoothstep(0,.44,release);
                float edgeR=.96+ripple+.14*sin(surge*3.14159);
                float water=1-smoothstep(edgeR-.08,edgeR+.065,r);
                float foam=band(r-edgeR,.014)+.48*band(r-edgeR+.052,.006);
                float current=pow(saturate(.5+.5*cos(curl)),12)*smoothstep(.13,.76,r);
                float wave=band(r-phase*1.08+ripple*.44,.012)*(1-phase*phase);
                float2 v=p*15;
                float caustic=sin(v.x+sin(v.y+2*t))+sin(v.y*1.4+sin(v.x-t))+sin(v.x+v.y+t);
                float caustics=pow(saturate(1-abs(caustic)*.55),5);
                float3 sea=lerp(float3(.01,.46,.71),float3(.04,.91,.82),saturate(r+.28*current));
                sea=lerp(sea,float3(.83,1,1),saturate(foam+wave+.36*caustics+.38*current));
                sea=lerp(sea,gold,band(r-.79,.005)*current);
                float visibility=water*(.42+.31*r+.18*current+wave*.4)+foam*.52;
                return float4(sea,alpha*saturate(visibility));
            }
            ENDCG
        }
    }
}
