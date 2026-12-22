// An energy shield absorbing the shots that strike it, drawn on a shield mesh of hexagonal cells (ShieldShape), each
// vertex knowing the middle of its cell. The shield is unseen except where a shot lights it. Each impact goes through
// the same beats, on its own age in seconds, so several at once each keep their place and their time:
//
//   1. Contact: the surface dents where the shot struck and flashes white-hot in the shot's own color, with sharp
//      rays splashing out over it. The brightest thing in the effect, and the shortest: it says where.
//   2. Spread: the energy runs out from there, fast at first and then slower, up to _Reach. Each cell lights whole as
//      the front reaches it, a little out of step with its neighbors, so the front is broken up by the cells.
//   3. Cooling: the shot's color gives way to the shield's own from the outside in, as the energy is absorbed.
//   4. Fading: cells die out one by one, sparks of current race on outward along their outlines, which go last.
//
// Lengths are shares of the shield's radius, so one look fits a shield of any size, and run round its surface, not
// through it, so a shot from below does not light the top of a flat shield at once. Cell outlines are drawn
// by how far a pixel is inside its cell, one to two pixels soft at any distance, and melt into an even glow where the
// cells get too small to see. The far side shows through, dimmer, so an impact there is not lost; what the shield
// faces stays clear in the middle and the energy gathers toward the outline, so what is inside can be seen.
// Additive and unlit: the bloom gives it its glow. The impacts are set through a property block by EnergyShield.
Shader "Squadra/EnergyShield"
{
    Properties
    {
        [HDR] _BaseColor ("Shield color, once the energy has cooled", Color) = (0.05, 0.75, 2.8, 1)

        [Header(Timing in seconds)]
        _Seconds ("How long an impact shows", Range(0.2, 3)) = 1
        _FlashSeconds ("Contact flash", Range(0.01, 0.3)) = 0.05
        _HeatSeconds ("Cooling from the shot's color", Range(0.02, 1)) = 0.12
        _SpreadSeconds ("Energy running out", Range(0.02, 1)) = 0.16
        _CellSeconds ("A cell dying out", Range(0.02, 1)) = 0.22

        [Header(Shape in shares of the radius)]
        _Reach ("How far the energy spreads", Range(0.2, 3)) = 1.6
        _FlashSize ("Contact flash size", Range(0.02, 1)) = 0.17
        _RingWidth ("Width of the spreading front", Range(0.02, 0.6)) = 0.13
        _Scatter ("How far out of step cells light", Range(0, 0.6)) = 0.16
        _Dent ("Depth of the dent", Range(0, 0.4)) = 0.16

        [Header(Strength)]
        _LineWidth ("Cell outline width, as a share of a cell", Range(0.01, 0.4)) = 0.07
        _LineStrength ("Cell outlines", Range(0, 4)) = 1.3
        _FillStrength ("Lit cells", Range(0, 2)) = 0.9
        _FlashStrength ("Contact flash", Range(0, 12)) = 4
        _CurrentStrength ("Current along the outlines", Range(0, 8)) = 3
        _RimStrength ("Outline of the shield near an impact", Range(0, 3)) = 0.5
        _FarSide ("The far side showing through", Range(0, 1)) = 0.5

        [PerRendererData] _ImpactCount ("Impacts", Float) = 0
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
                float _Seconds;
                float _FlashSeconds;
                float _HeatSeconds;
                float _SpreadSeconds;
                float _CellSeconds;
                float _Reach;
                float _FlashSize;
                float _RingWidth;
                float _Scatter;
                float _Dent;
                half _LineWidth;
                half _LineStrength;
                half _FillStrength;
                half _FlashStrength;
                half _CurrentStrength;
                half _RimStrength;
                half _FarSide;
            CBUFFER_END

            // Per renderer: where each shot struck, in the shield's space, with its age in seconds; its color with
            // its strength.
            float4 _Impacts[MOST_IMPACTS];
            float4 _ImpactHeats[MOST_IMPACTS];
            float _ImpactCount;
            float4 _Half;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 cell : TEXCOORD0;
                float2 inside : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 surface : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                nointerpolation float4 cell : TEXCOORD3;
                float inside : TEXCOORD4;
            };

            float Bell(float x)
            {
                return exp(-x * x);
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
            float3 Tint(float3 heat, float hot)
            {
                return hot > 0.5 ? lerp(1.5, heat, hot * 2.0 - 1.0) : lerp(_BaseColor.rgb, 1.5, hot * 2.0);
            }

            // How far the energy has run at an age: fast at first, slowing toward its reach.
            float FrontAt(float age)
            {
                return _Reach * (1.0 - exp(-age / _SpreadSeconds));
            }

            // When it reaches a distance; far past any impact's end beyond its reach.
            float ReachedAt(float away)
            {
                return -log(max(1.0 - away / _Reach, 1e-4)) * _SpreadSeconds;
            }

            // An impact's last moments: nothing is left of it when it is forgotten.
            float Ending(float age)
            {
                return 1.0 - smoothstep(0.7, 1.0, age / _Seconds);
            }

            Varyings Vert(Attributes input)
            {
                // The surface gives where it is struck and springs back past where it was, and swells as the energy
                // passes under it.
                float push = 0.0;
                for (int i = 0; i < (int)_ImpactCount; i++)
                {
                    float age = _Impacts[i].w;
                    float away = Apart(input.positionOS, _Impacts[i].xyz);
                    float dent = -Bell(away / 0.42) * exp(-age * 9.0) * cos(age * 24.0);
                    float swell = 0.35 * Bell((away - FrontAt(age)) / 0.2) * saturate(1.0 - away / _Reach) * exp(-age * 6.0);
                    push += (dent + swell) * _ImpactHeats[i].w;
                }

                Varyings output;
                float3 position = input.positionOS + input.normalOS * (max(push, -2.0) * _Dent * _Half.w);
                output.positionWS = TransformObjectToWorld(position);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.surface = input.positionOS;
                output.cell = input.cell;
                output.inside = input.inside.x;
                return output;
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float facing = saturate(abs(dot(normalize(input.normalWS), view)));
                float limb = pow(1.0 - facing, 2.5);

                // The cell: a crisp outline, a glow inward from it and an even body. Where a cell is only a few
                // pixels wide its outline goes over into its share of the whole.
                float soft = max(fwidth(input.inside), 1e-4);
                float outlined = 1.0 - smoothstep(_LineWidth - soft, _LineWidth + soft, input.inside);
                outlined = lerp(outlined, _LineWidth * 2.0, smoothstep(0.25, 0.7, soft));
                float pane = 0.22 + 0.78 * pow(1.0 - input.inside, 3.0);
                float chance = input.cell.w;

                float3 lit = 0.0;
                for (int i = 0; i < (int)_ImpactCount; i++)
                {
                    float age = _Impacts[i].w;
                    float3 struck = _Impacts[i].xyz;
                    float3 heat = _ImpactHeats[i].rgb;
                    float strength = _ImpactHeats[i].w * Ending(age);

                    float3 outward = normalize(input.surface - struck + 1e-5);
                    float away = Apart(input.surface, struck);
                    float cellAway = Apart(input.cell.xyz, struck) + (chance - 0.5) * _Scatter;
                    cellAway = max(cellAway, 0.0);
                    float left = saturate(1.0 - away / _Reach);
                    float cellLeft = saturate(1.0 - cellAway / _Reach);

                    // Cells light whole as the energy reaches them and die out each in its own time.
                    float since = age - ReachedAt(cellAway);
                    float seconds = _CellSeconds * (0.45 + 1.3 * frac(chance * 7.31));
                    float cell = since < 0.0 ? 0.0 : saturate(since / 0.012) * exp(-since / seconds);
                    float share = frac(chance * 3.17);
                    cell *= pow(cellLeft, 1.4) * (0.3 + 1.7 * share * share * share + 0.3 * share);

                    // The front itself, a bright line running out over the cells.
                    float ring = Bell((away - FrontAt(age)) / _RingWidth) * left * exp(-age / (_SpreadSeconds * 1.6));

                    // Outlines glow on behind the front, longest, thinning out unevenly.
                    float wear = ValueNoise3(input.surface / _Half.w * 5.0 + i * 7.7 + float3(0.0, age * 2.0, 0.0));
                    float after = step(away, FrontAt(age)) * left * left * exp(-age / (_CellSeconds * 1.7)) * smoothstep(0.15, 0.75, wear);

                    // Current: bright beads that race outward along the outlines behind the front, thinning out.
                    float bead = ValueNoise3(float3(outward.xy, outward.z + i * 3.1) * 7.0 + (away * 9.0 - age * 22.0));
                    float current = smoothstep(0.66, 0.92, bead) * step(away, FrontAt(age)) * left * exp(-age / (_CellSeconds * 1.2));

                    // Contact: a hot core and rays splashing out over the surface.
                    float flash = exp(-age / _FlashSeconds);
                    float rays = pow(ValueNoise3(outward * 5.5 + i * 11.3), 4.0) * 3.0;
                    float core = Bell(away / _FlashSize) + rays * exp(-away / (_FlashSize * 1.15)) * 0.9;

                    // The shot's color where and while the energy is fresh, the shield's once it is absorbed.
                    float3 tint = Tint(heat, exp(-age / _HeatSeconds) * Bell(away / 0.7));

                    float body = cell * (outlined * _LineStrength + pane * _FillStrength)
                        + ring * (outlined * _LineStrength * 1.4 + pane * _FillStrength + 0.06)
                        + after * outlined * _LineStrength * 0.55;
                    // What faces the eye stays clear; the energy gathers where the surface turns away.
                    body *= 0.5 + 1.0 * limb;
                    float rim = pow(1.0 - facing, 5.0) * Bell(away / 1.1) * exp(-age / (_CellSeconds * 1.5)) * _RimStrength;

                    lit += strength * (tint * (body + rim)
                        + lerp(tint, 2.0, 0.3) * current * outlined * _CurrentStrength
                        + lerp(heat, 3.0, saturate(core * 0.75)) * core * flash * _FlashStrength);
                }

                lit *= front ? 1.0 : _FarSide;
                // Where impacts pile up they grow brighter ever more slowly, so the cells never drown in white.
                float most = max(lit.r, max(lit.g, lit.b));
                lit /= 1.0 + most * 0.08;
                return half4(lit, 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
