// The points of light of a warp, each a quad turned to the camera: the star that kindles where space is pierced, flares at
// the jump and gives a last glint as the hole closes, and the dust the Dart's echo crumbles to (WarpHull.shader). They
// belong to one mesh of numbered quads (WarpMeshes.cs): the star is number 0.
Shader "Squadra/WarpSparks"
{
    Properties
    {
        _Star ("Brightness of the star", Range(0, 40)) = 5
        _StarSize ("Its size at the jump, in Dart lengths", Range(0.1, 6)) = 1.05
        _StarMost ("The farthest it reaches on the screen, in shares of its height", Range(0.1, 2)) = 0.62
        _Dust ("Brightness of the dust", Range(0, 20)) = 3.5
        _DustSize ("Size of a grain, in Dart lengths", Range(0.001, 0.05)) = 0.0042
        _DustSeconds ("Seconds a grain lasts, at most", Range(0.2, 4)) = 1.9
        _LeastPixels ("The smallest a grain gets, in pixels at 1080p", Range(0.5, 4)) = 1.2
        _Prism ("How far light is split into colors", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+13" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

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
                float _Star;
                float _StarSize;
                float _StarMost;
                float _Dust;
                float _DustSize;
                float _DustSeconds;
                float _LeastPixels;
                float _Prism;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 corner : TEXCOORD0; // the corner, -1 or 1 each way, and the quad's number
                uint instance : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                float3 light : TEXCOORD1;
                nointerpolation float2 kind : TEXCOORD2; // 1 for the star; how much of a halo it has
            };

            // The star: how large it is, how bright, and how much of a halo it has: in the hush it is one hard point.
            float3 Star(WarpRecord warp)
            {
                float since = Since(warp);
                float gather = warp.state.x;
                float hush = warp.state.y;
                if (since < 0.0)
                {
                    float flutter = 0.8 + 0.4 * ValueNoise2(float2(since * 17.0, Seed(warp) * 40.0));
                    return float3(lerp(0.14 + 0.36 * gather, 0.34, hush), lerp((0.10 * gather + 0.42 * gather * gather * gather) * flutter, 0.26, hush), 1.0 - hush);
                }

                float flare = exp(-since / 0.055) + 0.05 * exp(-since / 0.25);
                float last = Bell((since - 0.86) / 0.055);
                return float3(max(_StarSize * (0.30 + 0.70 * exp(-since / 0.09)), 0.35) * (since > 0.7 ? 0.35 : 1.0), flare + 0.18 * last, 1.0);
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                WarpRecord warp = WarpOf(input.instance);
                float number = input.corner.z;
                float since = Since(warp);
                output.positionCS = Nowhere();
                output.corner = input.corner.xy;

                float3 local;
                float size;
                float3 light;
                float least = 0.0;
                if (number < 0.5)
                {
                    float3 star = Star(warp);
                    if (star.y < 0.002) return output;
                    local = float3(Focus(warp), 0.0, 0.0);
                    size = star.x;
                    light = Glow(warp, 0.72) * (star.y * _Star * warp.shares.w);
                    output.kind = float2(1.0, star.z);
                }
                else
                {
                    if (warp.shares.z <= 0.0) return output;

                    // A grain comes off the echo where the echo is crumbling, the tail first, and drifts after the Dart.
                    float2 one = Hash22(float2(number * 1.71 + 0.3, Seed(warp) * 17.0 + 2.1));
                    float2 two = Hash22(float2(number * 2.93 + 4.7, Seed(warp) * 11.0 + 8.3));
                    float2 three = Hash22(float2(number * 0.77 + 9.1, Seed(warp) * 29.0 + 0.4));
                    float x = 0.5 - pow(one.x, 0.6);
                    float half_ = 0.31 * saturate((0.5 - x) * 1.05);
                    float edge = one.y * 2.0 - 1.0;
                    // Most of them along the wings' edges.
                    float y = half_ * sign(edge) * pow(abs(edge), 0.6);
                    // As the echo: _EchoHolds and _EchoSeconds of WarpEcho.mat.
                    float freed = 0.34 + 0.85 * (0.62 * (x + 0.5) + 0.36 * two.x);
                    float age = since - freed;
                    float lasts = _DustSeconds * lerp(0.35, 1.0, two.y * two.y);
                    if (Arrives(warp)) age = since - 0.02 - 0.3 * two.x;
                    if (age <= 0.0 || age >= lasts) return output;

                    float left = 1.0 - age / lasts;
                    float3 drift = float3(0.10 + 0.55 * three.x * three.x, (three.y - 0.5) * 0.34 + y * 0.25, (two.x - 0.5) * 0.30);
                    float slow = (1.0 - exp(-age * 1.4)) / 1.4;
                    float3 swirl = float3(0.0, sin(age * 2.3 + three.x * Tau), cos(age * 1.9 + three.y * Tau)) * 0.045 * age;
                    // Where a Dart arrives the dust it dragged along flies on past its nose.
                    if (Arrives(warp)) drift = float3(0.5 + 2.6 * three.x * three.x, drift.yz * 2.4);
                    local = float3(x, y, (two.x - 0.5) * 0.05 * saturate((0.4 - x) * 2.0)) + drift * slow + swirl;
                    // Three sizes: mostly fine, some coarse, a few embers.
                    size = _DustSize * (two.y < 0.72 ? 0.7 : two.y < 0.94 ? 1.25 : 2.3);
                    float glint = 0.35 + 1.6 * pow(0.5 + 0.5 * sin(age * lerp(5.0, 13.0, two.x) + number), 5.0);
                    float3 color = lerp(Glow(warp, 0.35 + 0.65 * left), Fringe(one.x * 2.0 + age * 0.3) * 1.2, _Prism);
                    light = color * (_Dust * glint * left * left * smoothstep(0.0, 0.06, age));
                    least = _LeastPixels;
                    output.kind = 0.0;
                }

                float3 position = WarpToWorld(warp, local);
                float world = size * warp.place.w;
                float pixel = PixelAt(TransformWorldToHClip(position));
                float shown = max(world, least * pixel);
                light *= (world / shown) * (world / shown);
                // A star close to the camera would else blind it.
                if (number < 0.5) shown = min(shown, _StarMost * 1080.0 * pixel);
                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                if (number < 0.5)
                {
                    // It is drawn out along the way the Dart flies, not along the screen as a lens would.
                    float2 way = float2(dot(warp.ahead.xyz, right), dot(warp.ahead.xyz, up));
                    way = length(way) > 0.05 ? normalize(way) : float2(1.0, 0.0);
                    float3 level = right * way.x + up * way.y;
                    up = up * way.x - right * way.y;
                    right = level;
                }

                output.positionCS = WarpToScreen(position + (right * input.corner.x + up * input.corner.y) * shown);
                output.light = light * warp.state.w;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 at = input.corner;
                float off = length(at);
                float out_ = smoothstep(1.0, 0.3, off);
                if (input.kind.x < 0.5) return half4(input.light * exp(-off * off * 5.0) * out_, 0.0);

                // A hard point, longer than wide, a soft halo and one fine streak along its way.
                float round = length(at * float2(0.42, 1.0));
                float point_ = 0.0013 / (round * round + 0.0011) * exp(-round * 3.5);
                float halo = 0.035 * exp(-round * 9.0) * input.kind.y;
                float streak = exp(-abs(at.y) * 210.0) * exp(-abs(at.x) * 4.2) * 0.6;
                float3 color = input.light * (point_ + streak * input.kind.y);
                color += input.light * halo * float3(0.42, 0.68, 1.25);
                return half4(color * out_, 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
