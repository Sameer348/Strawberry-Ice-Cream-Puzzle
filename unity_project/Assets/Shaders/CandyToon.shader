// Original cartoon shader for Strawberry Ice Cream World (URP, mobile).
// Colour comes from mesh vertex colours (baked by MeshFactory) multiplied by
// _BaseColor, so almost every object shares one material and batches well.
// Lighting: soft two-band diffuse, sky/ground ambient, rim light, a small
// glossy highlight, and main-light shadows.
Shader "IceCreamWorld/CandyToon"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Gloss ("Gloss", Range(0,1)) = 0.5
        _Rim ("Rim strength", Range(0,1)) = 0.35
        _ShadowTint ("Shadow tint", Color) = (0.82,0.72,0.86,1)
        [Toggle(_TRANSPARENT)] _Transparent ("Transparent", Float) = 0
        [HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
        [HideInInspector] _DstBlend ("_DstBlend", Float) = 0
        [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma shader_feature_local _TRANSPARENT
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Gloss;
                half _Rim;
                half4 _ShadowTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 n = normalize(i.normalWS);
                half3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);

                half4 baseCol = i.color * _BaseColor;
                half ndl = dot(n, light.direction);
                // Soft two-band ramp keeps the cartoon look without hard edges.
                half band = smoothstep(-0.15, 0.25, ndl) * 0.55 + smoothstep(0.35, 0.65, ndl) * 0.45;
                half lit = band * light.shadowAttenuation;
                half3 shade = lerp(_ShadowTint.rgb, half3(1, 1, 1), lit);

                half3 ambient = SampleSH(n) * 0.5;
                half3 col = baseCol.rgb * (shade * light.color * 0.8 + ambient);

                half3 h = normalize(light.direction + viewDir);
                half spec = pow(saturate(dot(n, h)), lerp(16, 96, _Gloss));
                col += smoothstep(0.45, 0.6, spec) * _Gloss * 0.35 * light.shadowAttenuation;

                half rim = pow(1 - saturate(dot(n, viewDir)), 3);
                col += rim * _Rim * 0.35;

                return half4(col, baseCol.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };

            V shadowVert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs;
                return o;
            }

            half4 shadowFrag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
