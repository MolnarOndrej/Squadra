// A Dart's main engine flame: a volume of glowing gas, marched through along each pixel's ray, so it looks right from
// the side, from above and straight down its length, where a flat or cone-shaped flame shows what it is made of.
// It leaves the throat as a white-hot core, cools to the owner's color and tears into strands that stream back,
// with soft standing shock diamonds along its axis while it burns hard, and thins out into wisps at its tail. An
// ignition fills the bell with a flash and sends a bright wave down it.
//
// What is added up along a ray is heat, not color: the color comes from the sum, a deep shade of the owner's where the
// gas is thin, the owner's own where it is thicker and white only where it is hottest. Colors added up freely would
// burn out to plain white, or to one flat tone, and hide the strands. _Ceiling holds how bright it gets.
//
// Its mesh (EngineFlame.cs) only marks out the volume: rings along the flame, x from 0 at the throat to 1 at the tail
// and y, z round it, placed here to hug the inside of the bell and then the flame's own spread. Its far side is
// drawn, so the flame shows with the camera inside it too, and as it never leaves the bell the hull hides the right
// part of it without a depth texture. Its flat end over the throat shows the injectors glowing there.
// Lengths are in Dart lengths, in the flame's own space: +X the way it streams.
//
// _Intensity, _Length, _Width, _Power, _Flicker, _EdgeColor (linear), _Bend and _Wave are set per renderer.
// It runs on the shader's time unless the model's owner has taken its clock (_OwnClock), as DartPlume does.
Shader "Squadra/DartFlame"
{
    Properties
    {
        _HotColor ("Hot core color", Color) = (0.86, 0.95, 1, 1)
        _ThroatRadius ("Radius at the throat", Range(0.005, 0.04)) = 0.016
        _Spread ("How much it widens along its length", Range(0, 0.2)) = 0.04
        _CoreReach ("How far the white core reaches, as a share of the length", Range(0.02, 1)) = 0.14
        _CoreGlow ("Core heat", Range(0, 10)) = 1.8
        _BodyGlow ("Body heat", Range(0, 10)) = 0.42
        _Strands ("How far it is torn into strands", Range(0, 1)) = 1
        _Parting ("How far thin gas is dimmed, which parts the strands", Range(0, 4)) = 0.6
        _StrandScale ("How many strands round it", Range(0.5, 6)) = 3
        _StrandLength ("Strand noise along it, per Dart length", Range(0.5, 20)) = 4
        _StreamSpeed ("How fast the strands stream back, in Dart lengths a second", Range(0, 12)) = 3.6
        _Diamonds ("Shock diamond heat", Range(0, 10)) = 1.6
        _DiamondSpacing ("Shock diamond spacing", Range(0.03, 0.4)) = 0.13
        _Flash ("Heat of the flash that fills the bell at ignition", Range(0, 4)) = 0.9
        _WhiteFrom ("The heat it starts to turn white from", Range(0, 10)) = 2
        _WhiteAt ("The heat it is white at", Range(0.1, 20)) = 9
        _Cover ("How much it hides what is behind it", Range(0, 1)) = 0.5
        _Ceiling ("The brightest it gets", Range(0.5, 12)) = 3
        [PerRendererData] _EdgeColor ("Owner's color (linear)", Vector) = (0.05, 0.4, 1, 1)
        [PerRendererData] _Intensity ("Brightness", Float) = 0
        [PerRendererData] _Length ("Length", Float) = 1
        [PerRendererData] _Width ("Width", Float) = 1
        [PerRendererData] _Power ("How hard it burns, from 0 to 1", Range(0, 1)) = 0
        [PerRendererData] _Flicker ("Flicker", Range(0, 1)) = 0
        [PerRendererData] _Bend ("Sideways drift per length, y and z", Vector) = (0, 0, 0, 0)
        [PerRendererData] _Wave ("Ignition wave: how far down (x), how strong (y)", Vector) = (0, 0, 0, 0)
        [PerRendererData] _Seed ("Seed", Float) = 0
        [PerRendererData] _OwnClock ("On the owner's clock", Float) = 0
        [PerRendererData] _Clock ("The owner's clock, in seconds", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HotColor;
                float _ThroatRadius;
                float _Spread;
                float _CoreReach;
                float _CoreGlow;
                float _BodyGlow;
                float _Strands;
                float _Parting;
                float _StrandScale;
                float _StrandLength;
                float _StreamSpeed;
                float _Diamonds;
                float _DiamondSpacing;
                float _Flash;
                float _WhiteFrom;
                float _WhiteAt;
                float _Cover;
                float _Ceiling;
            CBUFFER_END

            // Per renderer.
            float4 _EdgeColor;
            float _Intensity;
            float _Length;
            float _Width;
            float _Power;
            float _Flicker;
            float4 _Bend;
            float4 _Wave;
            float _Seed;
            float _OwnClock;
            float _Clock;

            // The bell as Art/Darts/build_dart.py turns it, from the throat to its rim: how long, and how wide inside.
            static const float BellLength = 0.0685;
            static const float BellThroat = 0.0300;
            static const float BellFlare = 0.40;

            static const int FewestSteps = 32;
            static const int MostSteps = 64;
            static const float StepLength = 0.006;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                // Read where the triangle covers the pixel: with MSAA the pixel's middle can lie outside a triangle seen
                // edge-on, which reads a point far outside the flame, and one such pixel floods the screen with bloom.
                centroid float3 positionOS : TEXCOORD0;
            };

            // How fast the volume widens behind the bell: enough for the flame.
            float EnvelopeSlope()
            {
                return _Spread * _Width * 1.9 + 0.01;
            }

            // The volume's radius at a distance down it: inside the bell its wall, then wide enough for the flame.
            float Envelope(float along)
            {
                float inside = BellThroat + BellFlare * min(along, BellLength);
                return inside + max(along - BellLength, 0.0) * EnvelopeSlope();
            }

            float FlameRadius(float along)
            {
                float wave = _Wave.y * exp(-pow((along - _Wave.x) / 0.07, 2.0));
                return (_ThroatRadius + _Spread * along) * _Width * (1.0 + 0.35 * wave);
            }

            // The gas keeps little of the Dart's motion, so the flame leans away from it, more the further down.
            float2 Drift(float along)
            {
                return _Bend.xy * max(along - BellLength, 0.0);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float along = _Length * input.positionOS.x;
                float3 position = float3(along, input.positionOS.yz * Envelope(along) + Drift(along));
                output.positionOS = position;
                output.positionCS = TransformObjectToHClip(position);
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + float3(0.71, 0.113, 0.419));
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 p)
            {
                float3 cell = floor(p);
                float3 f = p - cell;
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(Hash(cell), Hash(cell + float3(1, 0, 0)), f.x),
                        lerp(Hash(cell + float3(0, 1, 0)), Hash(cell + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash(cell + float3(0, 0, 1)), Hash(cell + float3(1, 0, 1)), f.x),
                        lerp(Hash(cell + float3(0, 1, 1)), Hash(cell + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            // Bright along the lines where the noise crosses its middle: threads rather than blobs.
            float Ridge(float noise)
            {
                float ridge = 1.0 - abs(noise * 2.0 - 1.0);
                ridge *= ridge;
                return ridge * ridge;
            }

            // How hot the gas at a point glows, in steps of the flame's radius along the ray.
            float Heat(float3 p, float time)
            {
                float along = p.x;
                float share = saturate(along / _Length);
                float radius = FlameRadius(along);
                float2 across = (p.yz - Drift(along)) / radius;
                float off = dot(across, across);

                // The strands: noise drawn out along the flame, turning slowly round it and swaying as it streams. Away
                // from the axis it changes only round the flame, not in and out, so a strand is a sheet the eye looks
                // along: strands that differed through the depth too would even out and never show.
                float turn = along * 2.4 + _Seed * 6.0;
                float2 turned = float2(across.x * cos(turn) - across.y * sin(turn), across.x * sin(turn) + across.y * cos(turn));
                turned *= rsqrt(off + 0.2);
                float stream = along * _StrandLength - time * _StreamSpeed * _StrandLength + _Seed * 31.0;
                float sway = Noise(float3(stream * 0.6, turned * 0.9 + 7.3)) - 0.5;
                float wide = Noise(float3(stream, turned * _StrandScale + sway * 1.6));
                float fine = Noise(float3(stream * 1.7 + 11.0, turned * _StrandScale * 2.3 - sway * 2.4));
                float strands = Ridge(wide) * 2.4 + Ridge(fine) * 1.3;
                float torn = lerp(1.0, 0.12 + strands, _Strands * smoothstep(0.02, 0.2, along));

                // Its tail wears away unevenly, the thin gas between the strands first.
                float tail = smoothstep(0.0, 0.55, 1.0 - share - (1.0 - wide) * 0.45 * share);
                float body = exp(-off * 1.4) * torn * tail * (1.0 - 0.45 * share);

                float core = exp(-off * 5.0) * exp(-along / max(_CoreReach * _Length, 0.01));

                // Where the flow squeezes back together it burns hotter: evenly spaced, fading down the flame.
                float beat = along / (_DiamondSpacing * _Width);
                float knot = pow(saturate(0.5 + 0.5 * cos(6.2831853 * beat)), 4.0) * smoothstep(0.5, 0.9, beat);
                float diamonds = knot * exp(-off * 6.0) * exp(-3.5 * share) * tail * _Power * _Power;

                float wave = _Wave.y * exp(-pow((along - _Wave.x) / 0.07, 2.0)) * exp(-off * 1.8) * tail;
                float flash = _Wave.y * exp(-along * along / 0.006) * exp(-dot(p.yz, p.yz) / 0.0016);
                return body * _BodyGlow + core * _CoreGlow + diamonds * _Diamonds + wave * 2.0 + flash * _Flash;
            }

            // The injectors at the bottom of the throat: a white-hot middle in a ring of glowing slots.
            float Injectors(float2 across, float time)
            {
                float off = length(across) / BellThroat;
                float slots = 0.5 + 0.5 * cos(atan2(across.y, across.x) * 18.0);
                float flutter = 0.75 + 0.5 * Noise(float3(across * 90.0, time * 14.0));
                float ring = smoothstep(0.42, 0.52, off) * smoothstep(0.88, 0.76, off);
                return (exp(-off * off * 7.0) * 3.2 + ring * smoothstep(0.35, 0.75, slots) * 0.55
                    + exp(-off * off * 1.6) * 0.3) * flutter;
            }

            // From a point on the volume's far side, how far toward the eye the ray stays in it: the bell taken as if
            // the cone behind it ran on into it, so a little further than it is.
            float Reach(float3 from, float3 toEye)
            {
                float slope = EnvelopeSlope() + length(_Bend.xy);
                float radius = Envelope(BellLength) + slope * (from.x - BellLength);
                float a = dot(toEye.yz, toEye.yz) - slope * slope * toEye.x * toEye.x;
                float b = dot(from.yz, toEye.yz) - slope * radius * toEye.x;
                float c = min(dot(from.yz, from.yz) - radius * radius, 0.0);
                float under = b * b - a * c;
                float reach = 100.0;
                if (under >= 0.0 && b >= 0.0) reach = -c / max(b + sqrt(under), 1e-6);
                else if (under >= 0.0 && a > 1e-6) reach = (sqrt(under) - b) / a;

                float forward = abs(toEye.x) < 1e-5 ? 1e-5 : toEye.x;
                reach = min(reach, ((forward > 0.0 ? _Length : 0.0) - from.x) / forward);
                if (unity_OrthoParams.w < 0.5)
                    reach = min(reach, distance(TransformWorldToObject(GetCameraPositionWS()), from));
                return max(reach, 0.0);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 last = input.positionOS;
                float3 toEye = TransformWorldToObjectDir(GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(last)));
                float time = _OwnClock > 0.5 ? _Clock : _Time.y;

                float reach = Reach(last, toEye);
                int steps = clamp((int)(reach / StepLength), FewestSteps, MostSteps);
                float stride = reach / steps;
                // Each pixel starts a little further along than its neighbour, which hides the steps' edges.
                float start = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715))));
                float heat = 0.0;
                [loop] for (int i = 0; i < steps; i++)
                {
                    float3 p = last + toEye * ((i + start) * stride);
                    heat += Heat(p, time) * (stride / FlameRadius(p.x));
                }

                // Seen down its length, the ray runs through much more of it: held back, or it would only be white.
                heat *= lerp(1.0, length(toEye.yz), 0.88);
                heat *= heat / (heat + _Parting + 1e-4);
                if (last.x < 0.0004) heat += Injectors(last.yz, time);

                float t = time * 30.0 + _Seed * 17.0;
                float flicker = 1.0 + _Flicker * (0.10 * sin(t * 0.41 + _Seed) + 0.07 * sin(t * 0.97) + 0.05 * sin(t * 2.3));
                heat *= _Intensity * flicker;

                float3 owner = _EdgeColor.rgb;
                float3 deep = owner * owner / max(max(owner.r, owner.g), max(owner.b, 1e-3));
                float3 color = lerp(deep, owner, smoothstep(0.0, 1.0, heat));
                color = lerp(color, _HotColor.rgb, smoothstep(_WhiteFrom, _WhiteAt, heat));
                float bright = _Ceiling * (1.0 - exp(-heat / _Ceiling));
                return half4(color * bright, _Cover * (1.0 - exp(-heat)));
            }
            ENDHLSL
        }
    }
}
