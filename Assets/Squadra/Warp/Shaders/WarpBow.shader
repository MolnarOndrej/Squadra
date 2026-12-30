// The bow wave of a warp: a thin, open, curved shell of split light ahead of the Dart, as if space were a film of soap that
// its nose pushes in. It is seen where the eye looks along it, split like the edge of a bubble, and by fine streamlines that
// run back from the point. As the Dart pierces it, it tears open from the point and is swept back.
// The mesh (WarpMeshes.cs) only counts: x round the shell and y from the point to the rim, both from 0 to 1.
Shader "Squadra/WarpBow"
{
    Properties
    {
        _Brightness ("Brightness", Range(0, 8)) = 1.5
        _Length ("How far back it reaches, in Dart lengths", Range(0.2, 4)) = 1.75
        _Radius ("Its radius at the rim, in Dart lengths", Range(0.2, 3)) = 0.82
        _Lines ("How many streamlines", Range(8, 200)) = 84
        _Prism ("How far light is split into colors", Range(0, 1)) = 0.8
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+11" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Warp.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Brightness;
                float _Length;
                float _Radius;
                float _Lines;
                float _Prism;
            CBUFFER_END

            static const float SweepSeconds = 0.55;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 shell : TEXCOORD0;
                uint instance : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 shell : TEXCOORD2;
                nointerpolation uint instance : TEXCOORD3;
            };

            // Its outline: how far from the point, and how wide there.
            float2 Outline(float down, float swept)
            {
                float x = _Length * pow(down, 1.35);
                float radius = _Radius * sqrt(down * (down + 0.30)) / sqrt(1.30);
                return float2(x * (1.0 + 0.7 * swept) + 0.5 * swept, radius * (1.0 + 1.1 * swept));
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                WarpRecord warp = WarpOf(input.instance);
                float since = Since(warp);
                output.positionCS = Nowhere();
                if (warp.state.x <= 0.0 && (since < 0.0 || since > SweepSeconds)) return output;

                float swept = since > 0.0 ? 1.0 - exp(-since * 4.0) : 0.0;
                float down = max(input.shell.y, 0.0005);
                float2 here = Outline(down, swept);
                float2 next = Outline(down + 0.01, swept);
                float2 round;
                sincos(Tau * input.shell.x, round.y, round.x);
                // The shell leans on the point ahead of a Dart that leaves. One that arrives pushes it out before its nose.
                float point_ = Arrives(warp) ? 1.05 + 1.6 * swept : Focus(warp) + 0.02;
                float3 local = float3(point_ - here.x, round * here.y);
                float2 slope = normalize(next - here);
                output.positionWS = WarpToWorld(warp, local);
                output.normalWS = WarpDirection(warp, float3(slope.y, round * slope.x));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.shell = float2(input.shell.x, down);
                output.instance = input.instance;
                return output;
            }

            half4 Fragment(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                WarpRecord warp = WarpOf(input.instance);
                float since = Since(warp);
                float down = input.shell.y;
                float2 round;
                sincos(Tau * input.shell.x, round.y, round.x);
                float seed = Seed(warp);

                // Streamlines from the point back, each as long and as bright as it likes, with light running down them.
                float number = input.shell.x * _Lines;
                float which = floor(number);
                float2 own = Hash22(float2(which + 0.5, seed * 13.0 + 0.7));
                float blur = max(fwidth(number), 1e-4);
                float beside = abs(frac(number) - 0.3 - 0.4 * own.y);
                float line_ = (1.0 - smoothstep(blur * 0.5, blur * 1.6, beside)) * saturate(1.0 - blur * 1.5);
                float runs = frac(down * 0.9 - since * (0.5 + 0.5 * own.x) + own.y * 5.0);
                line_ *= own.x * own.x * smoothstep(1.0, 0.45, down / lerp(0.45, 1.0, own.y)) * (0.35 + 1.5 * runs * runs * runs);

                // Its edge, where the eye looks along it, splits light. Parts of the shell are missing.
                float veil = ValueNoise3(float3(round * 2.4, down * 4.0 + since * 0.5 + seed * 3.0));
                float there = smoothstep(0.22, 0.62, ValueNoise3(float3(round * 1.25 + seed * 9.0, down * 0.8)));
                float facing = abs(dot(normalize(input.normalWS), ToEye(input.positionWS)));
                float edge = exp(-facing * 9.0);
                float sheen = exp(-facing * 3.2);

                float gather = warp.state.x;
                float hush = warp.state.y;
                float light;
                if (since < 0.0)
                {
                    // It grows from the point back, and is drawn into it again in the hush.
                    float grown = smoothstep(gather * 1.25, gather * 1.25 - 0.45, down);
                    float drawn = smoothstep(1.05 - hush * 1.3, 0.75 - hush * 1.3, down);
                    light = Arrives(warp) ? 0.0 : gather * gather * grown * drawn * (1.0 + 2.0 * hush);
                }
                else
                {
                    // Torn open from the point; its torn edge burns.
                    float hole = since / SweepSeconds * 1.1 + 0.16 * (veil - 0.5);
                    float left = smoothstep(hole, hole + 0.05, down);
                    light = (left + 1.6 * exp(-abs(down - hole) * 34.0)) * pow(1.0 - saturate(since / SweepSeconds), 1.5) * (Arrives(warp) ? 1.3 : 1.0);
                }

                light *= _Brightness * smoothstep(1.0, 0.5, down) * warp.state.w * warp.shares.x * (front ? 1.0 : 0.5);
                float3 split = Fringe(facing * 2.6 + down * 0.35 + veil * 0.25 + seed) * 1.3;
                float3 color = lerp(Glow(warp, 0.7), split, _Prism) * (edge * 1.1 + sheen * 0.10 * (0.4 + veil)) * there
                    + lerp(Glow(warp, 0.7), Fringe(own.y + down * 0.5) * 1.2, _Prism * 0.7) * line_ * (0.30 + 0.70 * sheen);
                return half4(color * light, 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
