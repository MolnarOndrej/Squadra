// The first half of a highlighted place's outline: marks in the stencil where the place itself can be seen, so that
// PlaceOutline draws only round it. PlaceSite draws it before the outline and gives it the place's own position.
Shader "Squadra/PlaceMask"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            ColorMask 0
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Cull Back
            Stencil
            {
                Ref 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4x4 _PlaceToWorld;

            float4 Vertex(float4 position : POSITION) : SV_POSITION
            {
                return TransformWorldToHClip(mul(_PlaceToWorld, float4(position.xyz, 1.0)).xyz);
            }

            half4 Fragment() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
