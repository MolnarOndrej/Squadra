// Everything solid of the base of operations: one material per model, whose vertices say what each part is made of.
// - COLOR.r and .g: which color and which surface (kit.py: COLORS, surfaces.py: SURFACES), .b its shade, .a its wear.
// - _HullShape and _HullTone (surfaces.py): the tiling surfaces, a texture array each, on the first coordinates.
// - _BakedLight (bake.py): the model's own map on the second ones: occlusion (r), light of its lamps in the place's
//   color (g), light of its white lamps (b) and the star's light bounced back (a), the last three as square roots.
// So hundreds of lamps light the decks at no cost while playing, and a highlighted place brightens all of its own by
// one color (PlaceSite sets _OwnLight, _AccentGlow, _LampLight and _LampGlow on its copy of the material).
// The star itself is the scene's light, with real shadows.
Shader "Squadra/HomeBaseHull"
{
    Properties
    {
        [NoScaleOffset] _HullShape ("Surfaces: normal (rg), cavity (b), worn edges (a)", 2DArray) = "" {}
        [NoScaleOffset] _HullTone ("Surfaces: tone (r), gloss (g), grime (b), windows (a)", 2DArray) = "" {}
        [NoScaleOffset] _BakedLight ("The model's baked light", 2D) = "red" {}

        [Header(Colors with their smoothness in the alpha)]
        _Armor ("Armor", Color) = (0.54, 0.54, 0.575, 0.50)
        _Light ("Light plates", Color) = (0.70, 0.69, 0.70, 0.52)
        _Dark ("Dark structure", Color) = (0.335, 0.34, 0.375, 0.45)
        _Steel ("Steel", Color) = (0.62, 0.59, 0.56, 0.55)
        _Deck ("Decks", Color) = (0.47, 0.47, 0.50, 0.48)
        _Yellow ("Yellow", Color) = (0.90, 0.60, 0.17, 0.45)
        _Paint ("Markings", Color) = (0.80, 0.80, 0.80, 0.35)
        _Copper ("Copper, as warm brass", Color) = (0.74, 0.60, 0.34, 0.62)
        _Squadron ("The squadron's blue", Color) = (0.16, 0.35, 0.82, 0.42)

        [Header(Wear and grime)]
        _PanelContrast ("Difference in shade between panels", Range(0, 1)) = 0.45
        _NormalDepth ("Depth of the surfaces", Range(0, 2)) = 1
        _WornColor ("Bare metal at worn edges", Color) = (0.80, 0.75, 0.70, 1)
        _Wear ("Worn edges", Range(0, 2)) = 0.9
        _GrimeColor ("Grime: what it leaves of the color", Color) = (0.66, 0.61, 0.56, 1)
        _Grime ("Grime strength", Range(0, 1)) = 0.5

        [Header(Light)]
        _Occlusion ("Occlusion in the light from all round", Range(0, 1)) = 1
        _OcclusionDirect ("Occlusion in the star's light", Range(0, 1)) = 0.35
        [HDR] _StarBounce ("The star's light bounced back", Color) = (1.0, 0.80, 0.62, 1)
        [HDR] _OwnLight ("Light of the lamps in the place's color", Color) = (0.35, 0.66, 1, 1)
        [HDR] _LampLight ("Light of the white lamps", Color) = (3.0, 2.3, 1.6, 1)
        _Dust ("Thin dust in the star's light (alpha: how much of it at the far side)", Color) = (0.36, 0.27, 0.25, 0.10)
        [HDR] _StarRim ("The star behind the base catches its edges", Color) = (0.50, 0.28, 0.135, 1)
        _StarRimFrom ("Where that light comes from", Vector) = (-0.55, 0.28, 0.79, 0)

        [Header(Glow)]
        [HDR] _WindowGlow ("Windows", Color) = (0.60, 1.7, 3.9, 1)
        [HDR] _AccentGlow ("Lamps in the place's color", Color) = (0.5, 1.2, 2.6, 1)
        [HDR] _LampGlow ("White lamps", Color) = (3.0, 2.5, 1.9, 1)
        [HDR] _AmberGlow ("Small marker lights", Color) = (3.2, 1.5, 0.42, 1)
        _DarkRooms ("Rooms behind windows with nobody in them", Range(0, 1)) = 0
        [HideInInspector] _OwnPulse ("The place's light: where, and how far it has got", Vector) = (0, 0, 0, 0)
        [HideInInspector] _OwnAxes ("The place's light: what each direction counts, trail", Vector) = (0, 1, 0, 0.5)
        [HideInInspector] _OwnLook ("The place's light: how strong", Vector) = (0, 0, 0, 0)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _Armor;
        half4 _Light;
        half4 _Dark;
        half4 _Steel;
        half4 _Deck;
        half4 _Yellow;
        half4 _Paint;
        half4 _Copper;
        half4 _Squadron;
        half4 _WornColor;
        half4 _GrimeColor;
        half4 _StarBounce;
        half4 _OwnLight;
        half4 _LampLight;
        half4 _Dust;
        half4 _StarRim;
        half4 _StarRimFrom;
        half4 _WindowGlow;
        half4 _AccentGlow;
        half4 _LampGlow;
        half4 _AmberGlow;
        float4 _OwnPulse;
        float4 _OwnAxes;
        half4 _OwnLook;
        half _DarkRooms;
        half _PanelContrast;
        half _NormalDepth;
        half _Wear;
        half _Grime;
        half _Occlusion;
        half _OcclusionDirect;
    CBUFFER_END
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Squadra/HomeBase/Shaders/BaseWaking.hlsl"
            #include "Assets/Squadra/HomeBase/Shaders/PlacePulse.hlsl"
            #include "Assets/Squadra/HomeBase/Shaders/HeartPulse.hlsl"
            #include "Assets/Squadra/HomeBase/Shaders/RoomLight.hlsl"

            // As in bake.py.
            #define LIGHT_RANGE 4.0
            #define GLOWS_FROM 8
            #define SQUADRON 12

            TEXTURE2D_ARRAY(_HullShape);
            SAMPLER(sampler_HullShape);
            TEXTURE2D_ARRAY(_HullTone);
            SAMPLER(sampler_HullTone);
            TEXTURE2D(_BakedLight);
            SAMPLER(sampler_BakedLight);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 lightUV : TEXCOORD1;
                half4 look : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                nointerpolation half4 look : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = half4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
                output.uv = float4(input.uv, input.lightUV);
                output.look = input.look;
                return output;
            }

            // Bent normals under a pixel spread the reflection instead of sparkling.
            half Steadied(half smoothness, half3 normal)
            {
                half3 dx = ddx(normal);
                half3 dy = ddy(normal);
                half spread = min(0.5 * (dot(dx, dx) + dot(dy, dy)), 0.25);
                half roughness = 1.0 - smoothness;
                roughness *= roughness;
                return 1.0 - sqrt(sqrt(saturate(roughness * roughness + spread)));
            }

            // People come and go behind the windows: every room, told by its shade, is dark for a while now and then.
            half Occupied(half shade)
            {
                float room = floor(shade * 255.0 + 0.5);
                float2 own = Hash22(float2(room, 7.0));
                float times = _Time.y / lerp(40.0, 90.0, own.x) + own.y * 50.0;
                float now = floor(times);
                half2 lit = half2(Hash21(float2(room, now - 1.0)), Hash21(float2(room, now))) > _DarkRooms;
                return lerp(0.05, 1.0, lerp(lit.x, lit.y, smoothstep(0.0, 0.01, times - now)));
            }

            // Set while shuttles come in (PadCalls.cs): where each one's pad is, and how strongly the pad's lamps call it.
            #define PAD_CALLS 2
            float4 _PadCalls[PAD_CALLS];

            // The lamps of that pad and their light run round it, and the others burn as ever.
            half Calling(float3 positionWS)
            {
                half calling = 1.0;
                for (int i = 0; i < PAD_CALLS; i++)
                {
                    float2 away = positionWS.xz - _PadCalls[i].xz;
                    if (_PadCalls[i].w <= 0.0 || dot(away, away) > 1.44 || abs(positionWS.y - _PadCalls[i].y) > 0.12) continue;

                    float turn = frac(atan2(away.y, away.x) * 0.15915 * 2.0 - _Time.y * 0.7);
                    calling = lerp(1.0, 0.2 + 3.6 * turn * turn * turn, _PadCalls[i].w);
                }

                return calling;
            }

            // Of every tram: the stop it is at or near, and how much that expects it (BaseTraffic.cs).
            #define TRAMS 6
            float4 _TramStops[TRAMS];

            // The lamps of a stop come up as a tram slows down for it, and go back once it is off again.
            half Greeting(float3 positionWS)
            {
                half greeting = 1.0;
                for (int i = 0; i < TRAMS; i++)
                {
                    float2 away = positionWS.xz - _TramStops[i].xz;
                    greeting += 1.5 * _TramStops[i].w * saturate(1.6 - dot(away, away));
                }

                return greeting;
            }

            // What a glowing part gives off: its own color, and what the place's light brings through it.
            half3 Glowing(uint kind, half shade, float3 positionWS)
            {
                half4 glows[4] = { _WindowGlow, _AccentGlow, _LampGlow, _AmberGlow };
                half3 glow = glows[min(kind, 3u)].rgb * lerp(0.72, 1.28, shade);
                half power = Pulse(positionWS - _OwnPulse.xyz, _OwnAxes.xyz, _OwnPulse.w, _OwnAxes.w, 0.0) * _OwnLook.x;
                if (kind == 0) glow *= Occupied(shade) * (1.0 + 0.45 * power);
                else if (kind == 1) glow *= (1.0 + 1.3 * power) * HeartGlow(positionWS);
                else if (kind == 2) glow *= Calling(positionWS) * Greeting(positionWS);
                // The marker lights run round the base in slow waves.
                else if (kind == 3)
                {
                    float turn = atan2(positionWS.z, positionWS.x) * 0.95493 - _Time.y * 0.16;
                    glow *= 0.40 + 1.1 * pow(saturate(1.0 - abs(frac(turn) - 0.5) * 2.6), 2.0);
                }

                return glow;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                uint color = (uint)(input.look.r * 255.0 / 8.0);
                uint surface = (uint)(input.look.g * 255.0 / 16.0);
                half4 shape = SAMPLE_TEXTURE2D_ARRAY(_HullShape, sampler_HullShape, input.uv.xy, surface);
                half4 tone = SAMPLE_TEXTURE2D_ARRAY(_HullTone, sampler_HullTone, input.uv.xy, surface);
                half4 baked = SAMPLE_TEXTURE2D(_BakedLight, sampler_BakedLight, input.uv.zw);
                // Broad stains, from the same maps at a much larger scale.
                half stains = SAMPLE_TEXTURE2D_ARRAY(_HullTone, sampler_HullTone, input.uv.xy * 0.173 + 0.37, 5).b;

                half awake = Awake(input.positionWS);
                if (color >= GLOWS_FROM && color < SQUADRON) return half4(Glowing(color - GLOWS_FROM, input.look.b, input.positionWS) * awake, 1.0);

                // The squadron's blue came last, after the colors that glow, so that models made before it kept theirs.
                half4 paints[9] = { _Armor, _Light, _Dark, _Steel, _Deck, _Yellow, _Paint, _Copper, _Squadron };
                static const half metals[9] = { 0.25, 0.30, 0.20, 0.75, 0.10, 0.05, 0.0, 0.9, 0.05 };
                uint coat = min(color, 8u);
                half4 paint = paints[coat];
                half3 albedo = paint.rgb * (1.0 + (tone.r - 0.5) * 2.0 * _PanelContrast) * (1.0 + (input.look.b - 0.5) * 1.6);
                // Hazard stripes: the yellow gives way to the dark where the strip says so.
                if (color == 5) albedo = lerp(_Dark.rgb * 0.5, paint.rgb, saturate(tone.r * 2.4));
                half metallic = metals[coat];
                half smoothness = paint.a * lerp(0.55, 1.35, tone.g);

                half dirt = saturate(tone.b * 0.75 + (stains - 0.35) * 0.8) * _Grime;
                albedo *= lerp(half3(1, 1, 1), _GrimeColor.rgb, dirt);
                smoothness *= 1.0 - dirt * 0.45;

                half worn = saturate(shape.a * _Wear * input.look.a * 1.6);
                albedo = lerp(albedo, _WornColor.rgb, worn * 0.8);
                metallic = lerp(metallic, 0.75, worn);
                smoothness = lerp(smoothness, 0.58, worn * 0.7);

                half2 bent = (shape.rg * 2.0 - 1.0) * _NormalDepth;
                half3 normalTS = normalize(half3(bent, sqrt(saturate(1.0 - dot(bent, bent))) + 1e-3));
                half3 normal = normalize(input.normalWS);
                half3 tangent = input.tangentWS.xyz;
                half3 bitangent = cross(normal, tangent) * input.tangentWS.w;
                half3 normalWS = normalize(normalTS.x * tangent + normalTS.y * bitangent + normalTS.z * normal);

                half cavity = shape.b;
                half open = lerp(1.0, baked.r, _Occlusion);
                half3 lit = baked.gba * baked.gba * LIGHT_RANGE;

                SurfaceData made = (SurfaceData)0;
                made.albedo = albedo * lerp(1.0, open * cavity, _OcclusionDirect);
                made.metallic = metallic;
                made.smoothness = Steadied(saturate(smoothness) * lerp(0.6, 1.0, cavity), normalWS);
                made.occlusion = open * cavity;
                made.alpha = 1.0;
                // What the baked lamps and the bounced starlight throw back.
                // What the heart throws on its own fins and hoops comes and goes with it.
                half3 lamps = lit.x * _OwnLight.rgb * lerp(1.0, HeartGlow(input.positionWS), 0.6);
                if (lit.y > 0.002) lamps += lit.y * _LampLight.rgb * (Calling(input.positionWS) * Greeting(input.positionWS));
                made.emission = albedo * (1.0 - metallic * 0.5) * cavity * ((lamps + RoomLight(input.positionWS, normalWS)) * awake + lit.z * _StarBounce.rgb);
                // Windows drawn on the surface itself.
                made.emission += tone.a * tone.a * _WindowGlow.rgb * awake;

                InputData place = (InputData)0;
                place.positionWS = input.positionWS;
                place.positionCS = input.positionCS;
                place.normalWS = normalWS;
                place.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                place.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                place.bakedGI = SampleSH(normalWS);
                place.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                place.shadowMask = half4(1, 1, 1, 1);
                half3 seen = UniversalFragmentPBR(place, made).rgb;
                // The visible star stands low behind the base. What it would catch is the slanted top edges, so those get a
                // warm line, brightest on the star's side; flat decks and upright walls, which it only grazes, get none.
                half slant = normal.y > 0.0 ? saturate(4.4 * normal.y * normal.y * (1.0 - normal.y * normal.y) - 0.3) : 0.0;
                half rim = slant * saturate(0.5 + 0.5 * dot(normal.xz, _StarRimFrom.xz));
                seen += _StarRim.rgb * (rim * open * cavity);
                // What works close by a place's light would burn out to plain white: over 1 the light rises ever slower, up to
                // 2, and keeps its color.
                half peak = max(seen.r, max(seen.g, seen.b));
                seen /= 1.0 + 0.5 * max(peak - 1.0, 0.0);
                // Dust from the planet's rings hangs round the base, so thin that it only lifts the shadows of the far side
                // a little: near and far come apart. From the wide view the near ring is about 15 units away, the far one 40.
                half dust = _Dust.a * saturate((distance(input.positionWS, GetCameraPositionWS()) - 15.0) / 25.0);
                return half4(lerp(seen, _Dust.rgb, dust), 1.0);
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
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 position = TransformObjectToWorld(input.positionOS.xyz);
                float3 normal = TransformObjectToWorldNormal(input.normalOS);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(position, normal, _LightDirection)));
            }

            half4 Fragment() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half Fragment(float4 position : SV_POSITION) : SV_Target
            {
                return position.z;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
