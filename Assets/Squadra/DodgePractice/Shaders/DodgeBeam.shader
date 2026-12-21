// Dodge Practice's energy: a soft glow on a cylinder, a capsule or a sphere, brightest where the surface faces the
// eye and fading to nothing at its outline, so the mesh reads as a beam of light or a glowing volume rather than a
// solid. Its middle runs hotter and whiter than its edges (_Core, _Whiten), as an overexposed plasma does.
// Additive, so beams and glows add up where they cross and the game's bloom spreads them.
//
// Pulses can run along the mesh's Y toward its +Y end, which a targeting laser turns toward the Dart: bright heads
// with fading tails, _PulseSpacing apart in world units along a mesh _Length long. The stage moves them by
// _PulseOffset, on the drill's own clock, so they stand still under the pause menu. Every per-renderer value is set
// through a property block.
Shader "Squadra/DodgeBeam"
{
    Properties
    {
        [HDR] _BaseColor ("Color", Color) = (1, 0.1, 0.05, 1)
        _Falloff ("Edge softness: higher is a thinner, softer glow", Range(0.5, 8)) = 2
        _Core ("Hot core brightness", Range(0, 6)) = 1
        _Whiten ("How white the core burns", Range(0, 1)) = 0.35
        _PulseSpacing ("Pulse spacing, in world units", Float) = 0.9
        _PulseSharpness ("Pulse sharpness: higher is a shorter tail", Range(1, 16)) = 5
        [PerRendererData] _PulseStrength ("Pulse strength", Range(0, 4)) = 0
        [PerRendererData] _PulseOffset ("Pulse offset, in world units", Float) = 0
        [PerRendererData] _Length ("Length along Y, in world units", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Falloff;
                half _Core;
                half _Whiten;
                float _PulseSpacing;
                half _PulseSharpness;
            CBUFFER_END

            // Per renderer.
            half4 _BaseColor;
            half _PulseStrength;
            float _PulseOffset;
            float _Length;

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
                float along : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                // The built-in cylinder and capsule stand from -1 to 1 along Y.
                output.along = input.positionOS.y * 0.5 * _Length;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half facing = saturate(abs(dot(normal, view)));

                half glow = pow(facing, _Falloff);
                half core = pow(facing, _Falloff * 4.0) * _Core;

                // A pulse's head runs ahead toward +Y; its tail fades back behind it.
                float phase = frac((input.along - _PulseOffset) / max(_PulseSpacing, 0.01));
                half pulse = pow(phase, _PulseSharpness) * _PulseStrength;

                half3 color = _BaseColor.rgb * (glow + core) * (1.0 + pulse);
                half peak = max(_BaseColor.r, max(_BaseColor.g, _BaseColor.b));
                color += _Whiten * core * peak * (1.0 + pulse);
                return half4(color, 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
