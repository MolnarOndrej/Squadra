// The position lights of the Darts at the base (SquadronLights.cs): small hard points with a faint glow, the nose's and the
// wings' each in a color of its own. They never get smaller than a few pixels, for that is how a light tells where
// something is long after its shape is gone; what is far away is fainter instead.
Shader "Squadra/SquadronLights"
{
    Properties
    {
        [HDR] _NoseColor ("At the nose", Color) = (3, 2.5, 1.8, 1)
        [HDR] _WingColor ("At the wings", Color) = (0.45, 1.2, 4, 1)
        _Nose ("Where the nose's is on the Dart, nose along +Z and top up", Vector) = (0, 0.018, 0.465, 0)
        _Wing ("Where the right wing's is; the left one's mirrors it", Vector) = (0.306, 0, -0.465, 0)
        _Radius ("The glow's radius", Float) = 0.03
        _LeastPixels ("The glow's least radius, in pixels at 1080p", Float) = 3.7
        _Far ("Half as bright this far away", Float) = 110
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+4" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _NoseColor;
                half4 _WingColor;
                float4 _Nose;
                float4 _Wing;
                float _Radius;
                float _LeastPixels;
                float _Far;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 corner : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                nointerpolation half3 light : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                // The quads are numbered: the nose, the left wing, the right wing.
                float wing = step(0.5, input.corner.z);
                float side = input.corner.z < 1.5 ? -1.0 : 1.0;
                float3 lamp = TransformObjectToWorld(lerp(_Nose.xyz, _Wing.xyz * float3(side, 1, 1), wing));
                // Only as big as its Dart, which comes out of a speck and goes into one.
                float size = length(TransformObjectToWorldDir(float3(0, 0, 1), false));
                float3 toEye = GetCameraPositionWS() - lamp;
                float away = length(toEye);
                toEye /= away;
                // A share of the picture's height, so that it is the same at every resolution.
                float least = _LeastPixels * 2.0 * away / (1080.0 * abs(UNITY_MATRIX_P._m11));
                float3 right = normalize(cross(float3(0, 1, 0), toEye));
                // A little nearer to the eye than the hull it sits on.
                float3 position = lamp + toEye * (_Radius * size)
                    + (right * input.corner.x + cross(toEye, right) * input.corner.y) * max(_Radius * size, least);
                output.positionCS = TransformWorldToHClip(position);
                output.corner = input.corner.xy;
                output.light = lerp(_NoseColor.rgb, _WingColor.rgb, wing) * (size * size / (1.0 + away * away / (_Far * _Far)));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half away = saturate(length(input.corner));
                half glow = 1.0 - away;
                return half4(input.light * (smoothstep(0.42, 0.14, away) + 0.16 * glow * glow * glow), 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
