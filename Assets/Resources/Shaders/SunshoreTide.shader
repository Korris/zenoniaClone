Shader "ZenoniaProto/SunshoreTide"
{
    Properties { [PerRendererData] _MainTex ("Surface weights", 2D) = "white" {} }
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
            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Focus;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.world=mul(unity_ObjectToWorld,v.vertex).xy;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 p=i.world;
                float t=_Time.y;
                float2 q=p*.046;
                float ripple=sin(q.x+q.y*.63)+.53*sin(q.y*2.3-q.x*.7);
                float2 shift=float2(sin(q.y+.4*sin(q.x*2)),cos(q.x+q.y*.76));
                float4 surface=tex2D(_MainTex,i.uv+shift*_MainTex_TexelSize.xy*.88);
                float3 zone=surface.rgb;
                // R water, G sand, B grass. Only tint the transition between two surfaces.
                float shore=saturate(4*zone.r*zone.g);
                float moss=saturate(6*zone.b*zone.g)*smoothstep(-1.2,.86,ripple);
                float wash=zone.r+.079*sin(t*1.22+ripple)+.037*sin(q.y*5+t);
                float foam=(1-smoothstep(.012,.066,abs(wash-.4)))*shore;
                float2 d=(p-_Focus.xy)*_Focus.z;
                float radius=dot(d,d);
                float shade=smoothstep(.19,1.95,radius);
                float pool=exp2(-radius*3.8)*(.94+.06*ripple);
                // Pale sand in direct light, cooler penumbra outside the clearing.
                float3 rgb=lerp(float3(1,.97,.84),float3(.31,.36,.48),shade);
                float a=.098*shade+.22*pool;
                // Fixed world-space grain. Vary the edge of the ground cover without
                // drifting with the tide or painting the pier and stone paths.
                float2 cell=floor(p*1.18);
                float3 hash=frac(cell.xyx*float3(.1031,.1030,.0973));
                hash+=dot(hash,hash.yzx+33.33);
                float grain=frac((hash.x+hash.y)*hash.z);
                float sand=zone.g*(1-shore);
                moss*=.65+.7*grain;
                // Irregular paired ridges, interrupted by flat patches of dry sand.
                float band=p.y*.96+p.x*.31+2.2*sin(p.x*.081+p.y*.035)+.7*ripple;
                float ridges=smoothstep(.08,1.22,ripple)*sand*(1-.62*pool);
                float crest=pow(saturate(cos(band)),6)*ridges;
                float hollow=pow(saturate(cos(band+.92)),5)*ridges;
                float cream=sand*(.047+.034*grain+.21*pool)+.09*crest;
                float fleck=sand*.15*smoothstep(.987,1,grain);
                float depth=smoothstep(.025,.91,surface.a);
                float sea=zone.r*(1-shore)*lerp(.17,.32,depth);
                float3 seaColor=lerp(float3(.53,.89,.83),float3(.065,.33,.54),depth);
                float wet=shore*(1-smoothstep(.32,.63,wash));
                float w=.31*wet+.34*foam+.24*moss+cream+fleck+sea+.052*hollow;
                float3 c=rgb*a+float3(.31,.36,.38)*(.31*wet)+float3(.94,1,.96)*(.34*foam)
                         +float3(.46,.56,.18)*(.24*moss)
                         +float3(1,.957,.84)*cream+float3(.48,.30,.23)*fleck
                         +seaColor*sea+float3(.57,.38,.255)*(.052*hollow);
                return float4(c/max(.001,a+w),saturate(a+w));
            }
            ENDCG
        }
    }
}
