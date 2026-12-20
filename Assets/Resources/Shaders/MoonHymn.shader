Shader "ZenoniaProto/MoonHymn"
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
            float4 _Hymn;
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


            float stroke(float d,float w) { return 1-smoothstep(w,w+.009,abs(d)); }
            fixed4 frag(F i):SV_Target
            {
                float2 p=i.uv.xy*2-1;
                float r=length(p), a=atan2(p.y,p.x+.00001);
                float t=_Hymn.x, phase=_Hymn.y, flash=_Hymn.z;
                float opacity=i.color.a;
                float3 ivory=float3(1,.985,.86), gold=float3(1,.75,.31);
                float3 violet=float3(.38,.21,.74), sky=float3(.39,.86,1);
                if(i.uv.z>3.5)
                {
                    float ray=pow(saturate(.5+.5*cos(a*16)),9);
                    float light=exp2(-r*r*6)*(1+ray);
                    return float4(lerp(sky,ivory,saturate(light*1.7)),opacity*saturate(light*1.6)*(1-smoothstep(.76,1,r)));
                }
                if(i.uv.z>2.5)
                {
                    float spark=1-smoothstep(.8,1.1,abs(p.x*p.y)*14+r);
                    return float4(lerp(gold,ivory,spark),opacity*(spark+.35*exp2(-r*r*6)));
                }
                if(i.uv.z>1.5)
                {
                    // Curved shaft, separated barbs and a sunlit edge.
                    float u=i.uv.x;
                    float y=p.y-.38*p.x*p.x+.16;
                    float w=pow(saturate(1-p.x*p.x),.71)*(.94-.49*u);
                    float notch=pow(saturate(.5+.5*cos(66*u-6*abs(y))),10)*.16;
                    float edge=abs(y)-w+notch*smoothstep(.15,.56,abs(y));
                    float3 c=lerp(violet,sky,smoothstep(0,.67,u+.29*y));
                    c=lerp(c,ivory,smoothstep(.25,.94,u+.62*y)+.18*stroke(y,.014));
                    c=lerp(c,lerp(gold,ivory,u),stroke(edge+.054,.038));
                    return float4(c,opacity*(1-smoothstep(-.033,.02,edge)));
                }
                if(i.uv.z>.5)
                {
                    float moon=max(r-.74,.64-length(p-float2(.22,.31)));
                    float2 q=p-float2(.19,.27);
                    float star=1-smoothstep(.32,.39,length(q)+abs(q.x*q.y)*27);
                    float halo=exp2(-r*r*4);
                    float crescent=1-smoothstep(-.015,.012,moon);
                    return float4(lerp(gold,ivory,saturate(.62+sin(5*a)*.35+star)),
                        opacity*saturate(crescent+star+.38*halo));
                }
                // Two offset rows of lancet windows form a rotating rose window.
                float angle=a-.19*t;
                float sector=abs(frac(angle*1.909859+.5)-.5);
                float inner=abs(frac(angle*1.909859)-.5);
                float pane=abs(r-.57)*2.85+sector*1.96;
                float bud=abs(r-.34)*3.2+inner*2.05;
                float rim=stroke(r-.91,.009)+stroke(r-.863,.004)+stroke(r-.23,.007);
                float seams=max(stroke(pane-1,.025),stroke(bud-1,.024));
                float chime=pow(saturate(.5+.5*cos(12*angle)),9)*stroke(r-.889,.032);
                float crest=exp2(-145*(r-phase)*(r-phase))*(1-phase);
                float glow=pow(saturate(1-pane),2)+.6*pow(saturate(1-bud),2);
                float3 glass=lerp(float3(.16,.105,.41),violet,.52+.48*sin(6*angle));
                glass=lerp(glass,sky,saturate(glow+.59*crest+.22*sin(r*18-t*3)));
                float gild=saturate(seams+rim+chime);
                glass=lerp(glass,lerp(gold,ivory,.5+.5*cos(angle*3+t*3)),gild);
                glass=lerp(glass,ivory,saturate(flash*.62+crest*.42));
                float alpha=(1-smoothstep(.86,.98,r))*(.55+.26*glow+.2*crest)+gild*.51;
                return float4(glass,opacity*saturate(alpha));
            }
            ENDCG
        }
    }
}
