// Astral Kin Warrior idle-down body warp (16/12/2026, ChatGPT naturalness review: "lock the feet, bend / bob the upper body about the hip,
// cloak hem and fur collar follow with a lag"). Fragment-side warp of a full idle-frame sprite (uv 0..1 = the whole 372 x 401 frame):
//   above the hip (uv.y > _HipV, eased in over _Band) the image is squashed / stretched vertically (_SquashY) and sheared sideways
//   (_ShearK = uv-x shift per uv-y above the hip, the cartoon lean); below the hip nothing moves, so boots never slide;
//   _MaskTex R = cloak flanks (sway sideways by _CapeSway, growing towards the hem), G = fur collar (_FurSway, 1-2 px).
// AstralKinWalkFigure.Idle.cs maps the head / sword / tail anchors with the same formula, so the layers stay glued to the warped body.
Shader "ZenoniaProto/AstralIdleWarp"
{
    Properties
    {
        _Color ("Unit light", Color) = (1,1,1,1)
        _MainTex ("Sprite", 2D) = "white" {}
        _RearAtlas ("Rear idle from walk atlas", Float) = 0
        _MaskTex ("Cloak R / fur G", 2D) = "black" {}
        _HipV ("Hip (uv v)", Float) = 0.35
        _Band ("Blend band (uv)", Float) = 0.08
        _SquashY ("Upper squash (1 = none)", Float) = 1
        _ShearK ("Shear (uv x per uv y)", Float) = 0
        _DropPose ("Drop offset and rotation", Vector) = (0,0,0,0)
        _IdleFrameSize ("Frame dimensions", Vector) = (372,401,0,0)
        _CapeSway ("Cloak hem sway (uv x)", Float) = 0
        _FurSway ("Fur collar sway (uv x)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "False" }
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
            half4 _Color;

            sampler2D _MainTex, _MaskTex;
            #include "AstralIdleInk.cginc"
            float _RearAtlas;
            float _HipV, _Band, _SquashY, _ShearK, _CapeSway, _FurSway;
            float4 _DropPose, _IdleFrameSize;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float bounce : TEXCOORD1; };

            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; o.bounce = UnitGradeBounceWeight(v.vertex); return o; }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = InkUV(i.uv);
                if (_DropPose.w > 0.0)
                {
                    // Invert ApplyDropPose around the hips in pixel space. The
                    // upper torso rotates as a unit and the soles stay planted.
                    float2 pivot = float2(_IdleFrameSize.x * 0.5, _DropPose.w);
                    float2 dst = uv * _IdleFrameSize.xy - pivot;
                    float2 p = dst;
                    [unroll] for (int k = 0; k < 3; ++k)
                    {
                        float2 v = dst - _DropPose.xy * smoothstep(-110.0, -10.0, p.y);
                        float a = _DropPose.z * smoothstep(-20.0, 60.0, p.y);
                        float sn, cs;
                        sincos(a, sn, cs);
                        p = float2(cs*v.x + sn*v.y, cs*v.y - sn*v.x);
                    }
                    uv = (p + pivot) / _IdleFrameSize.xy;
                }
                float h = uv.y - _HipV;
                float w = smoothstep(0.0, max(0.001, _Band), h);
                float sy = lerp(1.0, _SquashY, w);
                float hs = h > 0 ? h / sy : h;
                float2 src = float2(uv.x - hs * _ShearK * w, _HipV + hs);
                bool customRear = _RearAtlas > 1.5;
                fixed4 m = tex2D(_MaskTex, src);
                float below = saturate(-h / max(0.001, _HipV));         // 0 at the hip .. 1 at the sole: the hem swings most
                src.x -= _CapeSway * below * m.r + _FurSway * m.g;
                if (_InkPad.x > 0) return IdleInk(src);
                if (_RearAtlas > 0.5 && !customRear)
                {
                    // Second up cell. Match the front silhouette (270 x 253) and
                    // use the grounded heel on both sides, 47 px from centre.
                    float x = abs(src.x - 0.5) * 372.0;

                    float y = 463.0 - src.y * 401.0 * (242.0 / 251.0);
                    float u = 630.0 - x * 231.0 / 269.0;

                    float spread = smoothstep(367.0, 403.0, y);
                    float boot = 618.0 + (47.0 - x) / 1.12;
                    float leg = 1.0 - smoothstep(71.0, 96.0, x);
                    u = lerp(u, boot, spread * leg);

                    if (y > 375.0 && x < spread * 25.0) discard;
                    src = float2(u / 1680.0, 1.0 - y / 940.0);
                }
                else if (customRear)
                {
                    // Original 1208x1302 lion PNG: fit visible cape and collar-to-sole span to 270x253.
                    src.x = 0.5 + (src.x - 0.5) * (372.0 * 794.0 / (270.0 * 1208.0));
                    src.y = (82.0 + src.y * 401.0 * 904.0 / 253.0) / 1302.0;
                    // Coordinates in the supplied rear painting, measured from its centre line.
                    float dx = (src.x - 0.5) * 1208.0;
                    float ax = abs(dx);
                    float py = (1.0 - src.y) * 1302.0;
                    if (py > 555.0 && py < 823.0)
                    {
                        // Continue the blue cloak beneath the fur, covering both sleeves.
                        float edge = 268.0 + 0.0011 * (py - 580.0) * (py - 580.0);
                        edge += 60.0 * (1.0 - smoothstep(555.0, 600.0, py));
                        if (ax > edge) discard;
                        float cloth = 136.0 + 0.55 * (py - 600.0) + 0.00135 * (py - 600.0) * (py - 600.0);
                        float pull = smoothstep(572.0, 606.0, py) * (1.0 - smoothstep(765.0, 823.0, py));
                        float outer = saturate((ax - 65.0) / (edge - 65.0));
                        ax -= max(0.0, edge - cloth) * pull * outer;
                    }
                    // Narrow each boot around its own axis, keeping the soles planted.
                    float boots = smoothstep(985.0, 1055.0, py);
                    ax += (ax - 136.0) * 0.21 * boots;
                    src.x = 0.5 + sign(dx) * ax / 1208.0;
                }
                fixed4 c = tex2D(_MainTex, src);
                c.rgb = SunshoreDetail(_MainTex, src, c);
                c *= i.color;
                if (_RearAtlas > 0.5 && !customRear)
                {

                    // Match the front cloak's sampled blue without tinting fur or gold.
                    float blue = smoothstep(0.03, 0.21, c.b - c.r) * smoothstep(0.47, 0.62, c.b);
                    c.rgb = saturate(c.rgb + blue * float3(7.0, 7.5, -7.5) / 255.0);
                }
                if (src.x < 0 || src.x > 1 || src.y < 0 || src.y > 1) c = 0;
                if (_UnitGrade.w > 0.5) c.rgb = UnitGradeApply(c.rgb * _Color.rgb, i.bounce);
                c.rgb = BeachRim(c.rgb, _MainTex, src);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
