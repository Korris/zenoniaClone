Shader "ZenoniaProto/SunshoreStone"
{
    Properties { [PerRendererData] _MainTex ("Paint", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnitGrade.cginc"
            sampler2D _MainTex;
            struct Data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            Data vert(appdata_full v)
            {
                Data o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                half4 c = tex2D(_MainTex,i.uv);
                c.rgb = SunshorePropInk(_MainTex,i.uv,c);
                return c * i.tint;
            }
            ENDCG
        }
    }
}
