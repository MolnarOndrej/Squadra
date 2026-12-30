// Where a Dart pierces space: a hole that springs open round its line of light and closes again, across the Dart's way. Its
// rim splits light, and inside another sky streams away. The cracks that run out of it are WarpThreads.shader's. Its mesh is one quad.
Shader "Squadra/WarpRift"
{
    Properties
    {
        _Rim ("Brightness of its rim", Range(0, 20)) = 2.6
        _Sky ("Brightness of the sky inside", Range(0, 8)) = 0.8
        _Split ("How far its rim is split into colors, in Dart lengths", Range(0, 0.05)) = 0.012
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+9" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Warp.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Rim;
                float _Sky;
                float _Split;
            CBUFFER_END

            // How much farther than its rim the quad reaches.
            static const float Border = 2.4;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 corner : TEXCOORD0;
                uint instance : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 across : TEXCOORD0;
                float3 view : TEXCOORD1; // from the eye, in the warp's own space
                nointerpolation uint instance : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                WarpRecord warp = WarpOf(input.instance);
                float since = RiftAge(warp);
                output.positionCS = Nowhere();
                if (since <= 0.0 || since >= RiftCloses || warp.shares.z <= 0.0) return output;

                float2 across = input.corner.xy * RiftRadius * Border;
                float3 position = WarpToWorld(warp, float3(Focus(warp), across));
                float3 right = cross(warp.top.xyz, warp.ahead.xyz);
                float3 view = -ToEye(position);
                output.positionCS = TransformWorldToHClip(position);
                output.across = across;
                output.view = float3(dot(view, warp.ahead.xyz), dot(view, right), dot(view, warp.top.xyz));
                output.instance = input.instance;
                return output;
            }

            // The sky beyond, as the inside of a well the eye looks down: streaks of its stars on the wall, running away.
            float3 SkyBeyond(WarpRecord warp, float2 at, float3 view, float radius, float since)
            {
                float2 slope = view.yz / max(abs(view.x), 0.25);
                float3 light = 0.0;
                [unroll] for (int layer = 0; layer < 3; layer++)
                {
                    // Each layer further in, so that they slide against each other as the camera moves.
                    float deep = 0.25 + 0.45 * layer;
                    float2 there = at + slope * deep * 0.35;
                    float off = length(there) / max(radius, 1e-3);
                    float angle = atan2(there.y, there.x) / Tau;
                    float cells = 70.0 + 34.0 * layer;
                    float cell = floor(angle * cells);
                    float own = Hash21(float2(cell + 0.5, layer * 17.0 + Seed(warp) * 31.0));
                    float beam = 1.0 - abs(frac(angle * cells) - 0.5) * 2.0;
                    float run = frac(0.55 * log2(max(off, 0.02)) + since * lerp(1.0, 2.2, own) + own * 7.0);
                    float streak = pow(run, 5.0) * smoothstep(0.35, 0.9, beam) * step(0.45, own);
                    light += streak * lerp(Hue(warp), Fringe(own * 3.0), 0.5) * smoothstep(0.05, 0.4, off) * (1.0 - 0.25 * layer);
                }

                float off = length(at) / max(radius, 1e-3);
                float cloud = ValueNoise3(float3(at * 5.0 + slope * 0.4, since * 0.7 + Seed(warp) * 9.0));
                float3 deep = lerp(float3(0.003, 0.002, 0.012), Hue(warp) * float3(0.035, 0.035, 0.060), cloud * cloud);
                return deep + light * 0.8 * smoothstep(0.15, 0.9, off) + float3(0.7, 0.85, 1.0) * exp(-off * off * 30.0) * 0.25;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                WarpRecord warp = WarpOf(input.instance);
                float since = RiftAge(warp);
                float open = RiftSize(warp) * RiftOpen(since);
                float2 at = input.across;
                float off = length(at);
                float2 round = at / max(off, 1e-4);

                // The rim is uneven, and creeps.
                float seed = Seed(warp) * 23.0;
                float torn = ValueNoise3(float3(round * 1.7, since * 1.8 + seed)) - 0.5
                    + 0.45 * (ValueNoise3(float3(round * 7.0, since * 3.0 + seed + 5.0)) - 0.5);
                float radius = RiftRadius * open * (1.0 + 0.26 * torn);
                float fade = saturate(open * 3.0) * warp.state.w * warp.shares.z;

                float pixel = max(fwidth(off), 1e-5);
                float thin = max(0.0065, pixel * 0.8);
                float3 from = off - radius - float3(_Split, 0.0, -_Split) * (0.6 + 0.8 * torn);
                float3 rim = exp(-from * from / (thin * thin)) * min(1.0, 0.0065 / thin * 1.4) + 0.10 * exp(-abs(from) * 34.0);

                float inside = smoothstep(radius + pixel, radius - max(pixel, 0.012), off);
                float heat = 1.0 + 2.5 * exp(-since / 0.07);
                float3 color = rim * lerp(Glow(warp, 0.9), 1.0, 0.3) * _Rim * heat;
                // It burns unevenly, here and there not at all.
                color *= lerp(0.15, 1.35, smoothstep(0.25, 0.75, ValueNoise3(float3(round * 2.3, since * 2.0 + seed + 11.0))));
                color += inside * SkyBeyond(warp, at, input.view, radius, since) * _Sky;
                // Nothing reaches the quad's border.
                float border = smoothstep(RiftRadius * Border, RiftRadius * Border * 0.7, off);
                return half4(color * fade * border, inside * 0.92 * fade);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
