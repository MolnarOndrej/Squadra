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
                float4 jet : TEXCOORD0;
                float4 paint : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float4 jet : TEXCOORD0, float4 paint : COLOR)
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
                // The wake of DartWakes: x runs from the nozzle to its end, y across it. White-hot for a moment, then
                // the owner's color. It thins out to nothing at its end and its edges, so that it has no outline.
                if (i.jet.w > 2.5)
                {
                    float across = saturate((exp2(-3 * y*y) - .125) / .875);
                    float left = (1 - x) * (1 - x);
                    float3 warm = lerp(paint, float3(.82, .94, 1), .55 * (1 - smoothstep(0, .22, x)));
                    return half4(warm * across * left * span * i.paint.a, 0);
                }

                // A short bar of residual heat across the bell, independent of the jet.
                if (i.jet.w == 1)
                {
                    float hot = exp2(-12 * x*x - 3 * y*y);
                    return half4((paint * .78 + .17) * hot * i.paint.a, 0);
                }

                // Length in radii. Foreshortening leaves a round white pin inside the sheath.
                float t = saturate(x / (span + 1));
                float cap = x - clamp(x, 0, span);
                // The positioning jets widen away from the port. Blend the two bright edges
                // together when the projected length is too short to show a flare.
                if (i.jet.w == 2)
                {
                    float width = .48 + .5 * smoothstep(0, .66, t);
                    float r = sqrt(y*y + cap*cap) / width;
                    float rim = (r - .52) * (r - .52);
                    float shell = lerp(exp2(-3*r*r), exp2(-13*rim), saturate(span*.65));
                    float3 gas = lerp(paint*paint, float3(.82, .94, 1), .09) * shell * .45
                        + paint * exp2(-2*r*r) * .35;
                    float3 throat = float3(.82, .94, 1) * exp2(-25*(y*y + cap*cap) - 6*t) * .78;
                    float3 flare = gas * (1 - smoothstep(.1, 1, t)) + throat;
                    return half4(min(flare * i.paint.a, 2.2), 0);
                }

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
