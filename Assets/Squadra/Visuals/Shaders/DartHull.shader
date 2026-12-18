// A Dart's close-up hull and parts, lit by the scene's lights: URP's Lit reading the Dart look's baked maps,
// with the owner's paint applied where the base map's alpha marks it.
// - _BaseMap: base color (rgb), white where painted. The paint mask (a).
// - _MetallicGlossMap and _OcclusionMap: one mask, metallic (r), occlusion (g), light edges (b) and smoothness (a).
// - _PanelLines (Art/Darts/panel_lines.py): how far the hull's top, seen from above, lies from the nearest panel
//   line (r) and from the nearest screw head's centre (g). The lines and the screw heads are drawn from it here
//   rather than baked into the maps, where a line could be no finer than two of their texels and read as a painted
//   stripe close up, and a screw head blurred into a soft dot (see HullDetail below). Only the hull's own renderer
//   is given _HullDetail (DartCloseUp), since the texture is in its space.
// There is no normal map: the edges are bevelled in the mesh itself, with its normals hardened beside them, so they
// stay crisp close up, where a bevel baked into a normal map blurred; and the lines and screw heads tip the normal
// here.
// _PaintColor is set per renderer, so the one shared material serves every owner and is never changed.
// The paint takes a clear coat, a glossy layer over its satin color as on a painted car; the unpainted metal and
// structure can be made lighter or darker and smoother or rougher as a whole, to match a concept without baking
// the maps again.
// _GrainMap (made by Art/Darts/make_grain.py) gives every surface a fine grain and a slight unevenness in tone and
// gloss, projected from the model's axes; without it each surface has one even gloss and tone and reads as plastic.
// The bare metal is rubbed with fine bright scratches drawn here (SampleScratches), hashed over each part's surface
// rather than baked, where a hairline scratch would blur into a smudge close up.
// _FinishMap (Art/Darts/dart_finish.py) is a working drone's finish: wear (r) taking the paint, the stencils and the
// clear coat down to bare metal along exposed edges and rubbing the bare metal's edges bright, grime (g), the light
// stencils (b) and the hazard chevrons' yellow (a). Their colors are set here, so they are tuned without baking;
// the stencils turn dark on a light owner's paint, so they read in every player's color.
// _EngineHeat, set each frame on the engine's own renderer by DartCloseUp, lights the engine bell from inside.
Shader "Squadra/DartHull"
{
    Properties
    {
        [MainTexture][NoScaleOffset] _BaseMap ("Base color (rgb), paint (a)", 2D) = "white" {}
        [NoScaleOffset] _MetallicGlossMap ("Mask: metallic (r), occlusion (g), light edges (b), smoothness (a)", 2D) = "white" {}
        [NoScaleOffset] _OcclusionMap ("Occlusion (g of the same mask)", 2D) = "white" {}
        [NoScaleOffset] _PanelLines ("Panel lines (r) and screw heads (g): distance to the nearest, seen from above", 2D) = "white" {}
        _PanelGap ("Panel lines: the gap's width", Range(0, 0.003)) = 0.0012
        _PanelGapShade ("Panel lines: the gap's brightness", Range(0, 1)) = 0.25
        _PanelBevel ("Panel lines: each plate's bevelled edge, its width", Range(0, 0.003)) = 0.001
        _PanelBevelSlope ("Panel lines: the bevel's slope", Range(0, 3)) = 0.5
        _PanelLinePixels ("Panel lines and screw heads: the narrowest one is drawn, in pixels", Range(0, 3)) = 1.25
        _PanelLineFade ("Panel lines: how much one drawn wider than it is fades (1 by its share, 0 not at all)", Range(0, 1)) = 0.5
        _ScrewSize ("Screw heads: diameter", Range(0, 0.008)) = 0.0044
        _ScrewColor ("Screw heads: steel", Color) = (0.62, 0.63, 0.65, 1)
        _ScrewMetallic ("Screw heads: metallic", Range(0, 1)) = 0.7
        _ScrewSmoothness ("Screw heads: smoothness", Range(0, 1)) = 0.55
        _ScrewDome ("Screw heads: the dome's slope at its rim", Range(0, 3)) = 0.9
        _ScrewSocket ("Screw heads: the socket's share of the head", Range(0, 1)) = 0.4
        _ScrewRing ("Screw heads: the dark ring each sits in, its width", Range(0, 0.002)) = 0.0004
        _ScrewShade ("Screw heads: the socket's and the ring's brightness", Range(0, 1)) = 0.08
        _ScratchStrength ("Scratches on the bare metal", Range(0, 1)) = 1
        _ScratchCell ("Scratches: the cell each few are hashed in", Range(0.002, 0.05)) = 0.007
        _ScratchDensity ("Scratches: the share of the cells' slots that hold one", Range(0, 1)) = 0.7
        _ScratchLength ("Scratches: the longest", Range(0, 0.05)) = 0.022
        _ScratchWidth ("Scratches: width", Range(0, 0.001)) = 0.00015
        _ScratchFade ("Scratches: how much one narrower than a pixel fades (1 by its share)", Range(0, 1)) = 0.5
        _ScratchPatches ("Scratches: how much more in some patches than others", Range(0, 1)) = 0.7
        _ScratchColor ("Scratches: the rubbed steel", Color) = (0.8, 0.8, 0.82, 1)
        _ScratchSmoothness ("Scratches: smoothness", Range(0, 1)) = 0.75
        _EdgePolish ("Light edges: the bare metal polished smoother by", Range(0, 1)) = 0.25
        [PerRendererData] _HullDetail ("Panel lines and screw heads on (the hull alone, set per renderer)", Float) = 0
        [PerRendererData] _PaintColor ("Paint (the owner's color)", Color) = (0.102, 0.361, 1, 1)
        _Smoothness ("Paint smoothness scale", Range(0, 1)) = 0.7
        _PaintDepth ("Paint brightness (weathered)", Range(0, 1.5)) = 1
        _PaintGrey ("Paint greyed (weathered)", Range(0, 1)) = 0
        _PaintGreyTint ("The grey it fades toward, at the paint's lightness", Color) = (1, 1, 1, 1)
        _PaintFade ("Lighter paint greyer, darker deeper, by", Range(0, 5)) = 0
        [PerRendererData] _EngineHeat ("Engine heat (the engine's own, set each frame)", Float) = 0
        _BellGlow ("Engine bell glow", Range(0, 8)) = 1.5
        _BellRimColor ("Engine bell toward the rim (bronze)", Color) = (0.9, 0.45, 0.18, 1)
        _BellMidColor ("Engine bell midway (purple)", Color) = (0.5, 0.25, 0.75, 1)
        _BellThroatColor ("Engine bell at the throat (blue)", Color) = (0.35, 0.5, 1, 1)
        _BellRim ("Engine bell rim, along the engine's X", Float) = -0.0845
        _BellThroat ("Engine bell throat, along the engine's X", Float) = -0.015
        _BellRimRadius ("Engine bell's inner radius at the rim", Float) = 0.062
        _BellThroatRadius ("Engine bell's inner radius at the throat", Float) = 0.032
        _OcclusionStrength ("Occlusion strength", Range(0, 1)) = 1
        _ClearCoatMask ("Paint clear coat", Range(0, 1)) = 1
        _ClearCoatSmoothness ("Paint clear coat smoothness", Range(0, 1)) = 0.7
        _StructureBrightness ("Unpainted brightness", Range(0, 3)) = 0.45
        _StructureSmoothness ("Unpainted smoothness scale", Range(0, 2)) = 0.7
        _StructureMetallic ("Unpainted metallic scale", Range(0, 1)) = 1
        _OcclusionColor ("Occlusion in the color", Range(0, 1)) = 1
        _OcclusionGloss ("Occlusion in the gloss", Range(0, 1)) = 0.5
        _EdgeLight ("Light edges: unpainted", Range(0, 3)) = 1.2
        _EdgePaintLight ("Light edges: paint", Range(0, 3)) = 0.4
        [NoScaleOffset] _GrainMap ("Grain: normal (rg), speckle (b), mottling (a)", 2D) = "grey" {}
        _GrainScale ("Grain tiles per model unit", Float) = 12
        _GrainNormal ("Unpainted grain depth", Range(0, 2)) = 0.08
        _GrainPaintNormal ("Paint grain depth", Range(0, 2)) = 0.03
        _GrainTone ("Speckle: unpainted tone change", Range(0, 1)) = 0.15
        _GrainSmoothness ("Speckle: smoothness change", Range(0, 1)) = 0.12
        _MottleScale ("Mottling tiles per model unit", Float) = 1.3
        _MottleTone ("Mottling: tone change", Range(0, 1)) = 0.06
        _MottleSmoothness ("Mottling: smoothness change", Range(0, 1)) = 0.1
        _PaintUnevenness ("Speckle and mottling under the paint", Range(0, 1)) = 0.35
        [NoScaleOffset] _FinishMap ("Finish: wear (r), grime (g), stencils (b), hazard yellow (a)", 2D) = "black" {}
        _WearStrength ("Wear", Range(0, 1)) = 1
        _WearOnMetal ("Wear on the bare metal", Range(0, 1)) = 0.5
        _WearColor ("Bare metal under the paint", Color) = (0.75, 0.76, 0.78, 1)
        _WearSmoothness ("Bare metal smoothness", Range(0, 1)) = 0.55
        _GrimeStrength ("Grime", Range(0, 1)) = 0.7
        _GrimeColor ("Grime color", Color) = (0.12, 0.11, 0.10, 1)
        _GrimeGloss ("Grime dulls the gloss by", Range(0, 1)) = 0.6
        _StencilLight ("Stencils on a dark paint", Color) = (0.85, 0.84, 0.80, 1)
        _StencilDark ("Stencils on a light paint", Color) = (0.10, 0.10, 0.11, 1)
        _StencilSwitch ("Paint lightness from which the stencils are dark", Range(0, 1)) = 0.35
        _HazardColor ("Hazard yellow", Color) = (0.95, 0.70, 0.10, 1)

        // The rest of what URP's Lit reads, at Lit's own defaults.
        [HideInInspector][MainColor] _BaseColor ("Base color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _Metallic ("Metallic", Range(0, 1)) = 0
        [HideInInspector] _SpecColor ("Specular", Color) = (0.2, 0.2, 0.2, 1)
        [HideInInspector] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        [HideInInspector] _Parallax ("Parallax", Range(0.005, 0.08)) = 0.005
        [HideInInspector] _DetailAlbedoMapScale ("Detail albedo scale", Range(0, 2)) = 1
        [HideInInspector] _DetailNormalMapScale ("Detail normal scale", Range(0, 2)) = 1
        [HideInInspector] _Blend ("Blend", Float) = 0
        [HideInInspector] _Surface ("Surface", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
        // Always on: every Dart look has its maps.
        #define _METALLICSPECGLOSSMAP 1
        #define _OCCLUSIONMAP 1
        // The paint's clear coat; its strength is masked by the paint, so bare areas have none.
        #define _CLEARCOAT 1
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex LitPassVertex
            #pragma fragment DartHullFragment

            // As URP's Lit takes the pipeline's lights, shadows and fog.
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            // Per renderer, so outside the material's constant buffer.
            half4 _PaintColor;
            // Outside it too, since URP's Lit owns that buffer; the per-renderer paint already keeps this
            // material out of the SRP batcher.
            half _StructureBrightness;
            half _StructureSmoothness;
            half _StructureMetallic;
            half _PaintDepth;
            half _PaintGrey;
            half4 _PaintGreyTint;
            half _PaintFade;
            float _EngineHeat;
            half _BellGlow;
            half4 _BellRimColor;
            half4 _BellMidColor;
            half4 _BellThroatColor;
            float _BellRim;
            float _BellThroat;
            float _BellRimRadius;
            float _BellThroatRadius;
            half _OcclusionColor;
            half _OcclusionGloss;
            half _EdgeLight;
            half _EdgePaintLight;
            TEXTURE2D(_GrainMap);
            SAMPLER(sampler_GrainMap);
            half _GrainScale;
            half _GrainNormal;
            half _GrainPaintNormal;
            half _GrainTone;
            half _GrainSmoothness;
            half _MottleScale;
            half _MottleTone;
            half _MottleSmoothness;
            half _PaintUnevenness;
            TEXTURE2D(_FinishMap);
            SAMPLER(sampler_FinishMap);
            half _WearStrength;
            half _WearOnMetal;
            half4 _WearColor;
            half _WearSmoothness;
            half _GrimeStrength;
            half4 _GrimeColor;
            half _GrimeGloss;
            half4 _StencilLight;
            half4 _StencilDark;
            half _StencilSwitch;
            half4 _HazardColor;
            TEXTURE2D(_PanelLines);
            SAMPLER(sampler_PanelLines);
            float4 _PanelLines_TexelSize;
            float _PanelGap;
            half _PanelGapShade;
            float _PanelBevel;
            half _PanelBevelSlope;
            float _PanelLinePixels;
            float _PanelLineFade;
            float _ScrewSize;
            half4 _ScrewColor;
            half _ScrewMetallic;
            half _ScrewSmoothness;
            half _ScrewDome;
            half _ScrewSocket;
            float _ScrewRing;
            half _ScrewShade;
            half _HullDetail;
            half _ScratchStrength;
            float _ScratchCell;
            half _ScratchDensity;
            float _ScratchLength;
            float _ScratchWidth;
            half _ScratchFade;
            half _ScratchPatches;
            half4 _ScratchColor;
            half _ScratchSmoothness;
            half _EdgePolish;

            // The grain map projected along the model's three axes and blended by how the surface faces them, so it
            // needs no UVs, keeps one size over the whole hull and moves with the model.
            struct Grain
            {
                float3 normalOS;    // the surface's normal with the grain on it, in object space
                half speckle;       // -0.5..0.5
                half mottle;        // -0.5..0.5
            };

            Grain SampleGrain(float3 positionOS, float3 normalOS, half depth)
            {
                float3 weights = pow(abs(normalOS), 4.0);
                weights /= dot(weights, float3(1.0, 1.0, 1.0));
                float2 uvX = positionOS.zy, uvY = positionOS.xz, uvZ = positionOS.xy;

                half4 x = SAMPLE_TEXTURE2D(_GrainMap, sampler_GrainMap, uvX * _GrainScale);
                half4 y = SAMPLE_TEXTURE2D(_GrainMap, sampler_GrainMap, uvY * _GrainScale);
                half4 z = SAMPLE_TEXTURE2D(_GrainMap, sampler_GrainMap, uvZ * _GrainScale);
                // Whiteout blend (Golus 2017): each projection's slope added to the surface's own normal.
                half2 slopeX = (x.rg * 2.0 - 1.0) * depth, slopeY = (y.rg * 2.0 - 1.0) * depth;
                half2 slopeZ = (z.rg * 2.0 - 1.0) * depth;
                float3 alongX = float3(slopeX + normalOS.zy, normalOS.x);
                float3 alongY = float3(slopeY + normalOS.xz, normalOS.y);
                float3 alongZ = float3(slopeZ + normalOS.xy, normalOS.z);

                Grain grain;
                grain.normalOS = normalize(alongX.zyx * weights.x + alongY.xzy * weights.y + alongZ.xyz * weights.z);
                grain.speckle = dot(half3(x.b, y.b, z.b), half3(weights)) - 0.5;
                half mx = SAMPLE_TEXTURE2D(_GrainMap, sampler_GrainMap, uvX * _MottleScale).a;
                half my = SAMPLE_TEXTURE2D(_GrainMap, sampler_GrainMap, uvY * _MottleScale).a;
                half mz = SAMPLE_TEXTURE2D(_GrainMap, sampler_GrainMap, uvZ * _MottleScale).a;
                grain.mottle = dot(half3(mx, my, mz), half3(weights)) - 0.5;
                return grain;
            }

            // The scratches: fine lines rubbed bright into the bare metal every which way, as the finish concepts
            // draw the frame. They are hashed in cells over the surface seen along the axis it faces most, so they
            // need no UVs and keep one size on every part: a cell holds up to two, each a short segment thinning
            // toward its ends. Most are short and faint and a few long and bright, and most in a block of cells run
            // within a few tens of degrees of one way, as a wipe or a tool leaves them; the rest any way. Even in
            // length, strength and direction, they read as straw. As the panel lines, each is found within the
            // pixel, so it stays a crisp hairline close up, and narrower than a pixel it is drawn a pixel wide and
            // fainter (_ScratchFade), so far off the frame shows them as a faint sheen and doesn't sparkle.
            float3 ScratchHash(float3 p)
            {
                // Hoskins's hash without sine: three values in 0..1.
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            half SampleScratches(float3 positionOS, float3 normalOS)
            {
                float3 facing = abs(normalOS);
                float2 p;
                float plane;
                if (facing.z >= facing.x && facing.z >= facing.y)
                {
                    p = positionOS.xy;
                    plane = 0.0;
                }
                else if (facing.y >= facing.x)
                {
                    p = positionOS.xz;
                    plane = 1.0;
                }
                else
                {
                    p = positionOS.zy;
                    plane = 2.0;
                }
                p /= _ScratchCell;
                float2 dx = ddx(p);
                float2 dy = ddy(p);
                float2 cell = floor(p);
                float width = _ScratchWidth / _ScratchCell;
                float longest = 0.5 * _ScratchLength / _ScratchCell;
                half strongest = 0.0;
                [unroll] for (int j = -1; j <= 1; j++)
                {
                    [unroll] for (int i = -1; i <= 1; i++)
                    {
                        [unroll] for (int k = 0; k < 2; k++)
                        {
                            float2 c = cell + float2(i, j);
                            float3 h = ScratchHash(float3(c, plane * 7.0 + k * 3.0 + 1.0));
                            if (h.z >= _ScratchDensity)
                                continue;
                            float3 g = ScratchHash(h * 113.0 + c.yxx);
                            float way = ScratchHash(float3(floor(c / 6.0), plane + 50.0)).x * 3.1416;
                            float angle = h.x < 0.7 ? way + (g.z - 0.5) * 0.9 : g.z * 6.2832;
                            float2 along = float2(cos(angle), sin(angle));
                            float2 across = float2(-along.y, along.x);
                            float halfLength = longest * (0.2 + 0.8 * frac(h.x * 7.13) * frac(h.x * 7.13));
                            float2 offset = p - (c + g.xy);
                            float t = clamp(dot(offset, along), -halfLength, halfLength);
                            float away = length(offset - along * t);
                            float reach = max(abs(dot(dx, across)) + abs(dot(dy, across)), 1e-6);
                            float drawn = max(width, reach);
                            float taper = 1.0 - (t / halfLength) * (t / halfLength);
                            half cover = half(saturate((0.5 * drawn * taper - away) / reach + 0.5)
                                * pow(width / drawn, _ScratchFade) * (0.15 + 0.85 * h.y * h.y * h.y));
                            strongest = max(strongest, cover);
                        }
                    }
                }
                return strongest;
            }

            // Specular antialiasing, as HDRP's geometric normal filtering (Kaplanyan and Hoffman 2016): where the
            // normal turns within a pixel (a bevel narrower than a pixel, a rim seen edge on), the highlight is
            // widened to cover the pixel. Otherwise a sharp highlight hits one pixel and misses the next, and the
            // Dart's edges sparkle as white dots that MSAA, which shades each pixel once, cannot smooth.
            static const float SpecularAAVariance = 0.25;
            static const float SpecularAAThreshold = 0.18;

            half SpecularAntialiased(half smoothness, float3 normalWS)
            {
                float3 acrossX = ddx(normalWS);
                float3 acrossY = ddy(normalWS);
                float variance = SpecularAAVariance * (dot(acrossX, acrossX) + dot(acrossY, acrossY));
                float roughness = PerceptualSmoothnessToRoughness(smoothness);
                float squared = saturate(roughness * roughness + min(2.0 * variance, SpecularAAThreshold));
                return half(RoughnessToPerceptualSmoothness(sqrt(squared)));
            }

            // The panel lines, drawn from their distance field as Valve magnifies one (Green 2007): each is a thin dark
            // gap between two plates, and each plate's edge is bevelled down to it, so the edge on one side catches the
            // light and the one across turns from it, as the finish concepts draw them. The field is sampled at a
            // fraction of a texel and a line's edge is found within the pixel, so the lines stay crisp however close
            // the camera comes. Narrower than _PanelLinePixels, a gap or a bevel is drawn that wide and fainter, as
            // Golus draws grid lines, so far off they fade instead of flickering; but only by the share it fills to the
            // power _PanelLineFade, so a line still reads as a dark line with its lit edge where a millimetre is half a
            // pixel or less, as at the Showcase's usual sizes and in Dodge Practice. Faded by its share alone, it all
            // but vanishes there; drawn two pixels wide and hardly faded, every plate reads as outlined in ink, far
            // heavier than the finish concepts' fine dark lines.
            // The gap is a dark blue-grey, not black, and the bevel shallow, as the concepts' lines are: at their
            // darkest about three quarters of the paint's brightness beside them. Black, every plate reads outlined.
            // Steeper, the bevel's lit and shaded halves, each about a pixel wide, alias into a stair-stepped line with
            // a dotted light one beside it, and close up the groove spreads into a broad soft band.
            // The screw heads are drawn the same way from the distance to the nearest head's centre: each a steel
            // dome, its normal tipped outward toward its rim, round a dark socket, sitting in a thin dark ring. A head
            // smaller than a pixel fades by its share alone, so far off the rows of them don't sparkle.
            // The texture's area in the hull's own space, its left half seen from above (left, bottom, width,
            // height), and the distances its white stands for: panel_lines.py's FIELD_AREA, FIELD_RANGE and
            // SCREW_RANGE.
            static const float4 PanelLineArea = float4(-0.53, 0.0, 1.06, 0.33125);
            static const float PanelLineRange = 0.002;
            static const float ScrewRange = 0.004;
            // The hull's faces take the detail where they face up this much: the walls and the steep sides stay plain.
            // Its top faces -Z in its own space.
            static const float2 PanelLineFacing = float2(0.3, 0.5);

            struct HullDetail
            {
                half gap;           // 1 in a panel line's gap
                half bevel;         // 1 on a plate's bevelled edge
                float3 awayOS;      // across the line, away from it, in the hull's space
                half head;          // 1 on a screw head
                half dark;          // 1 in a screw head's socket and in the ring round it
                float3 domeOS;      // the head's dome: how far its normal tips outward, in the hull's space
            };

            HullDetail SampleHullDetail(float3 positionOS, half3 surfaceOS)
            {
                HullDetail detail = (HullDetail)0;
                // The same on every pixel of a renderer, so the derivatives and the samples below stay defined.
                if (_HullDetail < 0.5)
                    return detail;
                half facing = smoothstep(PanelLineFacing.x, PanelLineFacing.y, -surfaceOS.z);

                // The left half, mirrored to the right.
                float2 mirror = float2(1.0, positionOS.y < 0.0 ? -1.0 : 1.0);
                float2 uv = (float2(positionOS.x, abs(positionOS.y)) - PanelLineArea.xy) / PanelLineArea.zw;
                float2 texel = _PanelLines_TexelSize.xy;
                float2 here = SAMPLE_TEXTURE2D(_PanelLines, sampler_PanelLines, uv).rg;
                float2 east = SAMPLE_TEXTURE2D(_PanelLines, sampler_PanelLines, uv + float2(texel.x, 0.0)).rg;
                float2 west = SAMPLE_TEXTURE2D(_PanelLines, sampler_PanelLines, uv - float2(texel.x, 0.0)).rg;
                float2 north = SAMPLE_TEXTURE2D(_PanelLines, sampler_PanelLines, uv + float2(0.0, texel.y)).rg;
                float2 south = SAMPLE_TEXTURE2D(_PanelLines, sampler_PanelLines, uv - float2(0.0, texel.y)).rg;

                // The lines. How far a pixel reaches across a line, in the hull's units.
                float nearest = here.r * PanelLineRange;
                float2 rise = float2(east.r - west.r, north.r - south.r);
                float2 away = rise * mirror / max(length(rise), 1e-6);
                detail.awayOS = float3(away, 0.0);
                float reach = max(abs(dot(ddx(positionOS.xy), away)) + abs(dot(ddy(positionOS.xy), away)), 1e-6);
                float narrowest = reach * _PanelLinePixels;
                float gap = _PanelGap * 0.5;
                float drawnGap = max(gap, narrowest * 0.5);
                detail.gap = half(saturate((drawnGap - nearest) / reach + 0.5) * pow(gap / drawnGap, _PanelLineFade) * facing);
                float drawnBevel = max(_PanelBevel, narrowest);
                float edge = drawnGap + drawnBevel;
                detail.bevel = half(saturate((nearest - drawnGap) / reach + 0.5) * saturate((edge - nearest) / reach + 0.5)
                    * pow(_PanelBevel / drawnBevel, _PanelLineFade) * facing);

                // The screw heads, the same way from the nearest centre outward.
                float centre = here.g * ScrewRange;
                float2 riseOut = float2(east.g - west.g, north.g - south.g);
                float2 outward = riseOut * mirror / max(length(riseOut), 1e-6);
                float reachOut = max(abs(dot(ddx(positionOS.xy), outward)) + abs(dot(ddy(positionOS.xy), outward)), 1e-6);
                float radius = _ScrewSize * 0.5;
                float drawnRadius = max(radius, reachOut * _PanelLinePixels * 0.5);
                float shown = radius / drawnRadius * facing;
                half within = half(saturate((drawnRadius - centre) / reachOut + 0.5));
                float ring = max(_ScrewRing, reachOut * 0.5);
                half inRing = half(saturate((drawnRadius + ring - centre) / reachOut + 0.5)) - within;
                float socket = radius * _ScrewSocket;
                half inSocket = half(saturate((socket - centre) / reachOut + 0.5) * saturate(socket * 2.0 / reachOut));
                detail.head = half(within * shown);
                detail.dark = half(max(inRing * _ScrewRing / ring, inSocket) * shown);
                detail.domeOS = float3(outward, 0.0) * (_ScrewDome * saturate(centre / radius) * detail.head);
                return detail;
            }

            // The paint's mean tone in the base map (Art/Darts/dart_finish.py), from which _PaintFade greys it.
            static const half PaintToneMean = 0.83;

            // URP's Lit fragment, with the paint laid on the surface before it is lit.
            void DartHullFragment(
                Varyings input
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);
                half paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a;
                half4 mask = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, input.uv);
                // The owner's shade weathered as a working drone's paint is: a little deeper and greyer than fresh,
                // toward a cool steel grey of the same lightness. A neutral grey turns a blue with little green in it
                // violet.
                half3 paintColor = _PaintColor.rgb;
                half paintLightness = dot(paintColor, half3(0.2126, 0.7152, 0.0722));
                // And not alike all over: where the finish made the paint lighter than its mean (a panel, a patch
                // that stood longer in the light) it has faded greyer, as paint does, and where darker it is fresher
                // and deeper. One saturation over every panel reads as a toy's.
                half greyed = saturate(_PaintGrey + _PaintFade * (surfaceData.albedo.g - PaintToneMean));
                paintColor = lerp(paintColor, paintLightness * _PaintGreyTint.rgb, greyed) * _PaintDepth;
                surfaceData.albedo *= lerp(half3(_StructureBrightness, _StructureBrightness, _StructureBrightness),
                    paintColor, paint);
                // The paint's smoothness takes Lit's own scale; the bare metal and structure have a scale of their
                // own, so the frame can be made rougher or smoother without changing the paint. Too smooth, and
                // its edges flash as mirror-white streaks as the Dart turns.
                half bareSmoothness = saturate(mask.a * _StructureSmoothness);
                surfaceData.smoothness = lerp(bareSmoothness, surfaceData.smoothness, paint);
                // Less of a mirror than its bake: in space, with little round it to reflect, a fully metallic frame
                // reads black whatever its color; worn, coated metal shows the lights on itself as well.
                surfaceData.metallic *= _StructureMetallic;

                // The finish: the stencils and the chevrons painted over the paint and the metal (the bake already
                // made them matte and not metallic); then the wear, down to bare metal; then the grime over all.
                half4 finish = SAMPLE_TEXTURE2D(_FinishMap, sampler_FinishMap, input.uv);
                half3 stencil = paintLightness >= _StencilSwitch ? _StencilDark.rgb : _StencilLight.rgb;
                surfaceData.albedo = lerp(surfaceData.albedo, stencil, finish.b);
                surfaceData.albedo = lerp(surfaceData.albedo, _HazardColor.rgb, finish.a);
                half wear = finish.r * _WearStrength * lerp(_WearOnMetal, half(1.0), paint);
                surfaceData.albedo = lerp(surfaceData.albedo, _WearColor.rgb, wear);
                surfaceData.metallic = lerp(surfaceData.metallic, half(1.0), wear);
                surfaceData.smoothness = lerp(surfaceData.smoothness, _WearSmoothness, wear);
                half grime = finish.g * _GrimeStrength;
                surfaceData.albedo = lerp(surfaceData.albedo, _GrimeColor.rgb, grime);
                surfaceData.smoothness *= 1.0 - grime * _GrimeGloss;
                surfaceData.clearCoatSmoothness *= 1.0 - grime * _GrimeGloss;

                // Lit darkens only the ambient light and the reflections by the occlusion, and the Showcase's light
                // is nearly all direct: the recesses and the foot of every step get it in their color and gloss too,
                // as a painter shades them. Then the light edges, lighter on the bare metal than on the paint.
                surfaceData.albedo *= lerp(half(1.0), surfaceData.occlusion, _OcclusionColor);
                half dull = lerp(half(1.0), surfaceData.occlusion, _OcclusionGloss);
                surfaceData.smoothness *= dull;
                surfaceData.clearCoatSmoothness *= dull;
                surfaceData.albedo = min(surfaceData.albedo * (1.0 + mask.b * lerp(_EdgeLight, _EdgePaintLight, paint)),
                    half(1.0));
                surfaceData.clearCoatMask *= paint * (1.0 - wear);
                surfaceData.alpha = half(1.0);

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);

                // The grain: a material's fine surface and its slight unevenness in tone and gloss, without which
                // every surface reads as plastic. Deeper on the bare metal than under the paint.
                Grain grain = SampleGrain(TransformWorldToObject(input.positionWS),
                    normalize(TransformWorldToObjectNormal(inputData.normalWS)),
                    lerp(_GrainNormal, _GrainPaintNormal, paint));
                half uneven = lerp(1.0, _PaintUnevenness, paint);
                surfaceData.albedo *= 1.0 + 2.0 * uneven * (grain.mottle * _MottleTone + grain.speckle * _GrainTone);
                half glossShift = 2.0 * uneven * (grain.speckle * _GrainSmoothness + grain.mottle * _MottleSmoothness);
                surfaceData.smoothness = saturate(surfaceData.smoothness + glossShift);
                surfaceData.clearCoatSmoothness = saturate(surfaceData.clearCoatSmoothness + glossShift);
                // The scratches and the polished edges, on the bare metal and where the paint is worn through to
                // it; more scratches in some patches than others, after the grain's broad mottling.
                half bare = saturate(1.0 - paint + wear);
                half patches = saturate(1.0 + _ScratchPatches * (4.0 * grain.mottle - 0.5));
                half scratch = SampleScratches(TransformWorldToObject(input.positionWS),
                    normalize(TransformWorldToObjectNormal(input.normalWS))) * bare * patches * _ScratchStrength;
                surfaceData.albedo = lerp(surfaceData.albedo, _ScratchColor.rgb, scratch);
                surfaceData.smoothness = lerp(surfaceData.smoothness, _ScratchSmoothness, scratch);
                surfaceData.smoothness = saturate(surfaceData.smoothness + mask.b * bare * _EdgePolish);
                // The panel lines: the gap dark and dull, and each plate's edge bevelled down to it, the normal tipped
                // toward the line over the bevel. The screw heads: steel over the paint and the frame alike, domed,
                // each round a dark socket and in a thin dark ring.
                float3 hullOS = TransformWorldToObject(input.positionWS);
                HullDetail detail = SampleHullDetail(hullOS, normalize(TransformWorldToObjectNormal(input.normalWS)));
                surfaceData.albedo = lerp(surfaceData.albedo, _ScrewColor.rgb, detail.head);
                surfaceData.metallic = lerp(surfaceData.metallic, _ScrewMetallic, detail.head);
                surfaceData.smoothness = lerp(surfaceData.smoothness, _ScrewSmoothness, detail.head);
                half dark = max(detail.gap, detail.dark);
                surfaceData.albedo *= min(lerp(half(1.0), _PanelGapShade, detail.gap), lerp(half(1.0), _ScrewShade, detail.dark));
                surfaceData.smoothness *= 1.0 - 0.7 * dark;
                surfaceData.clearCoatMask *= (1.0 - dark) * (1.0 - detail.head);
                float3 tippedOS = grain.normalOS;
                float3 across = detail.awayOS - tippedOS * dot(tippedOS, detail.awayOS);
                tippedOS = normalize(tippedOS - across * (_PanelBevelSlope * detail.bevel));
                tippedOS = normalize(tippedOS + detail.domeOS - tippedOS * dot(tippedOS, detail.domeOS));
                inputData.normalWS = normalize(TransformObjectToWorldNormal(tippedOS));

                // The main engine's bell lit from inside by its burning core, as tempered steel shows it: bronze toward
                // the rim, purple then blue deeper in, brighter the deeper. Only the engine's own renderer is given
                // its heat (DartCloseUp, each frame, with the nozzle's glow), so every other part reads 0. The bell
                // in the engine's own space: along X from its rim to its throat, the inner wall narrowing between.
                if (_EngineHeat > 0.0)
                {
                    float3 positionOS = TransformWorldToObject(input.positionWS);
                    half3 normalOS = normalize(TransformWorldToObjectNormal(inputData.normalWS));
                    float radius = length(positionOS.yz);
                    half depth = saturate((positionOS.x - _BellRim) / (_BellThroat - _BellRim));
                    half inward = saturate(-dot(normalOS.yz, positionOS.yz / max(radius, 1e-4)) * 2.0);
                    half inside = 1.0 - smoothstep(0.0, 0.004, radius - lerp(_BellRimRadius, _BellThroatRadius, depth));
                    half3 tint = depth < 0.5 ? lerp(_BellRimColor.rgb, _BellMidColor.rgb, depth * 2.0)
                        : lerp(_BellMidColor.rgb, _BellThroatColor.rgb, depth * 2.0 - 1.0);
                    surfaceData.emission += tint * (_EngineHeat * _BellGlow * inward * inside * (1.0 - paint)
                        * (0.15 + 0.85 * depth * depth));
                }

                // Widened where the normal turns within a pixel: at the bevels, the panel lines' and the screw heads'.
                surfaceData.smoothness = SpecularAntialiased(surfaceData.smoothness, inputData.normalWS);
                surfaceData.clearCoatSmoothness = SpecularAntialiased(surfaceData.clearCoatSmoothness,
                    inputData.normalWS);

                SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));
                InitializeBakedGIData(input, inputData);

                URP_LIGHT_ACCUM4 color = UniversalFragmentPBR(inputData, surfaceData,
                    IsSpecularSetup(), UseSpecularHighlights(), false,
                    UseClearCoat(), ReceiveShadows(), false, UseEnvironmentReflections());
                color.rgb = ClampExposed(inputData.preExposureMultiplier * BlendDistanceFog(color.rgb, input.positionCS));
                color.a = OutputAlpha(color.a, false);
                outColor = color;

            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
