// Ground shadow mask (FakeSun, GroundShadowRenderer): writes shadow strength into the red channel of a low-res mask with BlendOp Max,
// so overlapping shadows keep the darkest one instead of stacking. Pass 0: dynamic blobs (uv -1..1, vertex colour a = alpha, r = feather,
// g = 1 for a directional cast: written into the GREEN channel, contacts into RED, so the composite can colour them apart (MapEnvironmentProfile, 16/12/2026).
// Pass 1: the static prop-shadow cache texture (red = alpha) over the map rect.
Shader "Hidden/ZenoniaProto/GroundShadowMask"
{
    Properties
    {
        _MainTex ("Prop shadow cache", 2D) = "black" {}
        [PerRendererData] _RearAtlas ("Rear pose", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        BlendOp Max
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float d = length(i.uv);
                float k = saturate((1.0 - d) / max(0.05, i.color.r));
                float a = i.color.a * k * k * (3.0 - 2.0 * k);
                float cast = step(0.5, i.color.g);
                return half4(a * (1.0 - cast), a * cast, 0, 0);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).r;
                return half4(a, 0, 0, 0);
            }
            ENDCG
        }
        // Pass 2. Project each visible sprite about the same foot point.
        // Max blending unifies hair, cape, weapon and body without dark seams.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _UnitCastTex;
            float4 _UnitCastFeet, _UnitCastDirection;
            float _RearAtlas;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float tip : TEXCOORD1; };
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                float2 feet = _UnitCastFeet.xy;
                float2 v = mul(unity_ObjectToWorld, vertex).xy - feet;
                float2 d = _UnitCastDirection.xy;
                // Sunshore F7 passes body height, other presets leave w zero.
                float height = _UnitCastFeet.w;
                o.tip = height > 0 ? smoothstep(.12, 1, v.y / max(height, .01)) : 0;
                float2 projected = feet + d * (height > 0 ? 1.17 : 1) * (v.y * 0.74 + v.x * 0.38)
                    + float2(d.y,-d.x) * (v.x * (height > 0 ? .48 : .39));
                o.pos = mul(UNITY_MATRIX_VP, float4(projected, 0, 1));
                o.uv = uv;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                if (_RearAtlas > 1.5)
                    uv = float2(0.5 + (uv.x-0.5)*372*794/(270*1208), (82 + uv.y*401*904/253)/1302);
                else if (_RearAtlas > 0.5)
                    uv = float2((630 + (uv.x-0.5)*320)/1680, 1-(463-uv.y*387)/940);
                float radius = .7 * (1 + .75 * i.tip);
                float2 dx = ddx(uv)*radius, dy = ddy(uv)*radius;
                half a = tex2D(_UnitCastTex, uv).a * 0.36;
                a += 0.16 * (tex2D(_UnitCastTex, uv+dx).a + tex2D(_UnitCastTex, uv-dx).a
                           + tex2D(_UnitCastTex, uv+dy).a + tex2D(_UnitCastTex, uv-dy).a);
                return half4(0, a * _UnitCastFeet.z * (1 - .43 * i.tip), 0, 0);
            }
            ENDCG
        }
    }
}
