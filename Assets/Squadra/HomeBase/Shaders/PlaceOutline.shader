// The outline of a highlighted place: the place drawn again, shifted by the line's width in pixels to each of _Copies
// sides, wherever PlaceMask has not marked the place itself. A shift works on any shape, however sharp its edges, where
// pushing a surface out along its normals tears open at every corner. Hidden behind what hides the place.
Shader "Squadra/PlaceOutline"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _Width ("Width in pixels at a height of 1080", Float) = 2.5
        _Copies ("Copies round the place", Float) = 12
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-9" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            // Only what faces the eye: the underside of a part standing on a road would shift out over the road.
            Cull Back
            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Width;
                float _Copies;
            CBUFFER_END

            float4x4 _PlaceToWorld;
            half4 _PlaceColor;

            float4 Vertex(float4 position : POSITION, uint copy : SV_InstanceID) : SV_POSITION
            {
                float4 at = TransformWorldToHClip(mul(_PlaceToWorld, float4(position.xyz, 1.0)).xyz);
                float angle = TWO_PI * copy / max(_Copies, 1.0);
                float2 shift = float2(cos(angle), sin(angle)) * _Width * (_ScreenParams.y / 1080.0);
                at.xy += shift * 2.0 / _ScreenParams.xy * at.w;
                // A floor seen flat, shifted toward the eye, would come out in front of another one just above it.
                float3 world = mul(_PlaceToWorld, float4(position.xyz, 1.0)).xyz;
                float4 behind = TransformWorldToHClip(world + normalize(world - GetCameraPositionWS()) * 0.14);
                at.z = behind.z / behind.w * at.w;
                return at;
            }

            half4 Fragment() : SV_Target
            {
                return _PlaceColor * _Color;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
