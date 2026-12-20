Shader "ChristmasHarbor/Water"
{
    Properties { [PerRendererData] _MainTex ("Ground", 2D) = "white" {} }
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
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.color=v.color;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=i.uv;
                fixed4 base=tex2D(_MainTex,uv);
                float water=smoothstep(.06,.34,base.b-base.r)*(1-smoothstep(.46,.54,uv.y));
                float t=_Time.y;
                float2 p=uv*float2(1536,1024);
                float2 wave=float2(sin(p.y*.18+t*2+sin(p.x*.042+t)),cos(p.x*.07+p.y*.12+t*1.6));
                fixed4 sea=tex2D(_MainTex,uv+wave*float2(.0013,.001));
                return lerp(base,sea,water)*i.color;
            }
            ENDCG
        }
    }
}
