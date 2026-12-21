// Dodge Practice's solid plasma: the core of a shot, a lens or a light, unlit and opaque. It burns in its own color
// where the surface faces the eye and deepens, richer and darker, toward its outline, so a capsule reads as a glowing
// volume with a crisp edge rather than a flat pill once the bloom has spread it: a shot's pale yellow-white middle
// inside an orange rim. A white color stays white, only dimmer at the edge, so a cool light keeps its color.
//
// The color is set per renderer through a property block; the bloom spreads what runs past 1.
Shader "Squadra/DodgePlasma"
{
    Properties
    {
        [HDR] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Edge ("How bright the outline stays", Range(0, 1)) = 0.5
        _Deepen ("How much richer the outline's color is", Range(1, 4)) = 3
        _Spread ("How far the middle's color reaches: higher keeps it to the middle", Range(0.5, 6)) = 3
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Unlit"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Edge;
                half _Deepen;
                half _Spread;
            CBUFFER_END

            // Per renderer.
            half4 _BaseColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half facing = saturate(dot(normal, view));
                half middle = pow(facing, _Spread);

                half3 color = _BaseColor.rgb;
                half peak = max(color.r, max(color.g, color.b));
                // The outline: each channel against the brightest, raised, so orange deepens toward red and white
                // stays white.
                half3 hue = color / max(peak, 0.0001);
                half3 edge = pow(hue, _Deepen) * peak * _Edge;
                return half4(lerp(edge, color, middle), 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
