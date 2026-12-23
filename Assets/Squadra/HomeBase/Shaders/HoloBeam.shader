// A beam of light in the air: an open cone or tube lit from its foot, fading along its length and softest at its
// silhouette, added to what is behind it. Its mesh gives how far along a point is (uv.y: 0 at the foot, 1 at the end).
Shader "Squadra/HoloBeam"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.4, 0.6, 1, 1)
        _Fade ("Fade along it", Range(0.2, 6)) = 1.6
        _Soft ("Softness at the edge", Range(0.2, 6)) = 1.6
        _Streaks ("Streaks", Range(0, 1)) = 0.4
        _Boost ("Brightness", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Squadra/Visuals/Shaders/SquadraNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Fade;
                half _Soft;
                half _Streaks;
                half _Boost;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 toEye : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.toEye = GetCameraPositionWS() - positionWS;
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half facing = abs(dot(normalize(input.normalWS), normalize(input.toEye)));
                half along = pow(saturate(1.0 - input.uv.y), _Fade);
                half streaks = lerp(1.0, 0.35 + 1.3 * ValueNoise2(float2(input.uv.x * 34.0, 0.5)), _Streaks);
                return half4(_Color.rgb * (pow(facing, _Soft) * along * streaks * _Boost), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
