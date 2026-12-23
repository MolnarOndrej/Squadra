// The hologram of a spiral galaxy above Command: two arms wound round a bright heart, made of soft light and points of
// stars, drawn on a flat square and added to what is behind it. HoloGalaxy turns it (_Turn), brightens it (_Boost) and
// says where the campaign's worlds are (_Worlds): those won shine and are joined by a line, the next one pulses.
Shader "Squadra/HoloGalaxy"
{
    Properties
    {
        [HDR] _HeartColor ("Heart", Color) = (1.6, 1.25, 1.05, 1)
        [HDR] _ArmColor ("Arms", Color) = (0.42, 0.5, 1.9, 1)
        [HDR] _RimColor ("Outer arms", Color) = (0.62, 0.28, 1.5, 1)
        [HDR] _WonColor ("Worlds won, and the way between them", Color) = (1.1, 2.0, 3.2, 1)
        [HDR] _NextColor ("The next world", Color) = (4.2, 2.3, 0.7, 1)
        _Winding ("How tightly the arms wind", Float) = 3.1
        _Turn ("Turned by (radians)", Float) = 0
        _Boost ("Brightness", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Squadra/Visuals/Shaders/SquadraNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HeartColor;
                half4 _ArmColor;
                half4 _RimColor;
                half4 _WonColor;
                half4 _NextColor;
                float _Winding;
                float _Turn;
                half _Boost;
            CBUFFER_END

            // Of every world: where it is on the disc, from -1 to 1, and its state: 0 still to come, 1 the next, 2 won.
            #define MOST_WORLDS 16
            float4 _Worlds[MOST_WORLDS];
            int _WorldCount;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            half Points(float2 p, float scale, float few)
            {
                float2 grid = p * scale;
                float2 cell = floor(grid);
                float2 pick = Hash22(cell);
                float lit = step(few, Hash21(cell + 31.7));
                float distance = length(grid - cell - 0.2 - 0.6 * pick);
                return lit * smoothstep(0.22, 0.0, distance) * (0.35 + pick.x);
            }

            half3 Worlds(float2 p)
            {
                half3 sum = 0.0;
                float beat = frac(_Time.y * 0.55);
                for (int i = 0; i < _WorldCount; i++)
                {
                    float4 world = _Worlds[i];
                    float away = length(p - world.xy);
                    half won = world.z > 1.5;
                    half next = world.z > 0.5 && world.z < 1.5;
                    half size = won ? 0.030 : next ? 0.036 : 0.016;
                    half spot = smoothstep(size, size * 0.35, away);
                    half3 color = next ? _NextColor.rgb : won ? _WonColor.rgb : _ArmColor.rgb * 0.9;
                    sum += color * spot;
                    // A ring spreads from the next world.
                    if (next) sum += color * 0.55 * (1.0 - beat) * smoothstep(0.012, 0.0, abs(away - 0.04 - beat * 0.13));
                    // The way on from a world that is won.
                    if (won && i + 1 < _WorldCount)
                    {
                        float2 way = _Worlds[i + 1].xy - world.xy;
                        float along = saturate(dot(p - world.xy, way) / max(dot(way, way), 1e-5));
                        sum += _WonColor.rgb * 0.35 * smoothstep(0.011, 0.002, length(p - world.xy - way * along));
                    }
                }

                return sum;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float r = length(input.uv);
                float edge = smoothstep(1.0, 0.72, r);
                if (edge <= 0.0) return half4(0.0, 0.0, 0.0, 0.0);

                float c = cos(_Turn);
                float s = sin(_Turn);
                float2 p = float2(input.uv.x * c - input.uv.y * s, input.uv.x * s + input.uv.y * c);
                float angle = atan2(p.y, p.x) + log(max(r, 0.02)) * _Winding;
                float cloudy = Fbm2(p * 7.0) - 0.5;
                float arm = 0.5 + 0.5 * cos(2.0 * angle + cloudy * 1.8);
                float arms = pow(arm, 2.6) * smoothstep(0.05, 0.28, r) * exp(-r * 1.5);
                float lane = pow(arm, 12.0) * smoothstep(0.1, 0.3, r) * exp(-r * 1.1);

                half stars = Points(p, 26.0, 0.72) * (0.25 + 1.8 * arm) + Points(p + 3.3, 54.0, 0.6) * arm * 1.2;
                stars *= smoothstep(0.08, 0.3, r) * edge;
                half heart = exp(-r * r * 46.0) * 1.5 + exp(-r * 7.0) * 0.55;

                half3 tint = lerp(_ArmColor.rgb, _RimColor.rgb, smoothstep(0.35, 0.95, r + cloudy * 0.3));
                half3 color = tint * (arms * (0.75 + cloudy) + lane * 0.6 + stars * 0.9) + _HeartColor.rgb * heart;
                return half4((color * edge + Worlds(p)) * _Boost, 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
