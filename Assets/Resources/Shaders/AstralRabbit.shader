Shader "ZenoniaProto/AstralRabbit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sheet", 2D) = "white" {}
        _Color ("Unit light", Color) = (1,1,1,1)
        _Frame ("Atlas limits", Vector) = (0,0,1,1)
        _Boots ("Sole spans", Vector) = (0,0,0,0)
        _Pose ("Rear idle, floor, hammer span", Vector) = (0,0,0,0)
        _InkPad ("Ink weight", Vector) = (0,0,.3,0)
        _Core ("Clockwork charge", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnitGrade.cginc"
            sampler2D _MainTex;
            half4 _Color;
            float4 _ArcArm, _Frame, _Pose, _Boots, _Core;
            half AtlasAlpha(float2 uv)
            {
                half a = tex2D(_MainTex, uv).a;
                if (any(uv < _Frame.xy) || any(uv > _Frame.zw)) return 0;
                float2 p = float2(uv.x, 1 - uv.y);
                // Clip the extra side tuft behind the satchel in rear idle.
                if (_Pose.x > .5)
                {
                    float2 q = p * 1254;
                    if (q.y > 1038 && q.y < 1108)
                    {
                        float seam = q.y < 1059 ? 296 - .93 * (q.y - 1038) :
                            q.y < 1076 ? 276 + .37 * (q.y - 1059) :
                            282 + .55 * (q.y - 1076);
                        if (q.x > seam) return 0;
                    }
                }
                // Only the soles and striking face can overlap the painted floor.
                if (p.y > _Pose.y && !((p.x >= _Boots.x && p.x <= _Boots.y) ||
                    (p.x >= _Boots.z && p.x <= _Boots.w) || (p.x >= _Pose.z && p.x <= _Pose.w))) return 0;
                return smoothstep(.22,.84,a);
            }
            #define ASTRAL_ATLAS_ALPHA
            #include "AstralIdleInk.cginc"
            #include "RabbitIdle.cginc"
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float bounce:TEXCOORD1; };
            v2f vert(float4 vertex:POSITION, float2 uv:TEXCOORD0)
            {
                v2f o;
                if (_ArcArm.x>0)
                {
                    vertex.x *= 1.48;
                    uv.x = (uv.x-.5)*1.48+.5;
                }
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = uv;
                o.bounce = UnitGradeBounceWeight(vertex);
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                if (_RabbitToy.x>0) return RabbitProp(i.uv,i.bounce);
                bool playful=any(_RabbitFace!=0);
                if (playful) i.uv=RabbitUV(i.uv);
                half4 ink;
                if (_ArcArm.x>0)
                {
                    // Inverse skeletal transforms in lift-sprite coordinates. Keep both boots planted.
                    float2 p=float2(i.uv.x,1-i.uv.y)*float2(362,440);
                    p.y=425+(p.y-425)/(1-.087*_ArcArm.x);
                    p.x-=(425-p.y)*.13*_ArcArm.x;
                    float2 joint=float2(191,204);
                    float2 v=p-joint;
                    float2 arm=joint+float2(dot(v,_ArcArm.yz),v.y*_ArcArm.y-v.x*_ArcArm.z);
                    float2 auv=float2(arm.x/362,1-arm.y/440);
                    bool onArm=arm.x>clamp(218-(arm.y-149)*.35,198,220) && arm.y<228;
                    bool old=p.x>clamp(218-(p.y-149)*.35,198,220) && p.y<228;
                    // Evaluate derivatives independently before the UV seam at the shoulder.
                    float2 bodyUV=float2(p.x/362,1-p.y/440);
                    half4 bodyInk=IdleInk(bodyUV);
                    half4 armInk=IdleInk(auv);
                    bool useArm=onArm && (AtlasAlpha(auv)>.01 || armInk.a>.01);
                    i.uv=useArm?auv:bodyUV;
                    ink=useArm?armInk:bodyInk;
                    if(old && !useArm) discard;
                }
                else ink=IdleInk(i.uv);
                half4 c = tex2D(_MainTex,i.uv);
                c.a = AtlasAlpha(i.uv);
                if (playful) c.rgb=RabbitSmile(c.rgb,i.uv);
                if (_UnitGrade.w > .5) c.rgb = UnitGradeApply(c.rgb * _Color.rgb, i.bounce);
                if (_Core.w > 0)
                {
                    float2 src = float2(i.uv.x,1-i.uv.y)*lerp(float2(1254,1254),float2(1536,1024),_Core.z);
                    float d = length(src-_Core.xy);
                    float power = _Core.w;
                    c.rgb = lerp(c.rgb,half3(.03,.94,1),power*(1-smoothstep(10,17,d)));
                    c.rgb += power*(half3(.04,.64,.93)*exp(-d*d/760)+1-smoothstep(5,11,d));
                }
                return half4(c.rgb * c.a,c.a) + ink * (1 - c.a);
            }
            ENDCG
        }
    }
}
