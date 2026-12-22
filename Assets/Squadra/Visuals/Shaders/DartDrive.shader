Shader "Squadra/DartDrive"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 jet : TEXCOORD0;
                float4 paint : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float3 jet : TEXCOORD0, float4 paint : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.jet = jet;
                o.paint = paint;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float x = i.jet.x;
                float y = i.jet.y;
                float span = i.jet.z;
                float3 paint = i.paint.rgb;
                // A short bar of residual heat across the bell, independent of the jet.
                if (span < 0)
                {
                    float hot = exp2(-12 * x*x - 3 * y*y);
                    return half4((paint * .78 + .17) * hot * i.paint.a, 0);
                }

                // Length in radii. Foreshortening leaves a round white pin inside the sheath.
                float t = saturate(x / (span + 1));
                float cap = x - clamp(x, 0, span);
                float off = y*y * (1 + 3*t*t) + cap*cap;
                float gas = saturate(exp2(-5 * off) - .03125) * (1 - t);
                float core = exp2(-20 * off) * saturate(1 - 2.4*t);
                float3 light = paint * gas * .62 + core * .55;
                return half4(min(light * i.paint.a, 2.2), 0);
            }
            ENDHLSL
        }
    }
}
