// A weld that is still hot (WeldSeam.cs), drawn on a square over the edge of a plate: a thin line, white where the torch
// has just been and orange where it has cooled, with the glow it throws on the plates beside it. It fades out before it would turn red.
// Its heat is given at eight points along it.
Shader "Squadra/WeldSeam"
{
    Properties
    {
        [HDR] _White ("White hot", Color) = (4.2, 3.6, 3.0, 1)
        [HDR] _Orange ("Cooling", Color) = (2.6, 0.95, 0.16, 1)
        _Bead ("Half the width of the seam", Float) = 0.0045
        _Shine ("Its glow on the plates", Range(0, 1)) = 0.16
        [HideInInspector] _FirstHeat ("Heat at its first four points", Vector) = (0, 0, 0, 0)
        [HideInInspector] _LastHeat ("Heat at its last four points", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Length ("Length and width of the square", Vector) = (0.4, 0.1, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+3" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _White;
                half4 _Orange;
                float4 _FirstHeat;
                float4 _LastHeat;
                float4 _Length;
                float _Bead;
                half _Shine;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.place = (input.uv - 0.5) * _Length.xy;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float heats[8] = { _FirstHeat.x, _FirstHeat.y, _FirstHeat.z, _FirstHeat.w, _LastHeat.x, _LastHeat.y, _LastHeat.z, _LastHeat.w };
                float half2 = 0.5 * (_Length.x - _Length.y);
                float at = saturate(input.place.x / (2.0 * half2) + 0.5) * 7.0;
                int point2 = min((int)at, 6);
                half heat = lerp(heats[point2], heats[point2 + 1], smoothstep(0.0, 1.0, at - point2));

                // The square is a little longer than the seam: round its ends the glow goes round too.
                float past = max(abs(input.place.x) - half2, 0.0);
                float off = length(float2(past, input.place.y));
                float pixel = max(fwidth(input.place.y), 1e-5);
                half bead = saturate((_Bead - off) / pixel + 0.5) * saturate(2.0 * _Bead / pixel);
                half shine = saturate(1.0 - off * 2.0 / _Length.y);
                half3 color = lerp(_Orange.rgb, _White.rgb, smoothstep(0.55, 1.0, heat)) * (heat * heat);
                return half4(color * (bead + _Shine * shine * shine * shine), 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
