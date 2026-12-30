// The lines of a warp, as ribbons turned to the camera, one kind after the other by their numbers: the threads of light
// drawn out of the empty space round the Dart to the point ahead of its nose, the braid of filaments its line of light
// breaks into, the lip of the hole it goes through and the ripple that runs off, the tears round the hole, and the line
// itself. All of them belong to one mesh (WarpMeshes.cs), drawn once for every Dart that warps.
//
// A line never gets thinner than about a pixel. It gets fainter instead, so that a fleet far away doesn't flicker.
Shader "Squadra/WarpThreads"
{
    Properties
    {
        _Threads ("Brightness of the threads that gather", Range(0, 8)) = 2.6
        _Filaments ("Brightness of the filaments left behind", Range(0, 8)) = 1.1
        _Rings ("Brightness of the hole's lip and of the ripple", Range(0, 8)) = 1.2
        _Cracks ("Brightness of the tears round the hole", Range(0, 10)) = 1.6
        _Line ("Brightness of the line itself", Range(0, 30)) = 7
        _Prism ("How far light is split into colors", Range(0, 1)) = 0.8
        _LeastPixels ("The thinnest a line gets, in pixels at 1080p", Range(0.5, 6)) = 3
        [HideInInspector] _Counts ("Threads, filaments, rings, cracks", Vector) = (72, 12, 4, 30)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+12" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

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
                float _Threads;
                float _Filaments;
                float _Rings;
                float _Cracks;
                float _Line;
                float _Prism;
                float _LeastPixels;
                float4 _Counts;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 ribbon : TEXCOORD0; // the side, -1 or 1; how far along it, 0 to 1; its number
                uint instance : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float side : TEXCOORD0;
                float3 light : TEXCOORD1;
                float3 split : TEXCOORD2; // the color at its edges
            };

            struct Strand
            {
                float width;  // half of it, in Dart lengths
                float light;
                float heat;
                float turn;   // where it is in the split of colors
            };

            // ---- the threads that gather

            // They come in bundles of six.
            static const float Bundle = 6.0;

            float3 ThreadAt(WarpRecord warp, float number, float along)
            {
                float bundle = floor(number / Bundle);
                float strand = (number - bundle * Bundle) / (Bundle - 1.0) - 0.5;
                float2 one = Hash22(float2(bundle * 1.37 + 0.5, Seed(warp) * 7.1 + 3.3));
                float2 two = Hash22(float2(bundle * 2.11 + 9.5, Seed(warp) * 3.7 + 1.9));
                float2 three = Hash22(float2(number * 1.93 + 0.7, Seed(warp) + 5.1)) - 0.5;
                float out_ = 1.0 - along;

                // The threads of a bundle part toward the outside, and pass over one another on the way in.
                float part = strand * out_ * (0.35 + 0.65 * out_) + 0.10 * sin(along * 7.0 + strand * 9.0 + two.y * Tau) * out_ * along;
                float angle = Tau * (bundle * 0.618034 + one.x * 0.22) + Seed(warp) * 2.4 + part * lerp(0.35, 1.0, one.y);
                float from = lerp(-2.0, 1.8, two.x) + (strand + three.x * 0.5) * out_ * 0.9;
                float reach = lerp(0.9, 2.5, one.y * one.y) * (1.0 + three.y * 0.35);

                // An easy curve: in from the side, then swept round and into the point along the Dart's way.
                float bend = along * along * (3.0 - 2.0 * along);
                float x = lerp(from, Focus(warp), bend) - Outward(warp) * 0.34 * sin(along * along * 3.14159) * (0.4 + 0.6 * one.y);
                float funnel = reach * pow(saturate(out_), 1.7) + 0.05 * out_ * along;
                angle += lerp(0.9, 2.3, two.y) * along * along * (3.0 - 2.0 * along) + 0.20 * sin(Since(warp) * 1.1 + two.y * Tau + along * 2.0) * out_;
                float2 round;
                sincos(angle, round.y, round.x);
                return float3(x, round * funnel);
            }

            Strand Thread(WarpRecord warp, float number, float along)
            {
                Strand strand;
                float bundle = floor(number / Bundle);
                float together = Hash21(float2(bundle * 3.17 + 0.3, Seed(warp) * 1.9 + 7.7));
                float own = Hash21(float2(number * 2.37 + 0.9, Seed(warp) * 4.1 + 2.2));
                float gather = warp.state.x;
                float hush = warp.state.y;

                // Light runs down it to the point, faster the closer the jump: out of it where a Dart arrives.
                float run = frac(Since(warp) * lerp(0.40, 0.75, together) + together * 5.3 + own * 0.22);
                float way = Arrives(warp) ? 1.0 - along : along;
                float behind = run * 1.6 - way;
                float pulse = behind > 0.0 ? exp(-behind * 4.0) : exp(behind * 40.0);
                float awake = smoothstep(together * 0.65, together * 0.65 + 0.3, gather);

                // As it draws tight its slack end comes in, and in the hush all of it.
                float slack = lerp(lerp(-0.3, 0.42, smoothstep(0.6, 1.0, gather)), 1.0, hush);
                float drawn = smoothstep(slack, slack + 0.3, along + 0.001);
                strand.width = lerp(0.0022, 0.0050, pulse * own);
                // Five bundles lead, and the others only accompany them.
                strand.light = _Threads * awake * drawn * smoothstep(0.0, 0.35, along) * lerp(0.35, 1.0, own * own)
                    * (bundle < 4.5 ? 1.15 : 0.28) * (0.07 + 0.75 * pulse * (0.35 + 0.65 * along) + 0.45 * along * along) * (1.0 - hush);
                strand.heat = 0.35 + 0.6 * pulse + 0.3 * along + hush;
                strand.turn = together + own * 0.25 + along * 0.7;
                return strand;
            }

            // ---- the filaments the line breaks into

            static const float Braided = 5.0;

            // How far along the line it is, in Dart lengths.
            float FilamentReach(float along)
            {
                return 0.3 + 13.0 * along * along;
            }

            float3 FilamentAt(WarpRecord warp, float number, float along)
            {
                float since = max(Since(warp), 0.0);
                float own = Hash21(float2(number * 2.71 + 1.3, Seed(warp) * 2.3 + 0.9));
                float x = FilamentReach(along);
                float loose = 1.0 - exp(-since * 1.0);
                // Five are braided, evenly and close. The others lie round them as they like.
                bool braided = number < Braided - 0.5;
                float swell = 0.5 + 0.5 * sin(x * (braided ? 0.8 : lerp(0.5, 1.0, own)) + (braided ? 0.0 : own * Tau));
                float radius = 0.004 + (braided ? 0.085 : 0.05 + 0.20 * own) * loose * (0.25 + 0.75 * swell);
                float angle = Tau * number / Braided + x * (braided ? 1.15 : lerp(0.6, 1.3, own)) - since * (braided ? 0.5 : lerp(0.3, 0.8, own));
                float2 round;
                sincos(angle, round.y, round.x);
                // The braid as a whole drifts off the straight line as it cools.
                float2 drift = float2(ValueNoise2(float2(x * 0.35 + Seed(warp) * 9.0, since * 0.3)),
                    ValueNoise2(float2(x * 0.35 - Seed(warp) * 5.0, since * 0.3 + 7.0))) - 0.5;
                return float3((x - 0.8) * Outward(warp), round * radius + drift * 0.60 * loose * loose);
            }

            Strand Filament(WarpRecord warp, float number, float along)
            {
                Strand strand;
                float since = Since(warp);
                float own = Hash21(float2(number * 2.71 + 1.3, Seed(warp) * 2.3 + 0.9));
                float x = FilamentReach(along);
                // It breaks up into pieces that shorten until none are left.
                float gone = lerp(-0.45, 0.95, saturate(since / 2.7));
                float whole = smoothstep(gone, gone + 0.4, ValueNoise2(float2(x * 0.9 - since * 0.8, own * 31.0 + number)));
                float cool = exp(-max(since, 0.0) / 0.55);
                strand.width = 0.0020 + 0.0022 * own;
                // Each starts at a place of its own, so that the end near the Dart runs to a point.
                strand.light = _Filaments * sqrt(warp.shares.z) * smoothstep(0.05, 0.30, since) * whole * (0.16 + 1.1 * cool)
                    * (number < Braided - 0.5 ? 1.15 : 0.35) * exp(-along * 2.2) * smoothstep(1.0, 0.8, along) * smoothstep(0.35 + 0.9 * own, 1.3 + 1.2 * own, x);
                strand.heat = 0.25 + 0.9 * cool;
                strand.turn = own + x * 0.10 + since * 0.2;
                return strand;
            }

            // ---- the lip of the hole, and the ripple

            float RingAge(WarpRecord warp, float number)
            {
                return Since(warp) - 0.02 * number;
            }

            float3 RingAt(WarpRecord warp, float number, float along)
            {
                // The last one is the wide, slow ripple of space itself, round the place of the jump.
                bool wide = number > _Counts.z - 1.5;
                float age = max(RingAge(warp, wide ? 0.0 : number), 0.0);
                float angle = Tau * along;
                float2 round;
                sincos(angle, round.y, round.x);
                float wave = ValueNoise2(round * 1.6 + float2(number * 7.3 + Seed(warp) * 11.0, age * 0.9)) - 0.5;
                if (wide)
                {
                    // Curved like a saddle, so that from no side it is a mere stroke.
                    float spread = 2.5 * (1.0 - exp(-age * 1.9));
                    float bent = 0.10 * cos(2.0 * angle + Seed(warp) * Tau) + 0.03 * cos(3.0 * angle + age * 2.0);
                    return float3(Focus(warp) - Outward(warp) * (0.10 + bent) * spread, round * spread * (1.0 + 0.03 * cos(3.0 * angle + Seed(warp) * 9.0)));
                }

                // The lip: space is pushed out round the hole, back toward the Dart, wider and fainter from ring to ring.
                float2 radius = RiftRadius * RiftSize(warp) * RiftOpen(RiftAge(warp)) * (1.10 + 0.17 * number + 0.05 * number * number);
                float x = Focus(warp) - Outward(warp) * (0.035 + 0.05 * number) * (1.0 + 0.8 * wave);
                return float3(x, round * radius * (1.0 + 0.16 * wave));
            }

            Strand Ring(WarpRecord warp, float number, float along)
            {
                Strand strand;
                bool wide = number > _Counts.z - 1.5;
                float age = RingAge(warp, wide ? 0.0 : number);
                float2 round;
                sincos(Tau * along, round.y, round.x);
                float arcs = ValueNoise2(round * 2.2 + float2(number * 3.1 + Seed(warp) * 5.0, 2.0));
                strand.width = wide ? 0.0042 : 0.0026;
                // The ripple is a ring round the way of the Dart: looked at from the side it is a mere stroke, and not shown.
                float facing = abs(dot(warp.ahead.xyz, ToEye(warp.place.xyz)));
                float light = wide ? 0.34 * exp(-age / 0.30) * smoothstep(0.9, 0.5, age) * smoothstep(0.17, 0.42, facing)
                    : 0.55 * exp(-number * 0.55) * (0.35 + 0.65 * exp(-age / 0.15)) * smoothstep(RiftCloses, RiftHolds, RiftAge(warp));
                strand.light = age > 0.0 ? _Rings * light * smoothstep(0.25, 0.75, arcs) * smoothstep(0.0, 0.05, age) : 0.0;
                strand.heat = wide ? 0.35 : 0.3 + 0.6 * exp(-age / 0.15);
                strand.turn = along * 2.0 + age * 0.6 + number * 0.21;
                return strand;
            }

            // ---- the cracks round the hole

            // Hairlines, as in a skin about to tear. They come in threes: one runs out from the rim, and two leave it on the way.
            static const float Forks = 3.0;

            // It bends one way and another, without a corner: with corners it would be lightning.
            float Bending(float at, float seed)
            {
                return ValueNoise2(float2(at, seed)) - 0.5;
            }

            // Where along the first one a fork leaves it.
            float ForkAt(WarpRecord warp, float number)
            {
                float fork = number - floor(number / Forks) * Forks;
                return fork < 0.5 ? 0.0 : lerp(0.12, 0.6, Hash21(float2(number * 1.3 + 0.2, Seed(warp) * 8.0 + 3.0)));
            }

            float3 CrackAt(WarpRecord warp, float number, float along)
            {
                float first = floor(number / Forks);
                float2 one = Hash22(float2(first * 1.71 + 0.4, Seed(warp) * 6.3 + 1.1));
                float2 own = Hash22(float2(number * 2.37 + 5.3, Seed(warp) * 9.1 + 0.6));
                float leaves = ForkAt(warp, number);
                float reach = lerp(0.10, 0.62, one.y * one.y);
                float out_ = reach * (leaves + along * (1.0 - leaves) * (leaves > 0.0 ? lerp(0.35, 0.9, own.x) : 1.0));

                float seed = first * 3.7 + Seed(warp) * 50.0;
                float together = min(out_, reach * leaves + (leaves > 0.0 ? 0.0 : 10.0));
                float aside = (Bending(together * 4.0, seed) - Bending(0.0, seed)) * 0.30;
                if (leaves > 0.0)
                {
                    float gone = out_ - together;
                    aside += gone * (own.y > 0.5 ? 1.0 : -1.0) * lerp(0.35, 0.9, own.x)
                        + (Bending(gone * 5.0, seed + own.x * 9.0) - Bending(0.0, seed + own.x * 9.0)) * 0.16;
                }

                float angle = Tau * (first * 0.618034 + one.x * 0.3) + Seed(warp) * 9.0;
                float2 round;
                sincos(angle, round.y, round.x);
                float2 across = round * (RiftRadius * RiftSize(warp) * RiftOpen(RiftAge(warp)) * 0.97 + out_) + float2(-round.y, round.x) * aside * smoothstep(0.0, 0.12, out_);
                return float3(Focus(warp) - Outward(warp) * 0.30 * out_ * out_, across);
            }

            Strand Crack(WarpRecord warp, float number, float along)
            {
                Strand strand;
                float age = RiftAge(warp);
                float first = floor(number / Forks);
                float2 one = Hash22(float2(first * 1.71 + 0.4, Seed(warp) * 6.3 + 1.1));
                float leaves = ForkAt(warp, number);
                float way = leaves + along * (1.0 - leaves);
                // They shoot out one after another and burn out from the tip back.
                float shot = smoothstep(way * 0.08, way * 0.08 + 0.02, age - one.x * 0.04);
                float left = 1.0 - smoothstep(0.0, 0.5, way * 0.6 + (age - 0.12) / 0.40);
                strand.width = lerp(0.0028, 0.0008, way) * (leaves > 0.0 ? 0.7 : 1.0);
                strand.light = _Cracks * shot * left * (1.0 - along * along) * (0.5 + 1.5 * exp(-max(age, 0.0) / 0.08));
                strand.heat = 0.55 - 0.4 * way;
                strand.turn = one.x * 2.0 + way * 0.9;
                return strand;
            }

            // ---- the line

            // From where it starts to where it ends now, along the Dart's way outward.
            float2 LineSpan(WarpRecord warp)
            {
                float since = Since(warp);
                float share = DrawnShare(warp);
                float tip = 0.47 + DrawnReach(share);
                // What is left of it runs away after the Dart, or into it.
                float left = Arrives(warp) ? since - DrawsAhead : since - 0.30;
                float tail = -0.2 + Beyond * pow(saturate(left / 1.5), 2.6);
                // The hair, from the nose on.
                if (!Arrives(warp) && share <= 0.0) return float2(0.5, 0.5 + Beyond * 0.5 * smoothstep(0.15, 1.0, warp.state.x));
                if (Arrives(warp)) return float2(0.35, since < DrawsAhead ? Beyond : max(Beyond * exp(-(since - DrawsAhead) / 0.10), 0.36));
                tip = since < 0.0 ? max(tip, 0.5 + Beyond * 0.5) : tip;
                return float2(since < 0.0 ? 0.5 : tail, max(tip, tail + 0.01));
            }

            float3 LineAt(WarpRecord warp, float along)
            {
                float2 span = LineSpan(warp);
                return float3(lerp(span.x, span.y, along * along * along) * Outward(warp), 0.0, 0.0);
            }

            Strand Line(WarpRecord warp, float along)
            {
                Strand strand;
                float since = Since(warp);
                float share = DrawnShare(warp);
                float age = max(since, 0.0);
                float shine = Arrives(warp)
                    ? smoothstep(0.02, 0.35, warp.state.x) * 0.10 + smoothstep(0.0, 0.25, 1.0 - share) * step(share, 0.999) * (since < 0.0 ? 1.0 : exp(-age / 0.10))
                    : smoothstep(0.02, 0.3, share) * (exp(-age / 0.13) + 0.16 * exp(-age / 0.5));
                // Before the jump a hair of light runs ahead already, to the point where every line of a squadron meets.
                float hair = Arrives(warp) || since >= 0.0 ? 0.0 : warp.state.x * warp.state.x * 0.026 * (warp.shares.z < 1.0 ? 1.7 : 1.0);
                strand.width = 0.0035 + 0.010 * exp(-age / 0.08) * (since < 0.0 ? 0.0 : 1.0);
                // Those of a squadron are many, side by side.
                strand.light = _Line * lerp(0.35, 1.0, warp.shares.z) * (shine + hair) * exp(-along * 1.6) * smoothstep(1.0, 0.75, along);
                strand.heat = (0.55 + 0.6 * exp(-age / 0.25)) * lerp(0.55, 1.0, warp.shares.z);
                strand.turn = 0.1 + along * 0.4;
                return strand;
            }

            float3 PointOf(WarpRecord warp, float number, float along)
            {
                float filament = number - _Counts.x;
                float ring = filament - _Counts.y;
                float crack = ring - _Counts.z;
                float3 at;
                if (filament < 0.0) at = ThreadAt(warp, number, along);
                else if (ring < 0.0) at = FilamentAt(warp, filament, along);
                else if (crack < 0.0) at = RingAt(warp, ring, along);
                else if (crack < _Counts.w) at = CrackAt(warp, crack, along);
                else at = LineAt(warp, along);
                return at;
            }

            Strand StrandOf(WarpRecord warp, float number, float along)
            {
                float filament = number - _Counts.x;
                float ring = filament - _Counts.y;
                float crack = ring - _Counts.z;
                Strand strand;
                if (filament < 0.0) strand = Thread(warp, number, along);
                else if (ring < 0.0) strand = Filament(warp, filament, along);
                else if (crack < 0.0) strand = Ring(warp, ring, along);
                else if (crack < _Counts.w) strand = Crack(warp, crack, along);
                else strand = Line(warp, along);
                return strand;
            }

            // Whether this warp has that line at all. In a squadron the threads and the ripple belong to it as a whole, and the
            // lip and the tears to its first Dart.
            bool Has(WarpRecord warp, float number)
            {
                float filament = number - _Counts.x;
                float ring = filament - _Counts.y;
                float crack = ring - _Counts.z;
                if (filament < 0.0) return floor(number / Bundle) + 0.5 <= warp.shares.y * _Counts.x / Bundle;
                if (ring < 0.0 || crack >= _Counts.w) return warp.shares.z > 0.0;
                if (crack < 0.0) return (ring > _Counts.z - 1.5 ? warp.shares.w : warp.shares.z) > 0.6;
                return warp.shares.z > 0.6;
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                WarpRecord warp = WarpOf(input.instance);
                float along = input.ribbon.y;
                float number = input.ribbon.z;
                bool gathers = number < _Counts.x;
                float after = number - _Counts.x - _Counts.y - _Counts.z;
                bool line_ = after >= _Counts.w;
                bool before = (after >= 0.0 ? RiftAge(warp) : Since(warp)) < 0.0;
                output.positionCS = Nowhere();
                if (gathers ? !before : (before && !line_)) return output;
                if (!Has(warp, number)) return output;

                Strand strand = StrandOf(warp, number, along);
                strand.light *= warp.state.w;

                static const float Step = 0.012;
                float3 here = PointOf(warp, number, along);
                float3 there = PointOf(warp, number, along + (along > 0.5 ? -Step : Step));
                float3 position = WarpToWorld(warp, here);
                float3 tangent = WarpDirection(warp, there - here) * (along > 0.5 ? -1.0 : 1.0);
                float3 across = cross(tangent / max(length(tangent), 1e-9), ToEye(position));
                float size = length(across);
                // Where the eye looks right along it any side will do. Left out, one corner of a triangle would stay behind.
                across = size < 1e-3 ? UNITY_MATRIX_V[0].xyz : across / size;

                float width = strand.width * warp.place.w * pow(saturate(warp.scale.x), 0.6);
                float least = 0.5 * _LeastPixels * PixelAt(TransformWorldToHClip(position));
                float shown = max(width, least);
                output.positionCS = WarpToScreen(position + across * (input.ribbon.x * shown * 2.0));
                output.side = input.ribbon.x * 2.0;
                float3 light = strand.light * (width / shown);
                output.light = lerp(Glow(warp, strand.heat), Fringe(strand.turn + 0.12) * 1.25, _Prism * 0.45) * light;
                output.split = lerp(Glow(warp, strand.heat * 0.5), Fringe(strand.turn) * 1.25, _Prism) * light;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float across = input.side;
                float middle = exp(-across * across * 3.2);
                float edge = exp(-across * across * 1.1) - middle * 0.75;
                float out_ = smoothstep(2.0, 1.4, abs(across));
                return half4((input.light * middle + input.split * max(edge, 0.0)) * out_, 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
