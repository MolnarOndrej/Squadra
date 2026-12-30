// A Dart's hull as light, over the real one and then in its place (WarpMoment.Light): its outline, its seams and fine
// lines between them creep over it from the tail as space gathers, in the hush it is a dark shape with a burning outline, and at the jump it is white-hot and
// drawn out into a line, tip first, as glass is drawn from a melt. A Dart that arrives goes the other way and cools.
//
// Its echo is the same hull once more, with _Echo on: only the lines, left hanging where the Dart was, crumbling from the
// tail on into the dust that WarpSparks.shader drops at the same time.
//
// The mesh has its nose along +Z and its top along +Y, with edges short enough along Z to bend (WarpHullAsset.cs).
Shader "Squadra/WarpHull"
{
    Properties
    {
        [NoScaleOffset] _Map ("Its lines from above: distance from the outline, seams above, seams below", 2D) = "black" {}
        _Outline ("Brightness of its outline", Range(0, 10)) = 1.6
        _Seams ("Brightness of its seams", Range(0, 10)) = 0.7
        _Contours ("Brightness of the lines between them", Range(0, 10)) = 0.32
        _Heat ("Brightness when it is drawn out", Range(0, 20)) = 3.2
        _Spacing ("How many lines from the outline to the middle of a wing", Range(2, 60)) = 9
        _Width ("Width of the outline, in Dart lengths", Range(0.001, 0.02)) = 0.0045
        _Prism ("How far light is split into colors", Range(0, 1)) = 0.55
        _Lift ("How far off the real hull it lies, in Dart lengths", Range(0, 0.02)) = 0.0022
        [ToggleUI] _Echo ("The echo", Float) = 0
        _EchoSeconds ("Seconds until the echo has crumbled", Range(0.2, 4)) = 1.05
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [ToggleUI] _ZWrite ("Write depth", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+7" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Cull [_Cull]
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Warp.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Outline;
                float _Seams;
                float _Contours;
                float _Heat;
                float _Spacing;
                float _Width;
                float _Prism;
                float _Lift;
                float _Echo;
                float _EchoSeconds;
                float _Cull;
                float _ZWrite;
            CBUFFER_END

            TEXTURE2D(_Map);
            SAMPLER(sampler_Map);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                uint instance : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 hull : TEXCOORD0;     // on the hull: ahead, to the right, toward the top
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                nointerpolation uint instance : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                WarpRecord warp = WarpOf(input.instance);
                float since = Since(warp);
                float share = DrawnShare(warp);
                output.positionCS = Nowhere();
                bool shown = _Echo > 0.5
                    ? !Arrives(warp) && since > -0.03 && since < _EchoSeconds
                    : share < 1.0 && (warp.state.x > 0.0 || warp.state.z > 0.0);
                if (!shown) return output;

                float3 hull = float3(input.positionOS.z, input.positionOS.x, input.positionOS.y);
                float3 normal = float3(input.normalOS.z, input.normalOS.x, input.normalOS.y);
                float3 local = hull;
                if (_Echo > 0.5)
                {
                    float age = max(since, 0.0);
                    local += normal * 0.02 * age;
                    local.x += 0.10 * age * age;
                }
                else
                {
                    float lead = Arrives(warp) ? 0.5 - hull.x : hull.x + 0.5;
                    float thin = DrawnThin(share, lead);
                    local = float3(hull.x + Outward(warp) * DrawnOut(share, lead), hull.yz * thin);
                    // It springs a little as it comes to a stop.
                    if (Arrives(warp) && since > 0.0) local.x += 0.05 * exp(-since * 7.0) * sin(since * 26.0);
                    local += normal * _Lift * thin;
                }

                output.hull = hull;
                output.positionWS = WarpToWorld(warp, local);
                output.normalWS = WarpDirection(warp, normal);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.instance = input.instance;
                return output;
            }

            // The lines of the hull here: its outline, its seams and, between them, lines that follow the outline inward like
            // those of a map.
            float3 LinesOf(float3 hull, bool upper, float seed, float flow)
            {
                // The part of the plane the map shows is WarpHullMap.cs's.
                float2 at = float2(hull.x / 1.04, hull.y / 0.715) + 0.5;
                float3 map = SAMPLE_TEXTURE2D(_Map, sampler_Map, at).rgb;
                float inside = map.r * 0.16;
                float pixel = max(fwidth(inside), 1e-5);
                float width = max(_Width, pixel * 0.7);
                float outline = (1.0 - smoothstep(width * 0.6, width * 1.5, inside)) * min(1.0, _Width / width * 1.5);

                float uneven = ValueNoise3(hull * float3(4.0, 7.0, 7.0) + seed * 7.0) - 0.5;
                float height = map.r * _Spacing + uneven * 1.3 - flow;
                float blur = max(fwidth(height), 1e-4);
                float near = 1.0 - abs(frac(height) - 0.5) * 2.0; // 0 on a line
                float contour = (1.0 - smoothstep(blur * 0.5, blur * 2.4, near)) * saturate(1.0 - blur * 1.6);
                return float3(outline, upper ? map.g : map.b, contour);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                WarpRecord warp = WarpOf(input.instance);
                float since = Since(warp);
                float gather = warp.state.x;
                float hush = warp.state.y;
                float kindled = warp.state.z;
                float3 hull = input.hull;
                float3 normal = normalize(input.normalWS);
                float facing = saturate(abs(dot(normal, ToEye(input.positionWS))));

                float upright = dot(normal, warp.top.xyz);
                float3 lines = LinesOf(hull, upright > 0.0, Seed(warp), since * 0.35);
                // From above the steep sides are a line, and all of them would be outline.
                lines.xy *= lerp(0.25, 1.0, smoothstep(0.1, 0.6, abs(upright)));
                float drawn = lines.x * _Outline + lines.y * _Seams + lines.z * _Contours;
                float3 tint = lerp(Glow(warp, 0.75), Fringe(hull.x * 0.9 + abs(hull.y) * 1.6 + facing * 0.3 + Seed(warp)) * 1.2, _Prism);

                if (_Echo > 0.5)
                {
                    float age = max(since, 0.0) / _EchoSeconds;
                    float grain = ValueNoise3(hull * 26.0 + Seed(warp) * 9.0) * 0.6 + ValueNoise3(hull * 70.0) * 0.4;
                    float left = (hull.x + 0.5) * 0.62 + grain * 0.42 - 0.04 - age;
                    if (left <= 0.0) return 0.0;
                    float ember = exp(-left * 26.0) * smoothstep(0.0, 0.1, since);
                    float fade = pow(saturate(1.0 - age), 0.8) * smoothstep(0.02, 0.16, since);
                    // It is seen from both sides at once, so every line counts about twice.
                    float3 light = tint * (drawn * 0.42 + 0.010) + Glow(warp, 0.9) * ember * (0.05 + drawn) * 0.8;
                    return half4(light * fade * warp.state.w, 0.0);
                }

                if (Arrives(warp))
                {
                    // White-hot as it is drawn together, it cools from the nose back to its owner's color, and then to the paint
                    // beneath. The lines last, running off over the nose.
                    float whole = since - DrawsAhead;
                    float white = whole < 0.0 ? 1.0 : exp(-whole / lerp(0.20, 0.07, hull.x + 0.5));
                    float glows = whole < 0.0 ? 1.0 : exp(-whole / lerp(0.42, 0.16, hull.x + 0.5));
                    float runs = smoothstep(0.0, 0.3, kindled * 1.35 - (0.5 - hull.x) * 0.35);
                    float3 cooling = lerp(Hue(warp) * 0.8, Glow(warp, 1.0) * _Heat, white * white) * glows * (0.30 + 0.70 * facing * facing)
                        + tint * drawn * 1.6 * kindled * runs;
                    return half4(cooling * warp.state.w, saturate(glows * 1.4) * warp.state.w);
                }

                // The lines come over it from the tail, a bright front before them, and pulse forward ever faster.
                float reached = lerp(-0.65, 0.75, smoothstep(0.05, 0.9, gather));
                float covered = smoothstep(reached + 0.02, reached - 0.12, hull.x);
                float front_ = Bell((hull.x - reached) / 0.03);
                float beat = frac(-since * since * 0.55);
                float run = Bell((hull.x + 0.6 - 1.3 * beat) / 0.09) * smoothstep(0.35, 0.8, gather);
                float3 light = tint * drawn * covered * (0.18 + 0.42 * gather + 1.6 * run)
                    + tint * front_ * (0.04 + drawn) * 1.2 * smoothstep(0.0, 0.1, gather);

                // The hush: a dark shape with a burning outline.
                light = lerp(light, Glow(warp, 1.0) * float3(1.0, 0.88, 0.70) * (lines.x * _Outline * 1.9 + lines.y * _Seams * 0.5), hush);
                float dark = 0.93 * hush;

                // The jump: light all through.
                float share = DrawnShare(warp);
                float melt = saturate(kindled * 1.25 - (0.5 - hull.x) * 0.7 * (1.0 - kindled) - 0.1 * (1.0 - kindled));
                // It heats from the nose back: the tail still glows in its owner's color as the tip runs away in white.
                float heat = saturate(share * 1.7 + hull.x * 0.9 - 0.02);
                float3 hot = lerp(Hue(warp) * 0.55, Glow(warp, 1.0) * _Heat, heat * heat) * (0.30 + 0.70 * facing * facing);
                light = lerp(light, hot + tint * drawn, melt);
                return half4(light * warp.state.w, saturate(max(dark, melt)) * warp.state.w);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
