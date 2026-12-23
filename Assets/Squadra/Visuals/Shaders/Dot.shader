// Fleet dots and sparks: a soft disc tinted by a linear-space HDR vertex color.
Shader "Squadra/Dot"
{
    Properties
    {
        _Core ("Core radius", Range(0.05, 1)) = 0.5
        _Halo ("Halo strength", Range(0, 2)) = 0.5
        _Additive ("Additive blend", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                float _Core;
                float _Halo;
                float _Additive;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            // HDR falloff is still visible where the quad ends. Fade its outer rim
            // to zero with a flat slope, keeping the bright centre intact.
            float WeaponRim(float radiusSquared)
            {
                return 1.0 - smoothstep(0.5, 1.0, radiusSquared);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Additive weapon light. Limit the fine detail as the map gets smaller.
                if (input.uv.x > 1.5)
                {
                    float detail = smoothstep(45, 205, _ScaledScreenParams.y / unity_OrthoParams.y);
                    float x = input.uv.x;
                    float y = abs(2 * input.uv.y - 1);
                    float3 tint = input.color.rgb;
                    float3 light;
                    if (x < 3.5)
                    {
                        float t = saturate(x - 2);
                        float beam = y / (.34 + .66 * t);
                        float cap = max(t - .86, 0) / .14;
                        float core = exp2(-beam * beam * lerp(18, 56, detail) - cap * cap * 13);
                        float glow = exp2(-beam * beam * 7 - cap * cap * 6);
                        float tip = exp2(-160 * (t - .80) * (t - .80) - 12 * y * y);
                        light = tint * glow * t + float3(4, 3.4, 4) * (core * t * t + .75 * tip);
                        light *= WeaponRim(beam * beam + cap * cap);
                    }
                    else if (x < 5.5)
                    {
                        float2 p = float2(2 * (x - 4.5), y);
                        float r2 = dot(p, p);
                        light = tint * (exp2(-r2 * 6) + 1.6 * exp2(-r2 * 44)) * WeaponRim(r2);
                    }
                    else
                    {
                        float2 p = float2(2 * (x - 6.5), y);
                        float r2 = dot(p, p);
                        light = tint * exp2(-r2 * 5) * WeaponRim(r2) * lerp(.35, 1, detail);
                    }
                    return half4(light * input.color.a, 0);
                }
                float r = length(input.uv * 2.0 - 1.0);
                float aa = max(fwidth(r), 1e-4);
                float core = 1.0 - smoothstep(_Core - aa, _Core + aa, r);
                float halo = pow(saturate(1.0 - r), 2.0) * _Halo;
                float alpha = saturate(core + halo) * input.color.a;
                return half4(input.color.rgb * alpha, alpha * (1.0 - _Additive * (1.0 - core)));
            }
            ENDHLSL
        }
    }
}
