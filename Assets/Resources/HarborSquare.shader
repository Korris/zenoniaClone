Shader "ChristmasHarbor/Square"
{
    Properties
    {
        [PerRendererData] _MainTex ("Village", 2D) = "white" {}
        _Forest ("Winter coast", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Forest;
            float4 _MainTex_TexelSize;
            fixed4 frag(v2f_img i):SV_Target
            {
                // Only the central rectangle is playable. The outer coast has no town landmarks.
                float2 uv=(i.uv-.5)*3+.5;
                float2 d=_MainTex_TexelSize.xy;
                float2 outside=abs(uv-.5)-.5;
                float t=_Time.y;
                float2 p=uv*_MainTex_TexelSize.zw;
                float2 wave=float2(sin(p.y*.18+t*2+sin(p.x*.042+t)),cos(p.x*.07+p.y*.12+t*1.6));
                float2 edgeUV=float2(uv.x<.5 ? .49+uv.x*.96 : .51+(uv.x-1)*.96,uv.y);
                // Different sides of the painting meet the two shorelines.
                edgeUV.y+=lerp(.02,.07,step(.5,uv.x))*smoothstep(0,.15,uv.y)*(1-smoothstep(.28,.6,uv.y));
                if(outside.y>0) edgeUV.x=.5+(uv.x-.5)*.48;
                edgeUV.y=clamp(edgeUV.y,.002,.998);
                float3 coast=tex2D(_Forest,edgeUV+wave*d*(1-smoothstep(.17,.24,edgeUV.y))).rgb;
                float2 seam=outside+float2(.004*sin(p.y*.067),.004*sin(p.x*.087));
                float fade=smoothstep(-.024,.0,max(seam.x,seam.y));
                float2 q=clamp(uv,d,1-d);
                float3 base=tex2D(_MainTex,q).rgb;
                // Recover line contrast only while magnifying the original plate.
                float zoom=1-smoothstep(.45,1.1,length(ddx(p)));
                float2 h=float2(d.x,0),v=float2(0,d.y);
                float3 avg=.25*(tex2D(_MainTex,q+h).rgb+tex2D(_MainTex,q-h).rgb+
                    tex2D(_MainTex,q+v).rgb+tex2D(_MainTex,q-v).rgb);
                float3 ink=base+clamp((base-avg)*zoom*.85,-.095,.095);
                float sea=smoothstep(.12,.35,base.b-base.r)*(1-smoothstep(.27,.34,uv.y));
                float3 town=lerp(ink,tex2D(_MainTex,q+wave*d*1.35).rgb,sea);
                return fixed4(lerp(town,coast,fade),1);
            }
            ENDCG
        }
    }
}
