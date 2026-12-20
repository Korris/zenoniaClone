Shader "ZenoniaProto/CycloneVortex"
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
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Flight;
            struct V { float4 pos:POSITION; float3 uv:TEXCOORD0; float4 color:COLOR; };
            struct F { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float4 color:COLOR; };
            F vert(V v)
            {
                F o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            float4 frag(F f):SV_Target
            {
                float2 p=f.uv.xy*2-1;
                float k=f.uv.z, opacity=f.color.a;
                float r=length(p);
                float3 gold=float3(1,.56,.09), white=float3(1,.99,.84);
                if(k<.5)
                {
                    float rim=exp(-abs(r-.826)*100);
                    float shock=exp(-abs(r-_Flight.y*.86)*38)*step(.001,_Flight.y);
                    return float4(lerp(float3(.32,.16,.11),gold,saturate(rim+shock)),opacity*(rim*.37+shock+.21*saturate(1-r*r)));
                }
                if(k<1.5)
                {
                    float u=frac((atan2(p.y,p.x+.00001)-_Flight.x)*.159155);
                    float tail=1-smoothstep(.05,.44+.16*_Flight.w,u);
                    float edge=.83-.13*u;
                    float d=(edge-r)/max(.04,tail);
                    float streak=exp(-abs(d)*94)+.48*exp(-abs(d-.087)*139);
                    float shine=exp(-abs(d-.026)*19);
                    float wind=smoothstep(.21,.62,r)*(1-smoothstep(edge-.06,edge,r));
                    float3 tint=lerp(float3(.48,.77,1),gold,shine);
                    return float4(lerp(tint,white,saturate(streak)),opacity*tail*saturate(streak+.55*shine+.26*wind));
                }
                if(k<2.5) return float4(white,opacity*.64*exp(-abs(p.x)*5)*saturate(1-abs(p.y)));
                if(k<3.5)
                {
                    float rays=pow(abs(cos(atan2(p.y,p.x+.00001)*7)),10);
                    return float4(lerp(white,gold,r),opacity*saturate(1-r)*(rays+exp(-r*4)*2));
                }
                return float4(lerp(white,gold,r),opacity*saturate(2-2*abs(p.x)-3*abs(p.y)));
            }
            ENDCG
        }
    }
}