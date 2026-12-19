Shader "ZenoniaProto/ClericBodyAura"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Aura, _Arrival;
            struct V {float4 vertex:POSITION; float3 uv:TEXCOORD0;};
            struct F {float4 pos:SV_POSITION; float4 data:TEXCOORD0;};
            F vert(V v)
            {
                F o;
                float a=v.uv.x, h=v.uv.y, t=_Aura.x;
                float2 dir=v.vertex.xy;
                float2 xy;
                float opacity;
                if(v.uv.z<.5)
                {
                    // A lifting, tapered stroke with a moving highlight.
                    float twist=a+1.59*t+4.4*(1-smoothstep(0,1.12,_Arrival.x));
                    float rise=smoothstep(0,.77,_Arrival.x);
                    float radius=12.9+4*(1-rise)+.68*sin(2*twist);
                    xy.x=dir.x*radius;
                    xy.y=2.5+rise*6.9+dir.y*3.7+sin(twist)*(3.25+2.7*sin(3.14159*rise))+.65*sin(2*twist+.6*t)+h*2.85;
                    opacity=_Aura.y;
                }
                else
                {
                    // Curved glass: the edges recede toward the shoulders and the feet.
                    float radius=15.1+8*(1-smoothstep(0,.67,_Arrival.y))-5.9*h*h+.42*sin(t*1.67)+.86*_Aura.w;
                    xy.x=dir.x*radius;
                    xy.y=11.7+dir.y*3.8+h*11.7;
                    opacity=_Aura.z;
                }
                if(opacity<.001) xy=0;
                o.pos=UnityObjectToClipPos(float4(xy,0,1));
                o.data=float4(a,h,v.uv.z,opacity);
                return o;
            }

            fixed4 frag(F i):SV_Target
            {
                float a=i.data.x, h=i.data.y, alpha=i.data.w, t=_Aura.x;
                float side=abs(cos(a));
                if(i.data.z<.5)
                {
                    float twist=a+1.59*t+4.4*(1-smoothstep(0,1.12,_Arrival.x));
                    float sweep=.5+.5*cos(2*twist+.47*sin(t*.84));
                    float taper=smoothstep(.08,.97,sweep);
                    float spec=pow(sweep,14)*(.58+.42*side);
                    float surge=1-smoothstep(.46,1.2,_Arrival.x);
                    float strand=1-smoothstep(.028,.17,abs(h)-(.14+.19*surge)*taper);
                    float veil=exp2(-6*h*h);
                    float thread=1-smoothstep(.01,.115,abs(h+.46*sin(twist)));
                    float3 c=lerp(float3(1,.41,.15),float3(1,.62,.13),veil);
                    c=lerp(c,float3(1,.97,.78),saturate(.23*strand+spec));
                    float ink=strand*.79+veil*.32+thread*.48;
                    return float4(c,alpha*saturate(ink)*(.31+.69*taper)*(.68+.32*side));
                }
                float hit=max(_Aura.w,.73*exp2(-19*pow(abs(_Arrival.y-.62),2)));
                float edge=pow(side,9);
                float glass=pow(side,3);
                float lip=(1-smoothstep(.012,.085,abs(h+.48)))*smoothstep(.45,.97,side);
                float glint=exp2(-65*pow(abs(h-.62*sin(2.24*t+cos(a))),2));
                float shine=exp2(-32*pow(abs(side-.973),2))*glint;
                float fade=1-smoothstep(.5,.99,abs(h));
                float3 blue=lerp(float3(.19,.48,.95),float3(.36,.91,1),saturate(glass+lip));
                blue=lerp(blue,float3(.91,1,1),saturate(edge*.56+shine+.8*hit+lip*.32));
                float opacity=fade*(.09*glass+.52*edge+.32*shine+.37*hit);
                opacity+=lip*(.08+.33*glass+.37*hit);
                return float4(blue,alpha*saturate(opacity));
            }
            ENDCG
        }
    }
}
