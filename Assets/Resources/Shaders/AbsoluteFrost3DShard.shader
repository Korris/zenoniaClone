// Absolute Frost 3D flying ice shards (AbsoluteFrost3DParticles: ParticleSystem in Mesh render mode, 3 procedural shard meshes, rotation,
// gravity, ground collision, chip sub-emitter). Facets lit from a fixed key light (upper left of the screen) in world space, Fresnel rim
// near-white from the camera direction (ice pass 10/12: blue faces, white lit faces / rim, little self-glow); colour / alpha from the particle
// (vertex colour). Premultiplied, no depth.
Shader "ZenoniaProto/AbsoluteFrost3DShard"
{
    Properties
    {
        _Emis ("Emission", Float) = 0.1
        _Fres ("Fresnel", Float) = 0.5
        _Dark ("Shadow face", Color) = (0.090, 0.310, 0.580, 1)
        _Body ("Body", Color) = (0.153, 0.553, 0.804, 1)
        _Light ("Light face", Color) = (0.80, 0.96, 1.0, 1)
        _Rim ("Rim", Color) = (0.957, 0.992, 1.0, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always
        Lighting Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            float4 _Dark, _Body, _Light, _Rim;
            float _Emis, _Fres;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; float4 c : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                // toward the camera: perspective = from the point, orthographic = the view axis
                o.v = unity_OrthoParams.w > 0.5 ? -UNITY_MATRIX_V[2].xyz : _WorldSpaceCameraPos - w;
                o.c = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.n), V = normalize(i.v);
                float facing = dot(N, V);
                N = facing < 0.0 ? -N : N;                         // both windings: light the side we see
                facing = abs(facing);
                float3 L = normalize(float3(-0.55, 0.6, -0.6));
                float lam = saturate(dot(N, L) * 0.5 + 0.5);
                float3 col = lerp(_Dark.rgb, _Body.rgb, smoothstep(0.2, 0.6, lam));
                col = lerp(col, _Light.rgb, smoothstep(0.6, 0.95, lam) * 0.9);
                float3 emis = _Rim.rgb * pow(1.0 - facing, 3.0) * _Fres + _Light.rgb * _Emis;
                float a = i.c.a;
                return half4((col * i.c.rgb + emis) * a, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
