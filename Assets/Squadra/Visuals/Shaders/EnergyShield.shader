// An energy shield absorbing what strikes it, drawn on a smooth shield mesh (ShieldShape). The shield is unseen except
// where a shot lights it. Each impact goes through the same beats, on its own age, so several at once each keep their
// place and their time:
//
//   1. Contact: the surface dents where the shot struck and flashes white-hot in the shot's own color, with sharp
//      rays splashing out over it. The brightest thing in the effect, and the shortest: it says where.
//   2. Spread: the energy runs out from there as waves of plasma, fast at first and then slower, up to _Reach, folding
//      into each other with fine threads in them.
//   3. Cooling: the shot's color gives way to the shield's own from the outside in, as the energy is absorbed.
//   4. Fading: the plasma tears open and dies out from its far edge back toward where the shot struck, so the side
//      that was hit glows longest.
//
// How hard a shot struck decides how large all of that is, how long it takes and how bright it is (ShieldStrength):
// lengths and ages are told in those of an ordinary bolt's impact, so a grain of dust and a wide ray are the same look
// at their own size. What the numbers below describe is a bolt's impact.
//
// A shield wears down. Where its energy is spent the plasma has holes, always the same ones, growing with every hit,
// their frayed edges burning, and its blue turns to the worn color. Nearly spent, it flares by itself, its holes'
// edges sparking all round. Broken, it flashes whole, tears open along those holes from where the last shot struck and
// blows away outward.
//
// Lengths are shares of the shield's radius, so one look fits a shield of any size, and run round its surface, not
// through it, so a shot from below does not light the top of a flat shield at once. The far side shows through,
// dimmer, so an impact there is not lost; what the shield faces stays clear in the middle and the energy gathers
// toward the outline, so what is inside can be seen. Additive and unlit: the bloom gives it its glow. The impacts are
// set through a property block by EnergyShield.
Shader "Squadra/EnergyShield"
{
    Properties
    {
        [HDR] _BaseColor ("Shield color, once the energy has cooled", Color) = (0.05, 0.75, 2.8, 1)
        [HDR] _FoldColor ("Color its folds lean toward", Color) = (0.75, 0.42, 2.9, 1)
        [HDR] _WornColor ("Shield color, nearly spent", Color) = (2.7, 0.15, 0.22, 1)
        [HDR] _WornFoldColor ("Color its folds lean toward, nearly spent", Color) = (2.8, 0.5, 0.12, 1)

        [Header(Timing of a bolt in seconds)]
        _Seconds ("How long an impact shows", Range(0.2, 3)) = 1.35
        _FlashSeconds ("Contact flash", Range(0.01, 0.3)) = 0.05
        _HeatSeconds ("Cooling from the shot's color", Range(0.02, 1)) = 0.12
        _SpreadSeconds ("Energy running out", Range(0.02, 1)) = 0.16
        _FadeSeconds ("Plasma dying down", Range(0.05, 2)) = 0.6

        [Header(Size of a bolt in shares of the radius)]
        _Reach ("How far the energy spreads", Range(0.2, 3)) = 2.1
        _FlashSize ("Contact flash size", Range(0.02, 1)) = 0.17
        _RingWidth ("Width of the spreading front", Range(0.02, 0.6)) = 0.13
        _Dent ("Depth of the dent", Range(0, 0.4)) = 0.16

        [Header(Strength)]
        _PlasmaStrength ("Plasma", Range(0, 4)) = 1
        _FlashStrength ("Contact flash", Range(0, 12)) = 4
        _RimStrength ("Outline of the shield near an impact", Range(0, 3)) = 0.5
        _FarSide ("The far side showing through", Range(0, 1)) = 0.5

        [Header(Wearing down and breaking)]
        _Holes ("How much of a nearly spent shield is holes", Range(0, 1)) = 0.62
        _FrayStrength ("The holes' burning edges", Range(0, 6)) = 1.6
        _SputterStrength ("Flaring by itself", Range(0, 6)) = 1.3
        _BreakSeconds ("How long it takes to blow away", Range(0.2, 3)) = 1.1
        _BreakSwell ("How far it blows outward", Range(0, 2)) = 0.55
        _BreakStrength ("Breaking", Range(0, 6)) = 1.5

        [PerRendererData] _ImpactCount ("Impacts", Float) = 0
        [PerRendererData] _Worn ("How worn, 0 to 1", Float) = 0
        [PerRendererData] _Sputter ("Flaring by itself, 0 to 1", Float) = 0
        [PerRendererData] _Clock ("Its owner's clock", Float) = 0
        [PerRendererData] _Break ("Where it broke, and seconds since, below 0 for whole", Vector) = (0, 0, 0, -1)
        [PerRendererData] _Half ("Half its size, and its radius", Vector) = (0.5, 0.5, 0.5, 0.5)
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
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SquadraNoise.hlsl"

            // As many as EnergyShield keeps.
            #define MOST_IMPACTS 8

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _FoldColor;
                float _Seconds;
                float _FlashSeconds;
                float _HeatSeconds;
                float _SpreadSeconds;
                float _FadeSeconds;
                float _Reach;
                float _FlashSize;
                float _RingWidth;
                float _Dent;
                half _PlasmaStrength;
                half _FlashStrength;
                half _RimStrength;
                half _FarSide;
                half4 _WornColor;
                half4 _WornFoldColor;
                float _Holes;
                half _FrayStrength;
                half _SputterStrength;
                float _BreakSeconds;
                float _BreakSwell;
                half _BreakStrength;
            CBUFFER_END

            // Per renderer: where each shot struck, in the shield's space, with its age in a bolt's seconds; its color
            // with its brightness; its size beside a bolt's.
            float4 _Impacts[MOST_IMPACTS];
            float4 _ImpactHeats[MOST_IMPACTS];
            float _ImpactSizes[MOST_IMPACTS];
            float _ImpactCount;
            float4 _Half;
            float _Worn;
            float _Sputter;
            float _Clock;
            float4 _Break;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 surface : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            float Bell(float x)
            {
                return exp(-x * x);
            }

            // How far the energy has run at an age: fast at first, slowing toward its reach.
            float FrontAt(float age)
            {
                return _Reach * (1.0 - exp(-age / _SpreadSeconds));
            }

            // How far round the surface two of its points lie apart, in shares of the shield's radius: about the
            // straight way between them where it hardly bends, up to over twice that round to the far side.
            float Apart(float3 a, float3 b)
            {
                float bend = 1.0 - dot(normalize(a / (_Half.xyz * _Half.xyz)), normalize(b / (_Half.xyz * _Half.xyz)));
                return distance(a, b) / _Half.w * (1.0 + 0.35 * bend * bend);
            }

            // The color of energy at a heat from 0 to 1: the shield's own, then white, then the shot's, as hot things
            // cool, not a muddy mix of the two.
            float3 Tint(float3 own, float3 heat, float hot)
            {
                return hot > 0.5 ? lerp(1.5, heat, hot * 2.0 - 1.0) : lerp(own, 1.5, hot * 2.0);
            }

            // How long after it broke the tear reaches a place this far round from where the last shot struck.
            float TornAfter(float away)
            {
                return _Break.w - away * 0.07;
            }

            // An impact's last moments: nothing is left of it when it is forgotten.
            float Ending(float age)
            {
                return 1.0 - smoothstep(0.7, 1.0, age / _Seconds);
            }

            // Smooth noise from -1 to 1 without the blocks of value noise, for thin lines drawn where it crosses 0.
            float Gradient3(float3 p)
            {
                float3 i = floor(p);
                float3 f = p - i;
                float3 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                float n[8];
                for (int k = 0; k < 8; k++)
                {
                    float3 c = float3(k & 1, (k >> 1) & 1, (k >> 2) & 1);
                    n[k] = dot(Hash33(i + c + 71.3) * 2.0 - 1.0, f - c);
                }
                return 1.5 * lerp(lerp(lerp(n[0], n[1], u.x), lerp(n[2], n[3], u.x), u.y),
                    lerp(lerp(n[4], n[5], u.x), lerp(n[6], n[7], u.x), u.y), u.z);
            }

            // A glowing thread where a noise crosses 0: a crisp core in a soft halo, never thinner than a pixel, over
            // which the noise changes by about grain.
            float Thread(float n, float width, float grain)
            {
                float w = max(width, grain * 0.8);
                float x = abs(n) / w;
                return (exp(-x * x) + 0.28 / (1.0 + x * x * 0.35)) * saturate(width / w + 0.25);
            }

            // Waves of plasma folding into each other as they roll out from the contact, bright along their crests,
            // with a few fine threads in them. at is the place on the surface, away how far round it from the contact,
            // left how much of the reach is still ahead, front the brightness of the spreading front and pixel a
            // pixel's width, all beside a bolt's size. hue leans from the shield's color toward the folds'.
            float Plasma(float3 at, float away, float age, float front, float left, float seed, float pixel, out float hue)
            {
                float run = FrontAt(age);
                float3 p = at * 1.9 + seed;
                float3 fold = float3(Gradient3(p + age * 1.5), Gradient3(p + 19.1 - age * 1.2), Gradient3(p + 47.7 + age * 0.9));
                float3 finer = float3(Gradient3(p * 2.2 + fold * 1.4 + 3.0), Gradient3(p * 2.2 + fold * 1.4 + 29.0), Gradient3(p * 2.2 + fold * 1.4 + 61.0));
                // Crests across the way out, bent by the folds, that keep rolling on once the front has slowed.
                float crest = 0.5 + 0.5 * sin((away - run - age * 0.35) * 7.0 + fold.x * 3.2 + finer.x * 1.5);
                float body = pow(crest, 3.0);
                float edge = pow(crest, 14.0);
                float threads = Thread(Gradient3(p * 1.7 + fold * 1.1 + finer * 0.35), 0.03, pixel * 4.5);
                float gas = saturate(0.55 + 0.9 * fold.y);
                hue = saturate(0.4 + fold.z * 1.2);
                float behind = smoothstep(run + 0.05, run - 0.22, away + fold.y * 0.12);
                // It tears open as it dies out, from the thinnest gas on and from its far edge back to where the shot
                // struck, so the side that was hit glows longest.
                float worn = age * 0.7 + (1.0 - left) * age * 0.75;
                float torn = smoothstep(worn - 0.4, worn + 0.1, gas * (0.45 + 0.55 * crest));
                float glow = behind * left * exp(-age / _FadeSeconds) * torn;
                return glow * (body * gas * 1.5 + edge * 2.2 * gas + threads * 0.9 + 0.06) + front * (0.7 + body);
            }

            Varyings Vert(Attributes input)
            {
                // The surface gives where it is struck and springs back past where it was, and swells as the energy
                // passes under it. A strong shot dents it wider more than deeper, clear of what it guards.
                float push = 0.0;
                for (int i = 0; i < (int)_ImpactCount; i++)
                {
                    float age = _Impacts[i].w;
                    float away = Apart(input.positionOS, _Impacts[i].xyz) / _ImpactSizes[i];
                    float dent = -Bell(away / 0.42) * exp(-age * 9.0) * cos(age * 24.0);
                    float swell = 0.35 * Bell((away - FrontAt(age)) / 0.2) * saturate(1.0 - away / _Reach) * exp(-age * 6.0);
                    push += (dent + swell) * min(_ImpactSizes[i], 1.15);
                }

                float outward = max(push, -2.0) * _Dent;
                if (_Break.w >= 0.0)
                {
                    // It blows outward, some parts of it faster than others, so it comes apart rather than growing.
                    float torn = max(TornAfter(Apart(input.positionOS, _Break.xyz)), 0.0);
                    float loose = 0.35 + 1.3 * ValueNoise3(input.positionOS / _Half.w * 3.1 + 7.0);
                    outward += _BreakSwell * loose * (1.0 - exp(-torn * 2.6));
                }

                Varyings output;
                float3 position = input.positionOS + input.normalOS * (outward * _Half.w);
                output.positionWS = TransformObjectToWorld(position);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.surface = input.positionOS;
                return output;
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float facing = saturate(abs(dot(normalize(input.normalWS), view)));
                float limb = pow(1.0 - facing, 2.5);
                float outline = pow(1.0 - facing, 5.0);
                float pixel = length(fwidth(input.surface)) / _Half.w;

                // Worn: its colors, and where its holes are, from 0 in a hole to 1 where there is still plasma.
                float tired = smoothstep(0.15, 0.8, _Worn);
                float3 own = lerp(_BaseColor.rgb, _WornColor.rgb, tired);
                float3 folds = lerp(_FoldColor.rgb, _WornFoldColor.rgb, tired);
                float holding = 1.0;
                float frayed = 0.0;
                float cover = 1.0;
                float spent = pow(_Worn, 0.7) * _Holes;
                if (_Worn > 0.0 || _Break.w >= 0.0)
                {
                    float3 place = input.surface / _Half.w;
                    cover = saturate(0.5 + 0.55 * Gradient3(place * 2.7 + 5.3) + 0.22 * Gradient3(place * 7.1 + 31.0));
                    holding = lerp(1.0, smoothstep(spent - 0.02, spent + 0.08, cover), saturate(_Worn * 6.0));
                    frayed = Bell((cover - spent - 0.03) / 0.045) * saturate(_Worn * 2.5);
                    // Unsteady as it runs out: it stutters.
                    float stutter = ValueNoise3(float3(_Clock * 23.0, 4.7, 1.3));
                    holding *= 1.0 - 0.75 * tired * _Worn * stutter * stutter;
                }

                float3 lit = 0.0;
                for (int i = 0; i < (int)_ImpactCount; i++)
                {
                    // Everything from here on is beside a bolt's size, so an impact of any size is the same look.
                    float size = _ImpactSizes[i];
                    float3 struck = _Impacts[i].xyz;
                    float away = Apart(input.surface, struck) / size;
                    // Nothing of an impact shows past its reach, so a small one costs next to nothing.
                    if (away >= _Reach) continue;

                    float age = _Impacts[i].w;
                    float3 heat = _ImpactHeats[i].rgb;
                    float left = 1.0 - away / _Reach;
                    float3 outward = normalize(input.surface - struck + 1e-5);

                    // Contact: a hot core and rays splashing out over the surface.
                    float flash = exp(-age / _FlashSeconds);
                    float rays = pow(ValueNoise3(outward * 5.5 + i * 11.3), 4.0) * 3.0;
                    float core = Bell(away / _FlashSize) + rays * exp(-away / (_FlashSize * 1.15)) * 0.9;

                    // The front itself, a bright line running out, and the plasma behind it.
                    float ring = Bell((away - FrontAt(age)) / _RingWidth) * left * exp(-age / (_SpreadSeconds * 1.6));
                    float3 at = (struck + (input.surface - struck) / size) / _Half.w;
                    float hue;
                    float plasma = Plasma(at, away, age, ring, left, i * 7.7, pixel / size, hue) * _PlasmaStrength;

                    // The shot's color where and while the energy is fresh, the shield's once it is absorbed.
                    float hot = exp(-age / _HeatSeconds) * Bell(away / 0.7);
                    float3 tint = lerp(Tint(own, heat, hot), folds, hue * 0.4 * (1.0 - hot) * (1.0 - hot));

                    // Where the shield is spent there is no plasma, and the energy that runs there burns the edges.
                    float reached = smoothstep(FrontAt(age) + 0.05, FrontAt(age) - 0.2, away) * left * exp(-age / _FadeSeconds);
                    plasma = plasma * lerp(1.0, holding, 0.92) + frayed * reached * _FrayStrength;

                    // What faces the eye stays clear; the energy gathers where the surface turns away.
                    plasma *= 0.5 + limb;
                    float rim = outline * Bell(away / 1.2) * left * exp(-age / (_FadeSeconds * 0.55)) * _RimStrength;

                    lit += _ImpactHeats[i].w * Ending(age) * (tint * (plasma + rim)
                        + lerp(heat, 3.0, saturate(core * 0.75)) * core * flash * _FlashStrength);
                }

                // Flaring by itself: what is left glimmers toward the outline, and the holes' edges spark.
                if (_Sputter > 0.0)
                {
                    float spark = ValueNoise3(input.surface / _Half.w * 5.0 + floor(_Clock * 18.0) * 3.7);
                    lit += _Sputter * _SputterStrength * (own * holding * (0.012 + 0.4 * outline)
                        + lerp(own, folds, spark) * frayed * spark * spark * 3.2 * (0.35 + limb));
                }

                // Broken: the tear runs round from where the last shot struck, and behind it the holes grow until
                // nothing is left.
                if (_Break.w >= 0.0)
                {
                    float torn = TornAfter(Apart(input.surface, _Break.xyz));
                    float gone = lerp(spent, 1.12, smoothstep(0.0, _BreakSeconds * 0.72, torn));
                    float remains = smoothstep(gone - 0.03, gone + 0.05, cover);
                    float burning = Bell((cover - gone) / 0.05);
                    float started = step(0.0, torn);
                    float cooling = exp(-max(torn, 0.0) / (_BreakSeconds * 0.34));
                    float burst = exp(-max(torn, 0.0) / 0.035) * started;
                    // The sheet tears into threads: a filled one would hide the Dart behind a solid shell.
                    float threads = Bell(Gradient3(input.surface / _Half.w * 4.6 + 17.0) / 0.13);
                    float ending = 1.0 - smoothstep(0.75, 1.0, _Break.w / _BreakSeconds);
                    lit = lit * remains + ending * _BreakStrength * (own * remains * (0.02 + 0.45 * limb + 0.4 * threads) * cooling * started
                        + lerp(folds, 2.2, cooling * cooling * 0.45) * burning * started * (0.12 + 0.6 * cooling)
                        + lerp(own, 2.4, 0.35) * burst * (0.08 + 0.55 * limb + 0.3 * threads));
                }

                lit *= front ? 1.0 : _FarSide;
                // Where impacts pile up they grow brighter ever more slowly, so they never drown in white.
                float most = max(lit.r, max(lit.g, lit.b));
                lit /= 1.0 + most * 0.08;
                return half4(lit, 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
