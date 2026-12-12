// Unlit, vertex-coloured shader for the game's mesh particles (sparkles,
// sprinkles, drops, confetti). Fake lighting from the normal keeps shapes readable.
Shader "IceCreamWorld/CandyParticle"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; half4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = _BaseColor;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half l = 0.75 + 0.25 * saturate(dot(normalize(i.normalWS), normalize(half3(0.3, 0.8, -0.5))));
                return half4(i.color.rgb * l, 1);
            }
            ENDHLSL
        }
    }
}
