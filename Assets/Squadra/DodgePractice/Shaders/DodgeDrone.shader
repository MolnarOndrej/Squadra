// Dodge Practice's training drones, lit by the scene's lights as URP's Lit lights them, with a hull of machined
// plates so a drone reads as hardware rather than a gray block: thin seams between the plates that catch the light
// along their edges, each plate a slightly different tone with a rivet at each corner, worn spots of brighter bare
// metal, most of them along the seams, and faint grime. The plates are laid on each face from the drone's own
// space, along the face's own axes, so they need no UVs or maps and keep their size whatever the placeholder's
// proportions; they run lengthwise along the barrels' axis.
//
// Metal: its sheen reflects the scene's reflection probe. A faint cold rim (_RimColor) keeps the outline apart from
// the dark backdrop, and a far drone fades toward the backdrop's haze (_HazeColor, its alpha the most it fades), as
// the far rocks do. Keep both cold, and the hull free of red, orange and gold: those belong to the threats, and the
// drone's lenses carry them.
Shader "Squadra/DodgeDrone"
{
    Properties
    {
        [MainColor] _BaseColor ("Base color", Color) = (0.34, 0.36, 0.4, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0.45
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5
        _PlateSize ("Plate width, in the drone's units", Float) = 0.1
        _PlateAspect ("Plate length to width", Range(1, 4)) = 2.4
        _PlateTone ("Plate tone change", Range(0, 1)) = 0.12
        _SeamWidth ("Seam width, in the drone's units", Float) = 0.0022
        _SeamShade ("Seam brightness", Range(0, 1)) = 0.45
        _SeamBevel ("Seam bevel, in the drone's units", Float) = 0.006
        _RivetSize ("Rivet radius, in the drone's units", Float) = 0.0045
        _RivetInset ("Rivet inset from a plate's corner, in the drone's units", Float) = 0.011
        _RivetLight ("Rivet lightening", Range(0, 1)) = 0.35
        [Header(Wear)]
        _WearColor ("Bare metal", Color) = (0.6, 0.62, 0.66, 1)
        _WearScale ("Worn spots across the drone", Float) = 11
        _Wear ("How much is worn", Range(0, 1)) = 0.4
        _GrimeScale ("Grime patches across the drone", Float) = 3.5
        _Grime ("Grime darkening", Range(0, 1)) = 0.3
        [Header(Outline and depth)]
        [HDR] _RimColor ("Cold rim", Color) = (0.05, 0.08, 0.14, 1)
        _RimPower ("Rim falloff", Range(0.5, 8)) = 3
        _HazeColor ("Haze toward the backdrop (alpha: the most it fades)", Color) = (0.04, 0.045, 0.09, 0.55)
        _HazeStart ("Haze starts this far from the eye", Float) = 12
        _HazeEnd ("Haze is fullest this far from the eye", Float) = 45

        // The rest of what URP's Lit reads, at Lit's own defaults.
        [HideInInspector][MainTexture] _BaseMap ("Base map", 2D) = "white" {}
        [HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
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
            #pragma fragment DodgeDroneFragment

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

            // Outside the material's constant buffer, since URP's Lit owns that buffer.
            float _PlateSize;
            half _PlateAspect;
            half _PlateTone;
            float _SeamWidth;
            half _SeamShade;
            float _SeamBevel;
            float _RivetSize;
            float _RivetInset;
            half _RivetLight;
            half4 _WearColor;
            float _WearScale;
            half _Wear;
            float _GrimeScale;
            half _Grime;
            half4 _RimColor;
            half _RimPower;
            half4 _HazeColor;
            float _HazeStart;
            float _HazeEnd;

            // The surface turned by a height field without tangents (Mikkelsen 2010, bump mapping unparametrized
            // surfaces): the height's change across the pixel against the surface's own.
            float3 Bumped(float3 normalWS, float3 positionWS, float height, float strength)
            {
                float3 alongX = ddx(positionWS);
                float3 alongY = ddy(positionWS);
                float3 r1 = cross(alongY, normalWS);
                float3 r2 = cross(normalWS, alongX);
                float determinant = dot(alongX, r1);
                float3 gradient = sign(determinant) * (ddx(height) * r1 + ddy(height) * r2);
                return normalize(abs(determinant) * normalWS - gradient * strength);
            }

            // Where on its face a point lies, in the drone's units, along the face's own axes: its length along
            // the barrels' axis (Z) where the face runs along it, so plates lie lengthwise down the hull. Every face
            // is flat, so its choice holds across it; a tie, on the core's slanted sides, goes the same way each time.
            float2 OnFace(float3 positionOS, float3 normalOS, out float face)
            {
                float3 a = abs(normalOS);
                if (a.x >= a.y - 0.002 && a.x >= a.z - 0.002)
                {
                    face = 0.0;
                    return positionOS.zy;
                }
                if (a.y >= a.z - 0.002)
                {
                    face = 1.0;
                    return positionOS.zx;
                }
                face = 2.0;
                return positionOS.xy;
            }

            void DodgeDroneFragment(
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
                float3 normalOS = normalize(TransformWorldToObjectDir(input.normalWS.xyz));
                float face;
                float2 onFace = OnFace(positionOS, normalOS, face);
                float pixel = max(length(fwidth(onFace)), 1e-5);

                // The plates, each row shifted by its own amount and some plates cut in two, so the plating doesn't
                // line up like brickwork.
                float2 size = float2(_PlateSize * _PlateAspect, _PlateSize);
                float2 grid = onFace / size;
                grid.x += Hash21(float2(floor(grid.y), face * 7.3 + 1.7));
                float2 cell = floor(grid);
                float2 inPlate = frac(grid) * size;
                if (Hash21(cell + face * 19.1 + 4.2) > 0.55)
                {
                    float second = step(size.x * 0.5, inPlate.x);
                    inPlate.x -= second * size.x * 0.5;
                    size.x *= 0.5;
                    cell.x = cell.x * 2.0 + second;
                }
                float2 toEdge = min(inPlate, size - inPlate);
                float edge = min(toEdge.x, toEdge.y);
                half seam = 1.0 - smoothstep(_SeamWidth, _SeamWidth + pixel, edge);

                // A rivet at each corner, set in from it.
                float2 corner = float2(inPlate.x < size.x * 0.5 ? _RivetInset : size.x - _RivetInset,
                    inPlate.y < size.y * 0.5 ? _RivetInset : size.y - _RivetInset);
                float rivetDistance = length(inPlate - corner);
                half rivet = 1.0 - smoothstep(_RivetSize, _RivetSize + pixel, rivetDistance);

                // Each plate its own tone; grime in broad patches; bare metal where wear has reached, mostly along
                // the seams.
                half tone = Hash21(cell + face * 37.17) - 0.5;
                half grime = smoothstep(0.4, 0.85, Fbm3Lite(positionOS * _GrimeScale + 11.3));
                half nearSeam = 1.0 - smoothstep(0.0, _SeamWidth * 7.0, edge);
                half worn = smoothstep(0.66, 0.74, Fbm3Lite(positionOS * _WearScale + 5.1) + 0.22 * nearSeam) * _Wear;
                worn *= 1.0 - seam;

                half3 albedo = surfaceData.albedo * (1.0 + tone * 2.0 * _PlateTone);
                albedo *= 1.0 - grime * _Grime;
                albedo = lerp(albedo, _WearColor.rgb, worn);
                albedo *= 1.0 + rivet * _RivetLight;
                albedo *= lerp(half(1.0), _SeamShade, seam);
                surfaceData.albedo = saturate(albedo);
                surfaceData.metallic = lerp(surfaceData.metallic, half(1.0), worn);
                surfaceData.smoothness = saturate(surfaceData.smoothness + 0.2 * worn - 0.15 * grime - 0.3 * seam);
                surfaceData.occlusion = lerp(half(1.0), half(0.55), seam);

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);

                // Plates stand proud of their seams and rivets proud of the plates, so the light catches both.
                float bevel = smoothstep(_SeamWidth, _SeamWidth + _SeamBevel, edge);
                float dome = sqrt(saturate(1.0 - rivetDistance * rivetDistance / (_RivetSize * _RivetSize)));
                float height = bevel * _SeamBevel + dome * _RivetSize * 0.6;
                // In world units, so a seam is as steep on a large drone as on a small one.
                float objectScale = length(GetObjectToWorldMatrix()._m00_m10_m20);
                inputData.normalWS = Bumped(inputData.normalWS, input.positionWS, height * objectScale, 1.0);

                half facing = saturate(dot(inputData.normalWS, inputData.viewDirectionWS));
                surfaceData.emission = _RimColor.rgb * pow(1.0 - facing, _RimPower);

                InitializeBakedGIData(input, inputData);
                URP_LIGHT_ACCUM4 color = UniversalFragmentPBR(inputData, surfaceData,
                    IsSpecularSetup(), UseSpecularHighlights(), false,
                    false, ReceiveShadows(), false, UseEnvironmentReflections());

                // A far drone sinks into the backdrop's haze.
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
