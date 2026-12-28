// The rocks Dodge Practice's Dart flies past, lit by the scene's lights as URP's Lit lights them, with a surface of
// their own so they read as stone rather than as clay: patches of lighter and darker rock (_MottleScale), a fine
// grain, darker crater floors and lighter rims from the rock's mesh (uv.x: how deep in a crater, uv.y: how exposed
// a ridge), and small bumps that catch the light, all made from 3D noise in the rock's own space so they need no
// UVs or maps and turn with it.
//
// A faint cold rim (_RimColor) keeps a rock's outline apart from the dark backdrop without giving off light of its
// own, and far rocks fade toward the backdrop's haze (_HazeColor, its alpha the most they fade), so depth reads.
// Keep both cold: nothing in the scenery may be red, orange or gold, which are the threats' and the Orbs' colors.
// _BaseColor can be set per renderer, as the large, darker rocks do.
Shader "Squadra/DodgeRock"
{
    Properties
    {
        [MainColor] _BaseColor ("Base color", Color) = (0.4, 0.38, 0.36, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.18
        _AltColor ("Second rock tone, a multiplier", Color) = (0.82, 0.88, 1.0, 1)
        _MottleScale ("Patches across the rock", Float) = 1.6
        _MottleTone ("Patch tone change", Range(0, 1)) = 0.35
        _GrainScale ("Grain across the rock", Float) = 14
        _GrainTone ("Grain tone change", Range(0, 1)) = 0.18
        _CavityShade ("Crater floor brightness", Range(0, 1)) = 0.45
        _RidgeLight ("Ridge lightening", Range(0, 1)) = 0.25
        _RockBumpScale ("Bumps across the rock", Float) = 5
        _RockBumpStrength ("Bump depth", Range(0, 4)) = 1.2
        [HDR] _RimColor ("Cold rim", Color) = (0.07, 0.11, 0.19, 1)
        _RimPower ("Rim falloff", Range(0.5, 8)) = 3
        _HazeColor ("Haze toward the backdrop (alpha: the most it fades)", Color) = (0.04, 0.045, 0.09, 0.7)
        _HazeStart ("Haze starts this far from the eye", Float) = 6
        _HazeEnd ("Haze is fullest this far from the eye", Float) = 26

        // The rest of what URP's Lit reads, at Lit's own defaults.
        [HideInInspector][MainTexture] _BaseMap ("Base map", 2D) = "white" {}
        [HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _Metallic ("Metallic", Range(0, 1)) = 0
        [HideInInspector] _SpecColor ("Specular", Color) = (0.2, 0.2, 0.2, 1)
        [HideInInspector] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        [HideInInspector] _OcclusionStrength ("Occlusion strength", Range(0, 1)) = 1
        [HideInInspector] _BumpScale ("Normal scale", Float) = 1
        [HideInInspector] _Parallax ("Parallax", Range(0.005, 0.08)) = 0.005
        [HideInInspector] _DetailAlbedoMapScale ("Detail albedo scale", Range(0, 2)) = 1
        [HideInInspector] _DetailNormalMapScale ("Detail normal scale", Range(0, 2)) = 1
        [HideInInspector] _ClearCoatMask ("Clear coat", Range(0, 1)) = 0
        [HideInInspector] _ClearCoatSmoothness ("Clear coat smoothness", Range(0, 1)) = 0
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

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment DodgeRockFragment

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
            #include "Assets/Squadra/Visuals/Shaders/SquadraNoise.hlsl"

            // Outside the material's constant buffer, since URP's Lit owns that buffer; the large rocks' per-renderer
            // color already keeps this material out of the SRP batcher.
            half4 _AltColor;
            float _MottleScale;
            half _MottleTone;
            float _GrainScale;
            half _GrainTone;
            half _CavityShade;
            half _RidgeLight;
            float _RockBumpScale;
            half _RockBumpStrength;
            half4 _RimColor;
            half _RimPower;
            half4 _HazeColor;
            float _HazeStart;
            float _HazeEnd;

            // Which way ValueNoise3 rises and how steeply. Worked out, not measured between pixels: those share one slope
            // in every two by two, and the rocks looked made of small blocks.
            float3 NoiseSlope(float3 p)
            {
                float3 cell = floor(p);
                float3 f = p - cell;
                float3 on = f * f * (3.0 - 2.0 * f);
                float4 left = float4(Hash31(cell), Hash31(cell + float3(0, 1, 0)),
                    Hash31(cell + float3(0, 0, 1)), Hash31(cell + float3(0, 1, 1)));
                float4 right = float4(Hash31(cell + float3(1, 0, 0)), Hash31(cell + float3(1, 1, 0)),
                    Hash31(cell + float3(1, 0, 1)), Hash31(cell + float3(1, 1, 1)));
                float4 rise = right - left;
                float4 middle = lerp(left, right, on.x);
                return 6.0 * f * (1.0 - f) * float3(
                    lerp(lerp(rise.x, rise.y, on.y), lerp(rise.z, rise.w, on.y), on.z),
                    lerp(middle.y - middle.x, middle.w - middle.z, on.z),
                    lerp(middle.z - middle.x, middle.w - middle.y, on.y));
            }

            // The slope of the rock's small bumps, three sizes of noise and a finer one between them. Bumps no larger than
            // a pixel (in the rock's own units) fade out instead of glittering.
            float3 BumpSlope(float3 p, float pixel)
            {
                float often = _RockBumpScale;
                float3 slope = 0.35 * 3.1 * often * NoiseSlope(p * often * 3.1) * saturate(2.0 - 2.0 * 3.1 * often * pixel);
                float much = 0.57;
                float3 at = p * often;
                [unroll]
                for (int i = 0; i < 3; i++)
                {
                    slope += much * often * NoiseSlope(at) * saturate(2.0 - 2.0 * often * pixel);
                    at = at * 2.02 + float3(13.1, 7.7, 21.3);
                    often *= 2.02;
                    much *= 0.5;
                }

                return slope;
            }

            void DodgeRockFragment(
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
                InitializeStandardLitSurfaceData(float2(0.5, 0.5), surfaceData);

                float3 positionOS = TransformWorldToObject(input.positionWS);
                half cavity = saturate(input.uv.x);
                half ridge = saturate(input.uv.y);

                // Patches of a second tone, a fine grain, dark crater floors and lighter ridges.
                half mottle = Fbm3Lite(positionOS * _MottleScale + 3.7);
                half grain = ValueNoise3(positionOS * _GrainScale) - 0.5;
                half3 albedo = surfaceData.albedo * lerp(half3(1.0, 1.0, 1.0), _AltColor.rgb, smoothstep(0.35, 0.75, mottle));
                albedo *= 1.0 + (mottle - 0.5) * 2.0 * _MottleTone + grain * 2.0 * _GrainTone;
                albedo *= lerp(half(1.0), _CavityShade, cavity) * (1.0 + ridge * _RidgeLight);
                surfaceData.albedo = saturate(albedo);
                surfaceData.occlusion = lerp(half(1.0), half(0.5), cavity);

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);
                // A bump is as steep on a small rock as on a large one.
                float objectScale = length(GetObjectToWorldMatrix()._m00_m10_m20);
                float3 slope = mul(BumpSlope(positionOS, length(fwidth(positionOS))), (float3x3)GetWorldToObjectMatrix())
                    * (0.04 * objectScale * _RockBumpStrength);
                float3 normal = inputData.normalWS;
                inputData.normalWS = normalize(normal - slope + normal * dot(slope, normal));

                half facing = saturate(dot(inputData.normalWS, inputData.viewDirectionWS));
                surfaceData.emission = _RimColor.rgb * pow(1.0 - facing, _RimPower);

                InitializeBakedGIData(input, inputData);
                URP_LIGHT_ACCUM4 color = UniversalFragmentPBR(inputData, surfaceData,
                    IsSpecularSetup(), UseSpecularHighlights(), false,
                    false, ReceiveShadows(), false, UseEnvironmentReflections());

                // Far rocks sink into the backdrop's haze.
                float distance = length(GetCameraPositionWS() - input.positionWS);
                half haze = saturate((distance - _HazeStart) / max(_HazeEnd - _HazeStart, 0.01)) * _HazeColor.a;
                color.rgb = lerp(color.rgb, _HazeColor.rgb, haze);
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
