// The plan of a building still to come, as a hologram on its building site: faint faces, brighter toward the silhouette,
// with fine lines through them and a slow band of light climbing it, as if the plan were being read off. Only its front
// faces show, so the shape stays readable. Its edges are thin bars with a material of their own, mostly Fill.
Shader "Squadra/HoloPlan"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.35, 0.65, 1, 1)
        _Fill ("Brightness facing the camera", Range(0, 2)) = 0.07
        _Rim ("Brightness at the silhouette", Range(0, 2)) = 0.3
        _Lines ("Fine lines", Range(0, 1)) = 0.35
        _LineCount ("Lines per unit of height", Float) = 26
        _Band ("Climbing band", Range(0, 2)) = 0.5
        _BandHeight ("Height it climbs", Float) = 3
        _BandSeconds ("Seconds it takes", Float) = 7
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+2" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #pragma target 3.0
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _Fill;
            half _Rim;
            half _Lines;
            float _LineCount;
            half _Band;
            float _BandHeight;
            float _BandSeconds;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            return output;
        }
        ENDHLSL

        // Its depth first, so that the faces behind don't shine through and pile up.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Depth
            half4 Depth(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            half4 Fragment(Varyings input) : SV_Target
            {
                half facing = saturate(dot(normalize(input.normalWS), normalize(GetCameraPositionWS() - input.positionWS)));
                half light = _Fill + _Rim * pow(1.0 - facing, 2.5);
                float height = input.positionWS.y;
                // The lines fade out where they would be finer than a pixel, instead of shimmering.
                float across = height * _LineCount;
                half fine = saturate(1.0 - 2.0 * fwidth(across));
                light *= 1.0 - _Lines * fine * (0.5 + 0.5 * cos(across * 6.2831853));
                float band = frac(_Time.y / max(_BandSeconds, 0.1)) * _BandHeight - height;
                light *= 1.0 + _Band * smoothstep(0.35, 0.0, abs(band)) * 2.0;
                return half4(_Color.rgb * light, 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
