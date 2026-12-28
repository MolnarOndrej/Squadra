// Fine dust and flakes of ice between the camera and the base (StarDust.cs): points of light that drift slowly, all one
// way, through a box they never leave, and turn over even more slowly. Dust throws the light on almost straight, so it shines toward the
// star and is lost everywhere else. Every quad's corners are moved here. No flake gets smaller than about a pixel, it
// gets fainter instead; and none shows close to the eye, where it would look like a small moon, or before the planet's
// clouds, where it would look like a star shining through them.
Shader "Squadra/StarDust"
{
    Properties
    {
        [HDR] _Color ("Color, straight toward the star", Color) = (20, 14.5, 10, 1)
        _Sizes ("Radius: least and most", Vector) = (0.004, 0.011, 0, 0)
        _Drift ("Drift (units a second)", Vector) = (0.055, -0.010, -0.030, 0)
        _Sway ("How far they sway", Float) = 0.18
        _Forward ("How narrowly it shines toward the star", Range(0, 0.95)) = 0.62
        _Aside ("What is left of it away from the star", Range(0, 0.2)) = 0.02
        _Steady ("What a flake shines between its glints", Range(0, 1)) = 0.34
        _Near ("How far away the first ones show, and the first in full", Vector) = (5, 12, 0, 0)
        [HideInInspector] _StarDirection ("Toward the star", Vector) = (-0.422, -0.168, 0.898, 0)
        [HideInInspector] _Planet ("Planet: its centre, its radius", Vector) = (-754.4, -6133.8, -25.4, 6000)
        [HideInInspector] _Box ("The box they drift through", Vector) = (40, 18, 44, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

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
                half4 _Color;
                float4 _Sizes;
                float4 _Drift;
                float4 _StarDirection;
                float4 _Planet;
                float4 _Box;
                float _Sway;
                float _Forward;
                float _Aside;
                float _Steady;
                float4 _Near;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 corner : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 disc : TEXCOORD0;
                nointerpolation half3 light : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float number = input.corner.z;
                float3 own = Hash33(float3(number, 3.1, 17.7));
                float3 other = Hash33(float3(number, 11.3, 5.9));
                float3 share = frac(own + _Drift.xyz * (0.7 + 0.6 * other.x) * _Time.y / _Box.xyz);
                float3 position = TransformObjectToWorld((share - 0.5) * _Box.xyz)
                    + _Sway * sin(_Time.y * (0.05 + 0.09 * other) + own.zxy * TWO_PI);
                // It comes and goes at the walls of the box, where it starts over on the far side.
                float3 inside = saturate(min(share, 1.0 - share) * 9.0);

                float3 eye = GetCameraPositionWS();
                float away = distance(eye, position);
                float3 way = (position - eye) / away;
                float forward = _Forward;
                float toward = max(1.0 + forward * forward - 2.0 * forward * dot(way, _StarDirection.xyz), 1e-4);
                float shines = pow((1.0 - forward) * (1.0 - forward) / toward, 1.5) + _Aside;

                // Lost before the planet, and back a little way above its horizon.
                float3 fromPlanet = eye - _Planet.xyz;
                float along = min(0.0, dot(fromPlanet, way));
                shines *= smoothstep(1.0, 1.008, length(fromPlanet - way * along) / _Planet.w);

                // A flake turns over in ten to forty seconds and flashes up gently as it faces the star.
                float turned = cos(_Time.y * lerp(0.08, 0.30, other.y) + other.z * TWO_PI);
                float glint = _Steady + (1.0 - _Steady) * pow(abs(turned), 14.0);

                float size = lerp(_Sizes.x, _Sizes.y, own.x * own.x);
                float pixel = 2.0 * away / (_ScreenParams.y * abs(UNITY_MATRIX_P._m11));
                float radius = max(size, 1.15 * pixel);
                // The same light over a larger disc.
                float spread = size * size / (radius * radius);
                output.light = _Color.rgb * (shines * glint * spread * inside.x * inside.y * inside.z * smoothstep(_Near.x, _Near.y, away));

                float3 right = normalize(cross(float3(0, 1, 0), way));
                position += (right * input.corner.x + cross(way, right) * input.corner.y) * radius;
                output.positionCS = TransformWorldToHClip(position);
                output.disc = input.corner.xy;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half inner = saturate(1.0 - length(input.disc));
                return half4(input.light * (inner * inner * 2.0), 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
