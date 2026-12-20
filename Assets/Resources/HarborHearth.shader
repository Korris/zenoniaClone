Shader "ChristmasHarbor/Hearth"
{
    Properties { [PerRendererData] _MainTex ("Atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img i):SV_Target
            {
                // Local UV within the 490x440 hearth cut. Keep logs and stones fixed.
                float2 p=(i.uv*1254-float2(100,91))/float2(490,440);
                float t=_Time.y;
                float heat=smoothstep(.47,.81,p.y);
                float a=13*p.y-7*t, b=22*p.y-10.4*t+13*p.x;
                float2 drift=float2(.045*sin(a)+.024*sin(b)+.028*sin(3.7*t),
                    .068+.043*sin(17*p.x-5*t+2*sin(a))+.033*cos(b));
                float2 uv=i.uv+heat*drift*float2(490,440)/1254;
                fixed4 col=tex2D(_MainTex,uv);
                col.a*=1-smoothstep(1.0,1.01,p.y+heat*drift.y);
                col.g*=1+heat*.12*sin(b);
                return col;
            }
            ENDCG
        }
    }
}
