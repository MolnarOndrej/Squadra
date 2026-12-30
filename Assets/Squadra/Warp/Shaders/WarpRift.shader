// Where a Dart pierces space: a hole that springs open round its line of light and closes again, across the Dart's way. Its
// rim splits light, and through it the sky is seen from another place: the camera's own picture, turned round and farther
// away, with a few of its stars running off. The lip and the tears round it are WarpThreads.shader's. Its mesh is one quad.
Shader "Squadra/WarpRift"
{
    Properties
    {
        _Rim ("Brightness of its rim", Range(0, 20)) = 2.4
        _Sky ("Brightness of the sky inside", Range(0, 8)) = 1.35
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
            #include "WarpPicture.hlsl"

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
                nointerpolation float2 middle : TEXCOORD3; // of the hole, on the screen
                nointerpolation float depth : TEXCOORD4;   // from the camera, where the warp ends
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
                output.positionCS = WarpToScreen(position);
                output.across = across;
                output.middle = ScreenOf(TransformWorldToHClip(WarpToWorld(warp, float3(Focus(warp), 0.0, 0.0))));
                output.depth = WarpDepth(warp);
                output.view = float3(dot(view, warp.ahead.xyz), dot(view, right), dot(view, warp.top.xyz));
                output.instance = input.instance;
                return output;
            }

            // The dark beyond, with a breath of cloud in it that slides behind the hole as the camera moves.
            float3 DarkBeyond(WarpRecord warp, float2 at, float3 view, float since)
            {
                float2 slope = view.yz / max(abs(view.x), 0.25);
                float cloud = ValueNoise3(float3(at * 5.0 + slope * 0.4, since * 0.7 + Seed(warp) * 9.0));
                return lerp(float3(0.003, 0.002, 0.012), Hue(warp) * float3(0.045, 0.045, 0.075), cloud * cloud);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                WarpRecord warp = WarpOf(input.instance);
                float since = RiftAge(warp);
                float2 open = RiftOpen(since);
                // Told as if it were round, however far it has shut.
                float2 at = input.across / max(open / max(max(open.x, open.y), 1e-3), 0.02);
                float off = length(at);
                float2 round = at / max(off, 1e-4);

                // The rim is uneven, and creeps.
                float seed = Seed(warp) * 23.0;
                float torn = ValueNoise3(float3(round * 1.7, since * 1.8 + seed)) - 0.5
                    + 0.45 * (ValueNoise3(float3(round * 7.0, since * 3.0 + seed + 5.0)) - 0.5);
                float radius = RiftRadius * RiftSize(warp) * max(open.x, open.y) * (1.0 + 0.17 * torn);
                float fade = saturate(max(open.x, open.y) * 3.0) * smoothstep(0.0, 0.12, open.x) * warp.state.w * warp.shares.z;

                float pixel = max(fwidth(off), 1e-5);
                float thin = max(0.0065, pixel * 0.8);
                float3 from = off - radius - float3(_Split, 0.0, -_Split) * (0.6 + 0.8 * torn);
                float3 rim = exp(-from * from / (thin * thin)) * min(1.0, 0.0065 / thin * 1.4) + 0.10 * exp(-abs(from) * 34.0);

                float inside = smoothstep(radius + pixel, radius - max(pixel, 0.012), off);
                float heat = 1.0 + 2.5 * exp(-since / 0.07);
                float3 color = rim * lerp(Glow(warp, 0.9), 1.0, 0.3) * _Rim * heat;
                // It burns unevenly, here and there not at all.
                color *= lerp(0.15, 1.35, smoothstep(0.25, 0.75, ValueNoise3(float3(round * 2.3, since * 2.0 + seed + 11.0))));
                float3 beyond = DarkBeyond(warp, at, input.view, since);
                if (_HasPicture > 0.5)
                {
                    float2 here = input.positionCS.xy / _ScreenParams.xy;
                    float2 there = input.middle - (here - input.middle) * 1.7 + float2(0.13, -0.09);
                    // Whatever lies past the picture is met again, as in a mirror.
                    there = 1.0 - abs(frac(there * 0.5) * 2.0 - 1.0);
                    beyond += PictureBeyond(there, input.depth, 0.0) * lerp(1.0, Hue(warp), 0.35);
                }

                color += inside * beyond * _Sky;
                // Where the Dart goes through, or comes from, there is only light.
                float passes = Arrives(warp) ? smoothstep(-0.32, -0.2, Since(warp)) * exp(-max(Since(warp), 0.0) / 0.10) : exp(-max(Since(warp), 0.0) / 0.14);
                // The light is soon as thin as the line it leaves, so that the sky beyond is seen.
                float core = length(input.across) / ((0.16 * RiftSize(warp) + 0.02) * lerp(1.0, 0.33, smoothstep(0.0, 0.13, Since(warp))));
                color += Glow(warp, 0.85) * (4.0 * Bell(core * 2.0) + 0.8 * Bell(core)) * passes;
                // Nothing reaches the quad's border.
                float border = smoothstep(RiftRadius * Border, RiftRadius * Border * 0.7, length(input.across));
                return half4(color * fade * border, inside * 0.92 * fade);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
