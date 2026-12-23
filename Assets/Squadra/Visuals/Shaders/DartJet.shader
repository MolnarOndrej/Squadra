// The positioning jet fills a box rooted in the circular bore. Local +X is the firing direction.
// Only the visible front faces start rays, even when looking straight down the port.
Shader "Squadra/DartJet"
{
    Properties
    {
        [PerRendererData] _EdgeColor ("Owner color (linear)", Vector) = (0, 0.3, 1, 1)
        [PerRendererData] _Intensity ("Brightness", Float) = 0
        [PerRendererData] _Seed ("Seed", Float) = 0
        [PerRendererData] _OwnClock ("On the owner's clock", Float) = 0
        [PerRendererData] _Clock ("Model time", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _EdgeColor;
            float _Intensity, _Seed, _Clock, _OwnClock;
            static const float3 Hot = float3(.82, .94, 1);
            static const float3 Box = float3(1, .045, .045);

            struct Varyings
            {
                float4 clip : SV_POSITION;
                centroid float3 entry : TEXCOORD0;
            };

            Varyings Vert(float3 vertex : POSITION)
            {
                Varyings o;
                o.entry = float3(vertex.x + .5, vertex.yz * (2 * Box.y));
                o.clip = TransformObjectToHClip(o.entry);
                return o;
            }

            float3 Gas(float3 p, float time, float3 paint)
            {
                float x = saturate(p.x);
                float r = length(p.yz);
                float2 radial = p.yz * rsqrt(dot(p.yz, p.yz) + .000022);
                // Strands travel along the flaring rim. The white core stays on the port axis.
                float waves = sin(17*x - 33*time + radial.y*6) * sin(7*x - 21*time + radial.x*11);
                float fine = .5 + .5*sin(dot(radial, float2(14, 11)) + 1.2*waves + 3*x - 7*time);
                float band = .90 + .26*sin(23*x - 38*time + waves) + .17*waves;
                float width = .008 + .009*(1 - exp2(-4.5*x)) + .014*x;
                float edge = exp2(-42*Sq(r/width - .76) - 3.8*x);
                float core = exp2(-5*Sq(r/.009) - 5.8*x);
                float gas = exp2(-2.2*Sq(r/width) - 3.4*x) * (.75 + .4*waves);
                float3 rim = lerp(paint*paint, Hot, .09) * edge * 1.6*band*(.59 + .75*fine);
                float fade = (1 - smoothstep(.52, 1, x)) * smoothstep(0, .045, x);
                return (rim + Hot*core*2.15 + paint*gas*.51) * fade;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(i.entry));
                float3 dir = -TransformWorldToObjectDir(view);
                float sight = dot(view, TransformObjectToWorldDir(float3(1, 0, 0)));
                float3 safeDir = (step(0, dir)*2 - 1) * max(abs(dir), .000001);
                float3 farSide = float3(0, -Box.yz);
                float3 exitAt = max((Box - i.entry)/safeDir, (farSide - i.entry)/safeDir);
                float reach = max(0, min(exitAt.x, min(exitAt.y, exitAt.z)));

                // Concentrate the samples around the closest approach to the bright throat.
                float3 weight = float3(.0144, 1, 1);
                float nearAxis = clamp(-dot(i.entry * weight, dir) / dot(dir * weight, dir), 0, reach);
                float3 closest = i.entry + dir * nearAxis;
                float radius = .017 + .04*saturate(closest.x);
                float range = radius / max(length(dir.yz) - abs(dir.x)*.055, .001);
                float begin = max(0, nearAxis - range);
                float end = min(reach, nearAxis + range);
                float time = (_OwnClock > .5 ? _Clock : _Time.y) + _Seed * 5;
                float phase = frac(52.9829189 * frac(dot(i.clip.xy, float2(.06711056, .00583715))));
                const int samples = 18;
                float3 increment = dir * ((end - begin) / samples);
                float3 start = i.entry + begin*dir + lerp(.5, phase, .35)*increment;
                float3 sum = 0;
                [loop] for (int j = 0; j < samples; j++)
                    sum += Gas(start + j*increment, time, _EdgeColor.rgb);

                // Limit the end-on brightness so the vane ring remains readable through the gas.
                float scale = length(increment * float3(.11, 1, 1)) / .013;
                float throat = exp2(-Sq(length(closest.yz)/.008)*1.65 - Sq(closest.x/.084));
                float3 energy = sum * scale * lerp(1, .19, sight*sight) + Hot*throat*.95;
                float3 rgb = 2.4 * (1 - exp(-energy * pow(max(0, _Intensity*.25), .7) / 2.4));
                return half4(rgb, .22 * saturate(max(rgb.r, max(rgb.g, rgb.b))));
            }
            ENDHLSL
        }
    }
}
