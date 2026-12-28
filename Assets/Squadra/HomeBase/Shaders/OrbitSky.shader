// The sky round the base of operations, high over Aureole: a low warm star with its glow, the planet's cloud bands far
// below with the air standing in layers on its horizon, its rings sweeping across the upper right, two small moons, and
// behind them the stars with a faint river of the galaxy. Drawn as the scene's skybox, wherever nothing of the base
// covers it, and worked out for each pixel from where the eye stands: the planet is a true ball (_PlanetCentre,
// _PlanetRadius, in the scene's units), so its horizon stays smooth and it shifts rightly as the camera flies.
//
// The clouds are pictures of simulated weather (Art/HomeBase/clouds.py) in Aureole's colors, with the low star's light and
// the shadows of high clouds already in them: one of the bands, one of the Great Storm, and one that tiles much smaller
// for what is near. All are carried by one steady wind, which is a formula (Wind): jets that alternate across the bands,
// and among them the storm, which the base keeps its station over. What moves therefore always moves like what is beside
// it, and slowly, for the planet is huge. The bands, the storm and the horizon keep their places; only the clouds in them
// travel. The rings turn as slowly, which hardly shows but in the few spokes of dust over them.
//
// The light on clouds, rings and moons comes from about the star's side, but each from where it looks best.
Shader "Squadra/OrbitSky"
{
    Properties
    {
        [Header(Star)]
        _StarDirection ("Toward the star", Vector) = (-0.422, -0.168, 0.898, 0)
        [HDR] _StarColor ("Star", Color) = (1, 0.46, 0.17, 1)
        _StarSize ("Star size (degrees)", Float) = 0.44
        [HDR] _StarDisc ("The star's own disc", Color) = (8, 6.9, 5.3, 1)
        _StarGlow ("Star glow", Range(0, 2)) = 0.8

        [Header(Planet)]
        _PlanetCentre ("Planet centre", Vector) = (-754.4, -6133.8, -25.4, 0)
        _PlanetRadius ("Planet radius", Float) = 6000
        _BandAxis ("Axis the bands run round", Vector) = (0.5, 0.1, 0.86, 0)
        _SunDirection ("Light on the clouds comes from", Vector) = (-0.97, 0.20, 0.2, 0)
        _Dusk ("Where the light on the clouds runs out, where it is full, how blue the last of it is", Vector) = (-0.08, 0.33, 0.40, 0)
        _Cream ("Bright bands", Color) = (0.95, 0.82, 0.67, 1)
        _Rose ("Middle tones of some bands and of the storm", Color) = (0.73, 0.48, 0.36, 1)
        _Amber ("Middle tones of the other bands", Color) = (0.76, 0.58, 0.41, 1)
        _Umber ("Dark bands", Color) = (0.36, 0.25, 0.20, 1)
        _Gap ("Gray gaps in the clouds", Color) = (0.34, 0.28, 0.25, 1)
        _Slate ("Slopes that see only the sky, and the last light", Color) = (0.13, 0.28, 0.45, 1)
        _Night ("Night side", Color) = (0.020, 0.030, 0.060, 1)
        _CloudBrightness ("Cloud brightness", Range(0, 2)) = 0.72
        [NoScaleOffset] _Clouds ("The bands: tone (r), color (g), light (b), height (a)", 2D) = "grey" {}
        [NoScaleOffset] _Storm ("The Great Storm, drawn four times: the same", 2D) = "grey" {}
        [NoScaleOffset] _CloudsFine ("The same up close: tone (r), height (g), light (b)", 2D) = "grey" {}
        _CloudTile ("One tile of clouds (radians): the large, the fine", Vector) = (0.24, 0.040, 0, 0)
        _CloudFine ("How much the fine clouds show: in the tone, in the light", Vector) = (0.154, 0.50, 0, 0)
        _CloudSoftness ("How soft the clouds are drawn", Range(0.5, 4)) = 1.0
        _StormPlace ("The Great Storm: its middle (radians, along and across the bands), its reach along and across", Vector) = (-0.0425, 0.2085, 0.021, 0.0135)
        _Wind ("Wind: the jets' speed (radians a second), half the width of a jet (radians), the storm's speed, seconds a cloud lasts", Vector) = (0.000038, 0.06, 0.0000608, 300)

        [Header(Light and air)]
        _Veil ("Air over the clouds (alpha: how thick)", Color) = (0.62, 0.44, 0.39, 0.12)
        _CloudRelief ("Relief under the low star", Range(0, 2)) = 1.0
        [HDR] _Haze ("Haze on the horizon", Color) = (1.15, 0.60, 0.30, 1)
        _HazeHeight ("Haze height (planet radii)", Float) = 0.0026
        _LimbFire ("How the horizon burns under the star", Range(0, 4)) = 1.3
        _HazeReach ("How soon the haze thins out away from the horizon", Range(2, 20)) = 7
        _HazeCool ("Haze far from the star", Color) = (0.055, 0.085, 0.15, 1)
        _MoonShadow ("The moon's shadow on the clouds: along and across the bands (radians), radius, how dark", Vector) = (0.012, 0.268, 0.0026, 0.55)

        [Header(Night side)]
        [HDR] _Lightning ("Lightning deep in the clouds", Color) = (0.22, 0.25, 0.40, 1)
        [HDR] _Aurora ("Aurora, low", Color) = (0.045, 0.17, 0.15, 1)
        [HDR] _AuroraTop ("Aurora, high", Color) = (0.045, 0.045, 0.12, 1)
        _AuroraPlace ("Aurora: middle (radians round from ahead), half its width, height (planet radii)", Vector) = (0.40, 0.27, 0.0036, 0)

        [Header(Rings)]
        _RingAxis ("Ring axis", Vector) = (0.3274, 0.5686, -0.7546, 0)
        _RingInner ("Ring inner edge (planet radii)", Float) = 1.3
        _RingOuter ("Ring outer edge (planet radii)", Float) = 1.452
        _RingColor ("Rings (alpha: how solid)", Color) = (0.92, 0.80, 0.66, 0.85)
        _RingSun ("Light on the rings comes from", Vector) = (-0.915, -0.174, -0.365, 0)
        _RingLight ("Rings: in the light, lit through from behind, in the planet's shadow", Vector) = (0.36, 2.4, 0.016, 0)
        _RingTurn ("Rings: how fast they turn (radians a second), how much the spokes show, how many there may be, seconds one lasts", Vector) = (0.0003, 0.30, 60, 200)

        [Header(Moons)]
        _Moon ("Moon: toward it, radius (degrees)", Vector) = (0.2842, -0.1888, 0.94, 0.72)
        _SmallMoon ("Small moon: toward it, radius (degrees)", Vector) = (0.0925, -0.0885, 0.9918, 0.2)
        _MoonColor ("Moons", Color) = (0.74, 0.68, 0.61, 1)
        _MoonShine ("What Aureole's clouds throw on the moons' night side", Color) = (0.24, 0.17, 0.12, 1)

        [Header(Stars)]
        _SkyColor ("Space", Color) = (0.008, 0.009, 0.02, 1)
        _StarsBrightness ("Stars", Range(0, 4)) = 1
        _RiverAxis ("Axis the river of the galaxy runs round", Vector) = (0.83, 0.42, -0.10, 0)
        _RiverColor ("River of the galaxy (alpha: how wide)", Color) = (0.105, 0.095, 0.125, 0.16)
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
                half4 _StarDisc;
                half _StarGlow;
                float4 _PlanetCentre;
                float _PlanetRadius;
                float4 _BandAxis;
                float4 _SunDirection;
                float4 _Dusk;
                half4 _Cream;
                half4 _Rose;
                half4 _Amber;
                half4 _Umber;
                half4 _Gap;
                half4 _Slate;
                half4 _Night;
                half _CloudBrightness;
                float4 _CloudTile;
                float4 _CloudFine;
                half _CloudSoftness;
                float4 _StormPlace;
                float4 _Wind;
                half4 _Veil;
                half _CloudRelief;
                half4 _Haze;
                float _HazeHeight;
                half _LimbFire;
                half _HazeReach;
                half4 _HazeCool;
                float4 _MoonShadow;
                half4 _Lightning;
                half4 _Aurora;
                half4 _AuroraTop;
                float4 _AuroraPlace;
                float4 _RingAxis;
                float _RingInner;
                float _RingOuter;
                half4 _RingColor;
                float4 _RingSun;
                half4 _RingLight;
                float4 _RingTurn;
                float4 _Moon;
                float4 _SmallMoon;
                half4 _MoonColor;
                half4 _MoonShine;
                half4 _SkyColor;
                half _StarsBrightness;
                float4 _RiverAxis;
                half4 _RiverColor;
            CBUFFER_END

            TEXTURE2D(_Clouds);
            SAMPLER(sampler_Clouds);
            TEXTURE2D(_Storm);
            TEXTURE2D(_CloudsFine);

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

            float Bell(float x)
            {
                return exp(-x * x);
            }

            // Smooth noise along a line.
            float Strand(float x)
            {
                float first = floor(x);
                float on = frac(x);
                return lerp(Hash21(float2(first, 11.0)), Hash21(float2(first + 1.0, 11.0)), on * on * (3.0 - 2.0 * on));
            }

            // The wind over the clouds at a place given from the storm's middle, in radians a second: jets that blow one way
            // and the other across the bands, and the storm, which turns as the jets beside it push it and has died away
            // where they are fastest. One smooth field without an edge anywhere; clouds.py draws the clouds by the same one.
            float2 Wind(float2 q)
            {
                float2 away = q / _StormPlace.zw;
                float square = dot(away, away);
                float turning = _Wind.z * square * exp(1.0 - square * sqrt(square));
                return float2(_Wind.x * sin(PI * q.y / _Wind.y) + turning * away.y, -turning * away.x * _StormPlace.w / _StormPlace.z);
            }

            // What a point of the clouds is like, the light and the grain given from their middle.
            struct Cloud
            {
                float tone;
                float grain;
                float hue;
                float light;
                float height;
            };

            // The clouds of one <sky> that came to a place with the wind. The whole part of <life> counts their lives, the rest
            // is how far they are in this one, from which follows where they were in the middle of it, when they looked as they
            // are drawn. In each life they are taken from another place along the bands, and from the next of four drawings of
            // the storm, so the sky doesn't repeat itself.
            Cloud CloudAt(float2 q, float life, float sky, float2 dx, float2 dy)
            {
                float seconds = (frac(life) - 0.5) * _Wind.w;
                q -= seconds * Wind(q - 0.5 * seconds * Wind(q));
                float3 pick = Hash33(float3(fmod(floor(life), 512.0), sky, 9.0));

                half4 broad = SAMPLE_TEXTURE2D_GRAD(_Clouds, sampler_Clouds, q / _CloudTile.x + float2(pick.x, 0.5), dx / _CloudTile.x, dy / _CloudTile.x);
                float2 away = q / _StormPlace.zw;
                float stormy = smoothstep(1.95, 1.55, length(away));
                if (stormy > 0.0)
                {
                    // Four drawings, two by two, each as far as STORM_REACHES (2.2) to every side.
                    float turn = fmod(floor(life) * 2.0 + sky, 4.0);
                    float2 which = float2(fmod(turn, 2.0), floor(turn * 0.5));
                    float2 scale = 0.25 / (2.2 * _StormPlace.zw);
                    broad = lerp(broad, SAMPLE_TEXTURE2D_GRAD(_Storm, sampler_Clouds, away / 8.8 + 0.25 + 0.5 * which, dx * scale, dy * scale), stormy);
                }

                half4 fine = SAMPLE_TEXTURE2D_GRAD(_CloudsFine, sampler_Clouds, q / _CloudTile.y + pick.zx, dx / _CloudTile.y, dy / _CloudTile.y);
                Cloud cloud;
                cloud.tone = broad.r;
                cloud.grain = (fine.r - 0.5) * _CloudFine.x;
                cloud.hue = broad.g;
                cloud.light = broad.b - 0.5 + (fine.b - 0.5) * _CloudFine.y;
                cloud.height = 0.5 * (broad.a + fine.g);
                return cloud;
            }

            // The clouds as the wind has carried them. It would draw them out into threads for ever, so each lasts for some
            // minutes only: there are two skies, half a life apart, and while one fades the other comes up in its place, its
            // highest clouds first. So clouds form and dissolve one by one instead of the whole sky fading.
            Cloud CarriedClouds(float2 q, float2 dx, float2 dy)
            {
                // Each region is at another point of it, so that at any time only some of the clouds change. This may differ
                // but slowly along the wind, or the clouds would seem to run faster or slower than it.
                float life = _Time.y / _Wind.w + 5.0 * q.x + 6.0 * q.y + 0.3 * ValueNoise2(q * 12.0 + 40.0) + 16.0;
                Cloud one = CloudAt(q, life, 1.0, dx, dy);
                Cloud other = CloudAt(q, life + 0.5, 2.0, dx, dy);
                float lead = 1.0 - 2.0 * abs(frac(life) * 2.0 - 1.0) + 0.6 * (one.height - other.height);
                float share = smoothstep(-0.4, 0.4, lead);
                one.tone = lerp(other.tone, one.tone, share);
                one.hue = lerp(other.hue, one.hue, share);
                one.height = lerp(other.height, one.height, share);
                // What is small has nothing in common in the two and would wash out half way, so it keeps its strength.
                float kept = rsqrt(share * share + (1.0 - share) * (1.0 - share));
                one.grain = lerp(other.grain, one.grain, share) * kept;
                one.light = lerp(other.light, one.light, share) * kept;
                return one;
            }

            // The colors of the clouds: umber where they are dark, rose or amber where they are half bright, cream where they
            // are bright, and gray in the few gaps.
            half3 CloudColor(float tone, float hue)
            {
                float gap = smoothstep(0.26, 0.06, hue);
                half3 middle = lerp(lerp(_Rose.rgb, _Amber.rgb, smoothstep(0.36, 0.72, hue)), _Gap.rgb * 1.35, gap);
                half3 dark = lerp(_Umber.rgb, _Gap.rgb, gap);
                return lerp(lerp(dark, middle, smoothstep(0.06, 0.52, tone)), _Cream.rgb, smoothstep(0.44, 1.00, tone));
            }

            // Lightning deep in the clouds: in every region a few strokes close upon each other, a minute or two apart, each
            // swelling up and sinking away softly, never harsh.
            float Lightning(float2 q)
            {
                float2 cell = floor(q / 0.045);
                float3 pick = Hash33(float3(cell, 17.0));
                float seconds = lerp(70.0, 150.0, pick.x);
                float turn = _Time.y / seconds + pick.y;
                float since = frac(turn) * seconds;
                if (since > 4.0) return 0.0;
                float3 now = Hash33(float3(pick.xy * 91.0, fmod(floor(turn), 512.0)));
                float2 spot = (q / 0.045 - cell - 0.3 - 0.4 * now.xy) * 7.0;
                float light = 0.0;
                [unroll]
                for (int i = 0; i < 3; i++)
                {
                    float after = since - (i + now.x) * lerp(0.35, 0.75, now.y) * i;
                    if (after > 0.0) light += lerp(1.0, 0.45, frac(now.z * 7.0 + i * 0.37)) * smoothstep(0.0, 0.15, after) * exp(-after * 2.6);
                }

                return light * exp(-dot(spot, spot));
            }

            // The clouds under a point of the planet. How far they reach across a pixel is worked out even where none are
            // shown, so it is right for the last ones along the horizon too.
            half3 PlanetColor(float3 normal, float3 ray, bool shown)
            {
                float3 axis = normalize(_BandAxis.xyz);
                float3 side = normalize(cross(axis, float3(0.0, 1.0, 0.0)));
                float3 top = cross(side, axis);
                // Along the bands and across them, in radians.
                float2 p = float2(atan2(dot(normal, side), dot(normal, top)), asin(clamp(dot(normal, axis), -1.0, 1.0)));
                float2 px = ddx(p) * _CloudSoftness;
                float2 py = ddy(p) * _CloudSoftness;
                if (!shown) return 0.0;

                float2 q = p - _StormPlace.xy;
                Cloud cloud = CarriedClouds(q, px, py);
                half3 color = CloudColor(cloud.tone + cloud.grain, cloud.hue);

                // Slopes turned away from the star see only the sky, and are a little cooler as well as darker.
                float relief = clamp(cloud.light * 2.0, -1.0, 1.0) * _CloudRelief;
                half3 shaded = lerp(color * 0.34, _Slate.rgb * 0.45, 0.22);
                color = relief > 0.0 ? color * (1.0 + 0.5 * relief) : lerp(color, shaded, saturate(-relief));
                color = lerp(color, _Veil.rgb, _Veil.a);

                float sun = dot(normal, normalize(_SunDirection.xyz));
                float day = smoothstep(_Dusk.x, _Dusk.y, sun);
                // The last light is cool as well.
                half3 blue = dot(color, half3(0.3, 0.5, 0.2)) * _Slate.rgb * 3.4;
                color = lerp(color, blue, _Dusk.z * (1.0 - smoothstep(0.0, 0.55, day)));
                float dark = smoothstep(0.15, 0.03, day);
                // One moon throws its small soft shadow on them, drawn long by the low light.
                float2 fromMoon = (p - _MoonShadow.xy) / _MoonShadow.z;
                fromMoon.x *= 0.72;
                day *= 1.0 - _MoonShadow.w * smoothstep(1.35, 0.55, length(fromMoon));
                color = lerp(_Night.rgb * (0.6 + color), color * _CloudBrightness, day);
                if (dark > 0.0) color += _Lightning.rgb * Lightning(q) * dark * (0.35 + 1.3 * cloud.height);

                // The air thickens toward the horizon and takes the star's color there.
                float grazing = 1.0 - saturate(dot(normal, -ray));
                float air = pow(grazing, _HazeReach);
                float toStarSky = saturate(dot(ray, normalize(_StarDirection.xyz)));
                half3 haze = _Haze.rgb * (0.12 + 0.88 * pow(toStarSky, 6.0)) * (0.05 + day);
                haze += _HazeCool.rgb * (1.0 - toStarSky);
                return lerp(color, haze, saturate(air * 0.9));
            }

            // Stars of one size of cell, seen as round points however large a pixel is (in radians): a star smaller than
            // a pixel is spread over it and dimmed, so it doesn't twinkle as the camera sways. A few are bright, most are
            // not, and their colors run from ember through white to blue.
            half3 Stars(float3 ray, float cells, float share, float size, float pixel)
            {
                float3 cell = floor(ray * cells);
                if (Hash31(cell + 7.7) > share) return 0.0;
                float3 pick = Hash33(cell);
                float3 middle = cell + 0.25 + 0.5 * pick;
                float far = length(middle);
                // Stars whose cell the sky only brushes would be cut off at its edge.
                if (abs(far - cells) > 0.3) return 0.0;
                float bright = Hash31(cell + 31.3);
                bright *= bright;
                bright = 0.10 + 2.4 * bright * bright * bright;
                float seen = max(size, 0.62 * pixel);
                float away = length(ray - middle / far) / seen;
                half3 color = lerp(half3(1.0, 0.56, 0.32), half3(1.0, 0.92, 0.80), smoothstep(0.0, 0.4, pick.z));
                color = lerp(color, half3(0.55, 0.72, 1.0), smoothstep(0.55, 1.0, pick.z));
                return color * bright * (size * size) / (seen * seen) * (exp(-away * away) + 0.02 * exp(-away * 0.8) * bright);
            }

            // A ball in the sky with the star's light on its rim. On the rest of it lies a little warm light from the planet
            // (toPlanet), most on the side that faces it, so it is never darker than the sky behind.
            void DrawMoon(inout half3 color, float3 ray, float4 moon, float3 sun, float3 toPlanet, float pixel)
            {
                float3 way = normalize(moon.xyz);
                float radius = radians(moon.w);
                float along = dot(ray, way);
                if (along < cos(radius * 1.3)) return;
                float3 off = (ray - way * along) / radius;
                float out2 = dot(off, off);
                float covers = saturate((1.0 - sqrt(out2)) * radius / pixel + 0.5);
                float3 normal = off - way * sqrt(saturate(1.0 - out2));
                float ground = ValueNoise3(normal * 5.0 + moon.w * 40.0) * 0.6 + ValueNoise3(normal * 13.0) * 0.4;
                // Hills and craters fray the edge of the light.
                float lit = smoothstep(0.0, 0.30, dot(normal, sun) + (ground - 0.5) * 0.12);
                half3 shine = _MoonShine.rgb * smoothstep(-1.3, 1.0, dot(normal, toPlanet));
                color = lerp(color, (_MoonColor.rgb * lit + shine) * (0.75 + 0.6 * ground) + _SkyColor.rgb, covers);
            }

            // How much matter the rings hold at a distance from the planet, from 0 at their inner edge to 1 at their outer
            // one: a thin inner ring, a dense one, a wide gap, a fainter one with a hairline gap, and a single thread
            // outside. All of them are hundreds of fine bands; the ones finer than a pixel fade out instead of flickering.
            float RingMatter(float t, float pixel)
            {
                float bands = 0.5;
                float often = 13.0;
                float much = 0.66;
                [unroll]
                for (int i = 0; i < 6; i++)
                {
                    bands += (Strand(t * often + 3.7 * i) - 0.5) * much * saturate(1.7 - 2.0 * often * pixel);
                    often *= 2.17;
                    much *= 0.93;
                }

                bands = saturate(bands);
                float p = pixel;
                float inner = smoothstep(0.0, 0.10 + p, t) * (1.0 - smoothstep(0.205 - p, 0.205 + p, t));
                float dense = smoothstep(0.205 - p, 0.215 + p, t) * (1.0 - smoothstep(0.615 - p, 0.62 + p, t));
                float outer = smoothstep(0.70 - p, 0.705 + p, t) * (1.0 - smoothstep(0.965 - p, 0.97 + p, t));
                float hairline = smoothstep(0.0035 + p, 0.0025, abs(t - 0.885));
                float thread = Bell((t - 1.045) / (0.004 + p));
                return inner * (0.06 + 0.34 * bands) + dense * (0.34 + 0.66 * bands)
                    + outer * (0.22 + 0.45 * bands) * (1.0 - 0.9 * hairline)
                    + smoothstep(0.62, 0.63, t) * smoothstep(0.70, 0.69, t) * 0.10 * bands + thread * 0.3;
            }

            // Spokes: fine dust that floats over the dense ring in faint streaks across it and turns with it. Each comes up,
            // leans over as its inner end runs ahead, and fades away within some minutes.
            float Spokes(float t, float turned)
            {
                float place = (turned - _RingTurn.x * _Time.y) * _RingTurn.z / TWO_PI;
                float slot = floor(place);
                float life = _Time.y / _RingTurn.w + Hash21(float2(slot, 7.0));
                float age = frac(life);
                float3 pick = Hash33(float3(slot, fmod(floor(life), 512.0), 3.0));
                float lean = (t - 0.4) * (0.35 + 0.9 * age);
                float beside = (place - slot - 0.35 - 0.3 * pick.x + lean) / lerp(0.05, 0.13, pick.y);
                float reach = smoothstep(0.24, 0.32, t) * smoothstep(lerp(0.48, 0.60, pick.z), 0.42, t);
                return Bell(beside) * reach * sin(PI * age) * step(0.35, pick.z);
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

                // How much of the pixel the planet covers, so its horizon is smooth.
                float edge = length(nearest) - radius;
                float covered = along < 0.0 ? saturate(0.5 - edge / max(fwidth(edge), 1e-4)) : 0.0;
                float3 surface = eye + ray * min(planetAt, 1e5);
                half3 planet = PlanetColor(normalize(hits ? surface : nearest), ray, covered > 0.0);
                float pixel = max(length(fwidth(ray)) * 0.7, 1e-6);
                half3 color = planet;
                if (covered < 1.0)
                {
                    // The river of the galaxy: a faint band of light too far for single stars, torn by dark clouds.
                    float across = dot(ray, normalize(_RiverAxis.xyz)) / _RiverColor.a;
                    float river = Bell(across);
                    if (river > 0.02)
                    {
                        float clumps = Fbm3Lite(ray * 9.0);
                        float lanes = smoothstep(0.50, 0.68, Fbm3Lite(ray * 14.0 + 5.0)) * exp(-across * across * 5.0);
                        river *= smoothstep(0.25, 0.85, clumps) * (1.0 - 0.85 * lanes);
                    }

                    half3 stars = Stars(ray, 62.0, 0.05, 0.00042, pixel) * 2.2
                        + Stars(ray, 190.0, 0.05 + 0.10 * river, 0.00030, pixel) * 0.9
                        + Stars(ray, 420.0, 0.05 + 0.45 * river, 0.00022, pixel) * 0.45;
                    // The air above the horizon, and the glare round the star, drown them.
                    // How high over the clouds the ray passes. One that leads away from the planet is lowest at the eye:
                    // its nearest point lies behind, and would raise a second horizon upside down.
                    float height = max(0.0, length(along < 0.0 ? nearest : eye) / radius - 1.0);
                    float nearStar = saturate(toStar);
                    half dark = smoothstep(0.0, 0.02, height) * (1.0 - 0.9 * smoothstep(0.75, 0.97, nearStar));
                    color = _SkyColor.rgb + (stars * _StarsBrightness + _RiverColor.rgb * river) * dark;

                    // The star's light in the air above the horizon. It scatters most of it onward, so the horizon burns
                    // brightest right under the star, and turns blue and thin away from it. Finer layers of haze float
                    // above the thick one.
                    float up = height / max(_HazeHeight, 1e-5);
                    float beside = dot(ray, float3(23.0, 0.0, 0.0));
                    float wavy = up + (Strand(beside) - 0.5) * 0.16;
                    float air = exp(-up);
                    float layers = 0.15 * Bell((wavy - 2.0) / 0.22) + 0.09 * Bell((wavy - 2.9) / 0.25) + 0.045 * Bell((wavy - 4.0) / 0.32);
                    color += _Haze.rgb * (air * (0.02 + 0.98 * pow(nearStar, 7.0) + _LimbFire * pow(nearStar, 60.0)) + layers * pow(nearStar, 14.0) * 1.3);
                    color += _HazeCool.rgb * (exp(-up * 0.8) + layers * 2.0) * (1.0 - nearStar * nearStar);

                    // A thin curtain of light stands on the dark horizon, in slow folds.
                    float turned = atan2(ray.x, ray.z) - _AuroraPlace.x;
                    float middle = saturate(1.0 - turned * turned / (_AuroraPlace.y * _AuroraPlace.y));
                    float tall = height / _AuroraPlace.z;
                    if (middle > 0.0 && tall < 6.0)
                    {
                        float fold = ValueNoise2(float2(turned * 13.0 + _Time.y * 0.004, _Time.y * 0.007));
                        float rays = ValueNoise2(float2(turned * 150.0 + fold * 6.0, _Time.y * 0.02));
                        float reach = 0.45 + 1.1 * fold;
                        float curtain = smoothstep(0.05, 0.35, tall) * exp(-tall / reach) * (0.55 + 0.45 * rays);
                        color += lerp(_Aurora.rgb, _AuroraTop.rgb, saturate(tall / 2.4)) * curtain * middle * middle * (0.25 + 0.75 * fold);
                    }

                    float3 moonSun = normalize(starRay + float3(-0.55, 0.0, 0.0));
                    float3 toPlanet = -normalize(eye);
                    DrawMoon(color, ray, _Moon, moonSun, toPlanet, pixel);
                    DrawMoon(color, ray, _SmallMoon, moonSun, toPlanet, pixel);

                    // A ball of glowing gas: white hot in the middle, without a hard edge.
                    float fromStar = length(ray - starRay) / radians(_StarSize);
                    color += _StarDisc.rgb * exp(-2.1 * fromStar * fromStar * fromStar);
                    color = lerp(color, planet, covered);
                }

                // The rings, wherever the planet does not hide them.
                float3 axis = normalize(_RingAxis.xyz);
                float slope = dot(ray, axis);
                float ringAt = -dot(eye, axis) / (abs(slope) < 1e-5 ? 1e-5 : slope);
                float3 ringPoint = (eye + ray * ringAt) / radius;
                float r = length(ringPoint);
                float t = (r - _RingInner) / (_RingOuter - _RingInner);
                float ringPixel = clamp(fwidth(t), 1e-5, 1.0);
                if (ringAt > 0.0 && ringAt < planetAt && t > -0.01 && t < 1.08)
                {
                    float3 first = normalize(cross(axis, float3(0.0, 0.0, 1.0)));
                    float turned = atan2(dot(ringPoint, cross(axis, first)), dot(ringPoint, first));
                    float matter = RingMatter(t, ringPixel) * (1.0 - _RingTurn.y * Spokes(t, turned));

                    // The planet's shadow falls across them, with an edge the air has turned amber.
                    float3 sun = normalize(_RingSun.xyz);
                    float behind = -dot(ringPoint, sun);
                    float apart = behind > 0.0 ? length(ringPoint + sun * behind) : 2.0;
                    float clear = smoothstep(0.985, 1.035, apart);
                    half3 tint = lerp(half3(1.0, 0.72, 0.46), half3(1.0, 1.0, 1.0), smoothstep(1.0, 1.09, apart));
                    // Toward the star they are lit through: there thin bands shine and dense ones stand dark.
                    float through = pow(saturate(toStar), 5.0);
                    float light = _RingLight.x * matter + _RingLight.y * through * matter * (1.15 - matter);
                    half3 own = lerp(_RingColor.rgb, _RingColor.rgb * half3(0.80, 0.84, 0.98), Strand(t * 9.0 + 1.9));
                    color = color * (1.0 - saturate(matter) * _RingColor.a) + own * (light * clear * tint + _RingLight.z * matter);
                }

                // The glow round the star lies over everything, as in the eye.
                float near = saturate(toStar);
                half glow = pow(near, 900.0) * 1.1 + pow(near, 160.0) * 0.24 + pow(near, 34.0) * 0.10 + pow(near, 9.0) * 0.035;
                color += _StarColor.rgb * glow * _StarGlow;
                // The dark half of the sky has fewer steps of brightness than its soft lights need: a grain too fine to see
                // keeps them from showing as edges.
                color += (Hash21(input.positionCS.xy) - 0.5) * 0.0011;
                color = max(color, 0.0);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
