Shader "ZenoniaProto/LionGreatsword"
{
    Properties
    {
        [PerRendererData] _MainTex ("Blade art", 2D) = "white" {}
        _Color ("Unit light", Color) = (1,1,1,1)
        _Royal ("Royal cape palette", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnitGrade.cginc"
            sampler2D _MainTex;
            half4 _Color;
            half _Royal;
            struct Data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; float bounce:TEXCOORD1; };
            Data vert(appdata_full v)
            {
                Data o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                o.bounce = UnitGradeBounceWeight(v.vertex);
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                // Isolate crimson enamel and leather by hue, preserving the warm metal and ink.
                half chroma = c.r - min(c.g,c.b);
                half red = smoothstep(.06,.24,chroma) * (1 - smoothstep(.16,.46,(c.g-c.b)/max(chroma,.001)));
                half3 indigo = lerp(half3(.13,.14,.34), half3(.29,.50,.98), smoothstep(.36,1,c.r));
                half3 enamel = min(c.g,c.b) + indigo * chroma;
                if (_Royal > .5)
                {
                    // Tie enamel and warm highlights to the muted periwinkle cape and its embroidery.
                    half lum = dot(c.rgb,half3(.30,.59,.11));
                    half blue = smoothstep(.045,.23,c.b-c.r);
                    half gold = smoothstep(.08,.32,c.r-c.b);
                    half3 cloth = lerp(half3(.21,.18,.38),half3(.43,.47,.80),smoothstep(.10,.54,lum));
                    cloth = lerp(cloth,half3(.86,.85,.99),smoothstep(.54,.99,lum));
                    half3 trim = lerp(half3(.30,.16,.21),half3(.95,.69,.37),smoothstep(.14,.71,lum));
                    trim = lerp(trim,half3(1,.93,.76),smoothstep(.71,.97,lum));
                    // Tint silver midtones too, keeping the brightest edge glints ivory.
                    half steel = (1-smoothstep(.05,.19,max(c.r,max(c.g,c.b))-min(c.r,min(c.g,c.b))))
                        * smoothstep(.18,.4,lum)*(1-smoothstep(.80,.98,lum));
                    c.rgb = lerp(c.rgb,cloth,max(blue*.9,steel*.72));
                    c.rgb = lerp(c.rgb,trim,gold*.85);
                    c.rgb = lerp(c.rgb,half3(.95,.89,.83),.065);
                }
                else c.rgb = lerp(c.rgb, enamel, red);
                c *= i.color;
                if (_UnitGrade.w > .5) c.rgb = UnitGradeApply(c.rgb * _Color.rgb, i.bounce);
                c.rgb = BeachRim(c.rgb, _MainTex, i.uv);
                if (_SunshoreAnimeRim > 0)
                {
                    float2 x = ddx(i.uv), y = ddy(i.uv);
                    half sun = tex2D(_MainTex,i.uv - .65*x - .8*y).a;
                    half shade = tex2D(_MainTex,i.uv + .65*x + .8*y).a;
                    half ink = 1 - smoothstep(.16, .39, dot(c.rgb,half3(.3,.59,.11)));
                    half3 plum = lerp(half3(.220,.145,.212),half3(.422,.266,.324),saturate(.25 + shade - sun));
                    c.rgb = lerp(c.rgb,plum,max(ink,.76*(1-min(sun,shade))));
                }
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
