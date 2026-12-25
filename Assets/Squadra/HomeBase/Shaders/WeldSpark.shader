// The arc of a builder drone's weld: a small bright point with a soft glow, and sparks that come off it white hot, sink
// away from the base in a short, slow bow and cool to orange. Every quad's corners are moved here (WeldSpark.cs): the first
// is the arc, the others are sparks, each thrown out again and again on a new way while the arc burns, and falling on once it is
// out. Nothing gets thinner than about a pixel; it gets fainter instead.
Shader "Squadra/WeldSpark"
{
    Properties
    {
        [HDR] _ArcColor ("The arc", Color) = (6, 6.4, 7.2, 1)
        _ArcSize ("Its glow's radius", Float) = 0.075
        [HDR] _HotColor ("Sparks as they come off", Color) = (4.4, 3.9, 3.2, 1)
        [HDR] _SparkColor ("Sparks as they cool", Color) = (3.2, 1.25, 0.24, 1)
        _SparkSpeed ("How fast they fly, at least and at most", Vector) = (0.14, 0.46, 0, 0)
        _SparkSeconds ("How long they last, at least and at most", Vector) = (0.6, 1.3, 0, 0)
        _SparkFall ("How they sink (units a second, every second)", Vector) = (0, -0.42, 0, 0)
        _SparkLength ("Length, in seconds of their way", Float) = 0.085
        _SparkWidth ("Width", Float) = 0.0055
        [HideInInspector] _Arc ("How brightly it burns", Float) = 1
        [HideInInspector] _Seed ("Seed", Float) = 0
        [HideInInspector] _Since ("Seconds since it lit up and since it went out, and since it last went out and lit up before that", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Moves ("The arc's own way (units a second)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Before ("Where it went out before that, from where it is now", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BeforeMoves ("Its own way then (units a second)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+4" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Squadra/Visuals/Shaders/SquadraNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ArcColor;
                half4 _HotColor;
                half4 _SparkColor;
                float4 _SparkSpeed;
                float4 _SparkSeconds;
                float4 _SparkFall;
                float4 _Since;
                float4 _Moves;
                float4 _Before;
                float4 _BeforeMoves;
                float _ArcSize;
                float _SparkLength;
                float _SparkWidth;
                float _Arc;
                float _Seed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 corner : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                nointerpolation half4 light : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float number = input.corner.z;
                float2 corner = input.corner.xy;
                float3 arc = TransformObjectToWorld(float3(0, 0, 0));
                float3 toEye = normalize(GetCameraPositionWS() - arc);
                float pixel = 2.0 * distance(GetCameraPositionWS(), arc) / (_ScreenParams.y * abs(UNITY_MATRIX_P._m11));
                // A little nearer to the eye than what it burns on.
                float3 position = arc + toEye * 0.02;
                if (number < 0.5)
                {
                    float3 right = normalize(cross(float3(0, 1, 0), toEye));
                    float size = max(_ArcSize, 2.5 * pixel);
                    position += (right * corner.x + cross(toEye, right) * corner.y) * size;
                    // It burns a little unevenly, in the same moment for the whole arc.
                    output.light = half4(_ArcColor.rgb * _Arc * (0.8 + 0.2 * Hash21(float2(floor(_Time.y * 14.0), _Seed))), 0);
                }
                else
                {
                    float2 own = Hash22(float2(number, _Seed));
                    float seconds = lerp(_SparkSeconds.x, _SparkSeconds.y, own.x);
                    float turns = _Time.y / seconds + own.y;
                    float gone = frac(turns);
                    float3 throwing = Hash33(float3(number, _Seed, floor(turns) + 1.0));
                    // All ways, but none back into what it burns on: the arc's front is out of it.
                    float angle = throwing.x * TWO_PI;
                    float3 way = float3(cos(angle), sin(angle), 0.15 + 0.9 * throwing.y);
                    way = normalize(TransformObjectToWorldDir(way, false));
                    float speed = lerp(_SparkSpeed.x, _SparkSpeed.y, throwing.z);
                    float age = gone * seconds;
                    // From where the arc was as it came off, also if it has gone out and lit up again since.
                    float before = age >= _Since.z && age <= _Since.w ? 1.0 : 0.0;
                    position += way * (speed * age) + _SparkFall.xyz * (0.5 * age * age);
                    position += before > 0.5 ? _Before.xyz - _BeforeMoves.xyz * (age - _Since.z) : -_Moves.xyz * max(age - _Since.y, 0.0);
                    float3 flies = way * speed + _SparkFall.xyz * age;
                    float fast = length(flies);
                    flies /= max(fast, 1e-4);
                    float3 across = normalize(cross(flies, toEye));
                    float width = max(_SparkWidth, 0.9 * pixel);
                    float half2 = max(0.5 * _SparkLength * fast, 0.5 * width);
                    position += flies * (corner.x * half2) + across * (corner.y * 0.5 * width);
                    // None that would have come off while the arc was out.
                    half came = age <= _Since.x && age >= _Since.y ? 1.0 : before;
                    half cooled = 1.0 - gone * gone;
                    output.light = half4(lerp(_HotColor.rgb, _SparkColor.rgb, smoothstep(0.05, 0.45, gone)) * (cooled * cooled * came * _SparkWidth / width), 1);
                }

                output.positionCS = TransformWorldToHClip(position);
                output.corner = corner;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half away = saturate(length(input.corner));
                // The arc: a hard point in a soft glow. A spark: bright in front, thin behind.
                half point2 = smoothstep(0.24, 0.05, away) + 0.14 * pow(1.0 - away, 3.0);
                half spark = (1.0 - input.corner.y * input.corner.y) * saturate(0.5 + 0.5 * input.corner.x);
                return half4(input.light.rgb * lerp(point2, spark, input.light.a), 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
