Shader "ZenoniaProto/Gearbreaker"
{
    Properties
    {
        [PerRendererData] _MainTex ("Plane",2D) = "white" {}
        _Beat ("Seconds from impact",Float) = -.4
        _Side ("Facing",Float) = 1
        _ImpactArt ("Painted impact",Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Beat, _Side, _ImpactArt;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half opacity:TEXCOORD1; };
            v2f vert(float4 vertex:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = uv;
                o.opacity = color.a;
                return o;
            }
            float glow(float d,float width)
            {
                d = abs(d)/width;
                return .85*saturate(1-d)+.4/(1+d*d*.22);
            }
            // Tooth shoulders occupy a small fraction of each 1/14 turn.
            float cog(float angle)
            {
                return 1-.104*smoothstep(.191,.234,abs(frac(angle*14)-.5));
            }
            half4 frag(v2f i):SV_Target
            {
                if (_ImpactArt>.5)
                {
                    half4 c=tex2D(_MainTex,i.uv);
                    // Lift the amber bevels into yellow gold and brighten the blue-white core.
                    half brass=saturate((c.r-c.b)*1.8);
                    c.g+=brass*(c.r-c.g)*.52;
                    c.b+=brass*.085;
                    half cyan=saturate((c.b-c.r)*1.65);
                    c.rgb+=cyan*half3(.05,.26,.18);
                    c.a*=i.opacity*smoothstep(0,.065,1-i.uv.y);
                    return half4(c.rgb*c.a,c.a);
                }
                float2 p=(i.uv-.5)*3.2*float2(_Side,1);
                float2 floorPos=p*float2(1,1.78);
                float r=length(floorPos), a=atan2(floorPos.y,floorPos.x+.00001)/6.283185;
                float t=_Beat;
                float gold=0,arc=0,blue=0;
                if (t<0)
                {
                    float u=saturate(1+t/.4);
                    float k=smoothstep(0,.26,u);
                    float charge=k*(1-smoothstep(.43,.68,u));
                    float rim=.38+.36*k;
                    gold=charge*glow(r-cog(a+u*.12)*rim,.012);
                    blue=charge*(glow(r-.78*rim-.012*sin(94*a+u*21),.026)
                        +.61*glow(r-.58*rim,.012)+.19*glow(r-.72*rim,.15));
                    // Splayed cyan shafts with a moving white glint on each filament.
                    float y=p.y+.04;
                    float x=p.x/(1+.22*y);
                    float lane=floor(x*6+.5);
                    float h=frac(sin(lane*72.6+2)*813.2);
                    float d=abs(x-lane/6);
                    float len=.63+.92*h;
                    float glintY=abs(y-len*frac(u*1.52+h*.7));
                    blue+=charge*smoothstep(-.08,.05,y)*(1-smoothstep(3,3.75,abs(lane)))*
                        (glow(d,.005+.013*saturate(1-y*1.5))*(1-smoothstep(len*.45,len,y))
                        +1.45*glow(d,.023)*glow(glintY,.048)+.17*glow(d,.038)*saturate(1-y));
                    // Open crescent on the striking side, with a second thin cog contour.
                    float2 q=(p-float2(-.13,.37))*float2(1,1.44);
                    float f=saturate((u-.415)/.585);
                    float trail=frac(atan2(q.y,q.x+.00001)/6.283185+.48*f-.16);
                    float rad=.84-.24*trail;
                    float env=smoothstep(0,.09,f)*(1-smoothstep(.35,.68,trail))*smoothstep(0,.07,trail);
                    float edge=length(q)-rad;
                    arc=glow(edge,.052)+.75*glow(edge+.043,.012)+.6*glow(edge-.034,.01);
                    gold+=env*(arc+glow(length(q)-rad*cog(trail)*1.2,.016)
                        +.4*glow(edge+.13,.009));
                }
                else
                {
                    float k=1-smoothstep(.32,.91,t);
                    float wave=1-pow(1-saturate(t/.55),3);
                    float size=.32+.68*wave;
                    gold=k*glow(r-size*cog(a+.06*wave),.034-.019*wave);
                    gold+=k*glow(r-size*.72*cog(a-.11*wave),.012)*.73;
                    blue=k*glow(r-size*.83,.017)*(.52+.45*sin(a*138.23+17*t));
                    // Spokes split into fading, moving sparks at the outer edge.
                    float seed=frac(sin(floor(a*79)*32.44)*711.4);
                    float v=frac(a*79)-.5;
                    float spark=r-(.27+wave*(.32+seed*.72));
                    float rays=k*glow(v,.068)*saturate(1-abs(spark)/(.03+seed*.12));
                    gold+=rays*step(.57,seed);
                    blue+=rays*(1-step(.57,seed))*1.6;
                    blue+=(glow(p.x,.085)+glow(p.x-.014*sin(p.y*17+t*44),.026))
                        *saturate(p.y*15)*(1-smoothstep(1.1,1.56,p.y))*(1-smoothstep(.08,.31,t));
                }
                float3 col=gold*float3(1.24,.87,.12)+blue*float3(.015,1.13,1.4)
                    +float3(.48,.48,.51)*smoothstep(.62,1.16,gold)+smoothstep(.58,1.18,blue)*.89;
                return half4(col,saturate(gold*.91+blue*1.04));
            }
            ENDCG
        }
    }
}
