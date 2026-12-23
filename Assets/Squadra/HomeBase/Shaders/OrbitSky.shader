// The sky round the base of operations, high over Aureole: stars, a low warm star with its glow, the planet's cloud
// bands far below with the haze along its horizon, and its rings as a thin arc. Drawn as the scene's skybox, wherever
// nothing of the base covers it, and worked out for each pixel from where the eye stands: the planet is a true ball
// (_PlanetCentre, _PlanetRadius, in the scene's units), so its horizon stays smooth and it shifts rightly as the
// camera flies. The clouds are one tiling picture of bands stirred by winds (Art/HomeBase/clouds.py), in Aureole's
// colors, laid twice: large for the bands and storms, and again much smaller, bent along with the large one, for what is
// near. The low star lights them from the side by their height, and they creep along their own winds.
Shader "Squadra/OrbitSky"
{
    Properties
    {
        [Header(Star)]
        _StarDirection ("Toward the star", Vector) = (-0.458, -0.120, 0.880, 0)
        [HDR] _StarColor ("Star", Color) = (1, 0.54, 0.22, 1)
        _StarSize ("Star size (degrees)", Float) = 0.42
        _StarGlow ("Star glow", Range(0, 2)) = 0.8

        [Header(Planet)]
        _PlanetCentre ("Planet centre", Vector) = (-744, -6049, -25, 0)
        _PlanetRadius ("Planet radius", Float) = 6000
        _BandAxis ("Axis the bands run round", Vector) = (0.5, 0.1, 0.86, 0)
        _SunDirection ("Light on the clouds comes from", Vector) = (-0.97, 0.12, 0.2, 0)
        _Cream ("Bright bands", Color) = (0.93, 0.80, 0.70, 1)
        _Tan ("Middle bands", Color) = (0.64, 0.47, 0.39, 1)
        _Umber ("Dark bands", Color) = (0.30, 0.20, 0.17, 1)
        _Night ("Night side", Color) = (0.02, 0.022, 0.04, 1)
        _CloudBrightness ("Cloud brightness", Range(0, 2)) = 0.70
        [NoScaleOffset] _Clouds ("Clouds: tone (r), height (g), wind (ba)", 2D) = "grey" {}
        _CloudTile ("One tile of clouds (radians): the large, the small", Vector) = (0.23, 0.052, 0, 0)
        _CloudShift ("Where the tile starts", Vector) = (0.10, 0.52, 0, 0)
        _CloudFine ("How much of the small clouds shows", Range(0, 1)) = 0.30
        _CloudSoftness ("How far away and soft the clouds are drawn", Range(1, 6)) = 2.6
        _Veil ("Air over the clouds (alpha: how thick)", Color) = (0.47, 0.35, 0.31, 0.30)
        _CloudRelief ("Relief under the low star", Range(0, 8)) = 3.2
        _Drift ("How far the clouds creep (tiles a second)", Float) = 0.00012
        [HDR] _Haze ("Haze on the horizon", Color) = (1.15, 0.60, 0.30, 1)
        _HazeHeight ("Haze height (planet radii)", Float) = 0.0026

        [Header(Rings)]
        _RingAxis ("Ring axis", Vector) = (0.1002, 0.8568, -0.5058, 0)
        _RingInner ("Ring inner edge (planet radii)", Float) = 1.648
        _RingOuter ("Ring outer edge (planet radii)", Float) = 1.676
        _RingColor ("Rings (alpha: how solid)", Color) = (0.82, 0.73, 0.63, 0.55)

        [Header(Stars)]
        _SkyColor ("Space", Color) = (0.008, 0.009, 0.02, 1)
        _StarsBrightness ("Stars", Range(0, 4)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Squadra/Visuals/Shaders/SquadraNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _StarDirection;
                half4 _StarColor;
                float _StarSize;
                half _StarGlow;
                float4 _PlanetCentre;
                float _PlanetRadius;
                float4 _BandAxis;
                float4 _SunDirection;
                half4 _Cream;
                half4 _Tan;
                half4 _Umber;
                half4 _Night;
                half _CloudBrightness;
                float4 _CloudTile;
                float4 _CloudShift;
                half _CloudFine;
                half _CloudSoftness;
                half4 _Veil;
                half _CloudRelief;
                float _Drift;
                half4 _Haze;
                float _HazeHeight;
                float4 _RingAxis;
                float _RingInner;
                float _RingOuter;
                half4 _RingColor;
                half4 _SkyColor;
                half _StarsBrightness;
            CBUFFER_END

            TEXTURE2D(_Clouds);
            SAMPLER(sampler_Clouds);
            float4 _Clouds_TexelSize;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = TransformObjectToWorldDir(input.positionOS.xyz, false);
                return output;
            }

            // The clouds at a point, crept along the wind there. Two copies half a turn apart take over from each other
            // while the other one starts again, so they never tear however long it runs.
            float2 Creeping(float2 uv, float2 dx, float2 dy, out float2 wind)
            {
                wind = SAMPLE_TEXTURE2D_GRAD(_Clouds, sampler_Clouds, uv, dx, dy).ba * 2.0 - 1.0;
                const float turnSeconds = 90.0;
                float2 turn = frac(_Time.y / turnSeconds + float2(0.0, 0.5));
                float2 way = wind * _Drift * turnSeconds;
                float2 a = SAMPLE_TEXTURE2D_GRAD(_Clouds, sampler_Clouds, uv - way * (turn.x - 0.5), dx, dy).rg;
                float2 b = SAMPLE_TEXTURE2D_GRAD(_Clouds, sampler_Clouds, uv - way * (turn.y - 0.5), dx, dy).rg;
                return lerp(a, b, abs(turn.x * 2.0 - 1.0));
            }

            half3 PlanetColor(float3 normal, float3 ray)
            {
                float3 axis = normalize(_BandAxis.xyz);
                float3 side = normalize(cross(axis, float3(0.0, 1.0, 0.0)));
                float3 top = cross(side, axis);
                // Along the bands and across them, in radians from the point under the base.
                float2 p = float2(atan2(dot(normal, side), dot(normal, top)), asin(clamp(dot(normal, axis), -1.0, 1.0)));
                float2 px = ddx(p) * _CloudSoftness;
                float2 py = ddy(p) * _CloudSoftness;

                float large = _CloudTile.x;
                float small = _CloudTile.y;
                float2 wind;
                float2 broad = Creeping(p / large + _CloudShift.xy, px / large, py / large, wind);
                float2 none;
                float2 bent = p / small + wind.yx * float2(0.08, 0.35) + broad.r * float2(0.0, 0.5);
                float2 near = Creeping(bent, px / small, py / small, none);
                float tone = saturate(broad.r + (near.r - 0.5) * _CloudFine);

                // Which way the height rises toward the star, over a step no smaller than a pixel.
                float3 sunWay = normalize(_SunDirection.xyz);
                float2 toSun = normalize(float2(dot(sunWay, side), dot(sunWay, axis)));
                float seen = max(length(px), length(py));
                float stepLarge = max(seen / large, 1.5 * _Clouds_TexelSize.x);
                float stepSmall = max(seen / small, 1.5 * _Clouds_TexelSize.x);
                float higher = SAMPLE_TEXTURE2D_GRAD(_Clouds, sampler_Clouds, p / large + _CloudShift.xy + toSun * stepLarge, px / large, py / large).g;
                float higherNear = SAMPLE_TEXTURE2D_GRAD(_Clouds, sampler_Clouds, bent + toSun * stepSmall, px / small, py / small).g;
                float2 beside = float2(broad.g - higher, (near.g - higherNear) * _CloudFine);
                float relief = clamp((beside.x + beside.y) * _CloudRelief, -0.45, 0.6);
                half3 cloud = lerp(_Umber.rgb, _Tan.rgb, smoothstep(0.08, 0.5, tone));
                cloud = lerp(cloud, _Cream.rgb, smoothstep(0.5, 0.95, tone));
                cloud *= 1.0 + relief;
                cloud = lerp(cloud, _Veil.rgb, _Veil.a);

                float sun = dot(normal, sunWay);
                float day = smoothstep(-0.10, 0.30, sun);
                half3 color = lerp(_Night.rgb * (0.6 + cloud), cloud * _CloudBrightness, day);

                // The air thickens toward the horizon and takes the star's color there.
                float grazing = 1.0 - saturate(dot(normal, -ray));
                float air = pow(grazing, 14.0);
                float toStar = saturate(dot(ray, normalize(_StarDirection.xyz)));
                half3 haze = _Haze.rgb * (0.12 + 0.88 * pow(toStar, 6.0)) * (0.05 + day);
                return lerp(color, haze, saturate(air * 0.85));
            }

            half3 Stars(float3 ray)
            {
                float3 grid = ray * 150.0;
                float3 cell = floor(grid);
                float3 pick = Hash33(cell);
                float lit = step(0.972, Hash31(cell + 7.7));
                float size = lerp(0.03, 0.10, pick.x * pick.x);
                float distance = length(grid - cell - 0.25 - 0.5 * pick);
                float glow = lit * smoothstep(size * 2.0, 0.0, distance) * lerp(0.25, 1.3, pick.y * pick.y);
                return glow * lerp(half3(1.0, 0.86, 0.72), half3(0.78, 0.88, 1.0), pick.z);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float3 eye = GetCameraPositionWS() - _PlanetCentre.xyz;
                float3 starRay = normalize(_StarDirection.xyz);
                float toStar = dot(ray, starRay);

                float along = dot(eye, ray);
                float3 nearest = eye - ray * along;
                float radius = _PlanetRadius;
                float under = radius * radius - dot(nearest, nearest);
                bool hits = under > 0.0 && along < 0.0;
                float planetAt = hits ? -along - sqrt(under) : 1e9;

                // Worked out for every pixel, so the footprint of the clouds is right along the horizon too.
                float3 surface = eye + ray * min(planetAt, 1e5);
                half3 planet = PlanetColor(normalize(hits ? surface : nearest), ray);

                // How much of the pixel the planet covers, so its horizon is smooth.
                float edge = length(nearest) - radius;
                float covered = along < 0.0 ? saturate(0.5 - edge / max(fwidth(edge), 1e-4)) : 0.0;
                half3 color = planet;
                if (covered < 1.0)
                {
                    color = _SkyColor.rgb + Stars(ray) * _StarsBrightness;
                    // The star's light in the air above the horizon.
                    float height = max(0.0, length(nearest) / radius - 1.0);
                    float air = exp(-height / max(_HazeHeight, 1e-5));
                    color += _Haze.rgb * air * (0.03 + 0.97 * pow(saturate(toStar), 7.0));

                    float disc = smoothstep(cos(radians(_StarSize)), cos(radians(_StarSize * 0.6)), toStar);
                    color += _StarColor.rgb * disc * 6.0;
                    color = lerp(color, planet, covered);
                }

                // The rings, wherever the planet does not hide them, dark where they pass through its shadow.
                float3 axis = normalize(_RingAxis.xyz);
                float slope = dot(ray, axis);
                float ringAt = -dot(eye, axis) / (abs(slope) < 1e-5 ? 1e-5 : slope);
                float3 ringPoint = (eye + ray * ringAt) / radius;
                float r = length(ringPoint);
                float blur = max(fwidth(r), 1e-5);
                if (ringAt > 0.0 && ringAt < planetAt)
                {
                    float width = _RingOuter - _RingInner;
                    float inside = smoothstep(_RingInner - blur, _RingInner + width * 0.08 + blur, r)
                        * (1.0 - smoothstep(_RingOuter - width * 0.08 - blur, _RingOuter + blur, r));
                    float t = (r - _RingInner) / width;
                    float gap = 1.0 - 0.85 * smoothstep(0.05, 0.0, abs(t - 0.62) - 0.03);
                    float grain = 0.6 + 0.4 * ValueNoise2(float2(t * 14.0, 3.0));
                    float3 sun = normalize(_SunDirection.xyz);
                    float behind = -dot(ringPoint, sun);
                    float clear = behind > 0.0 ? smoothstep(0.98, 1.03, length(ringPoint + sun * behind)) : 1.0;
                    float solid = inside * gap * grain * _RingColor.a;
                    color = lerp(color, _RingColor.rgb * (0.08 + 0.5 * clear), solid);
                }

                // The glow round the star lies over everything, as in the eye.
                float near = saturate(toStar);
                half glow = pow(near, 900.0) * 1.7 + pow(near, 90.0) * 0.34 + pow(near, 16.0) * 0.045;
                color += _StarColor.rgb * glow * _StarGlow;
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
