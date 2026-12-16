// A Dart's engine plume, retro-jet flame or thruster puff: a soft cone of hot gas added over whatever is behind
// it. Its mesh runs from the root (v = 0) to the tip (v = 1), with a cap over the root (v = -1, u from 0 in its
// middle to 1 at its rim); the Dart look stretches it to what an engine state
// asks for and sets per renderer how bright it burns (_Intensity, high enough for the game's bloom), how much it
// flickers (_Flicker), a seed so two plumes never flicker together (_Seed) and the owner's color hinted at its
// edge (_EdgeColor, linear). It flickers on the shader's time unless the model's owner has taken its clock
// (_OwnClock), as a drill that pauses and slows does: then on that clock's seconds (_Clock).
Shader "Squadra/DartPlume"
{
    Properties
    {
        _CoreColor ("Core color", Color) = (1, 0.96, 0.9, 1)
        _EdgeTint ("How much the edge takes the owner's color", Range(0, 1)) = 0.7
        _Softness ("How fast it fades toward its outline", Range(0.5, 12)) = 4
        _Falloff ("Fade toward the tip (power)", Range(0.3, 4)) = 1.4
        _CapTightness ("How tight the root's glow is, seen down the plume", Range(1, 6)) = 2
        _FlickerSpeed ("Flicker speed", Float) = 30
        [PerRendererData] _EdgeColor ("Edge color (linear)", Vector) = (0.25, 0.65, 1, 1)
        [PerRendererData] _Intensity ("Brightness", Float) = 0
        [PerRendererData] _Flicker ("Flicker", Range(0, 1)) = 0
        [PerRendererData] _Seed ("Seed", Float) = 0
        [PerRendererData] _OwnClock ("On the owner's clock", Float) = 0
        [PerRendererData] _Clock ("The owner's clock, in seconds", Float) = 0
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

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half _EdgeTint;
                half _Softness;
                half _Falloff;
                half _FlickerSpeed;
                half _CapTightness;
            CBUFFER_END

            // Per renderer.
            float4 _EdgeColor;
            float _Intensity;
            float _Flicker;
            float _Seed;
            float _OwnClock;
            float _Clock;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                // How far from its middle the eye looks through it, from 0 on its axis to 1 at its outline: the gas
                // glows softly out to the outline, with a narrow white-hot core near the root.
                float facing = abs(dot(normal, view));
                float off = 1.0 - facing * facing;
                // The root's cap (v = -1), seen down the plume's length: as far off the middle as the eye looks
                // through it there, from its middle (u = 0) to its rim (u = 1), as the side seen across it gives,
                // tightened, so the hot core stays a spot inside the bell and the bell shows round it. Shaded by its
                // facing, it would glow as one even disc, the whole nozzle white.
                if (input.uv.y < -0.5) off = saturate(input.uv.x * input.uv.x * _CapTightness);
                float along = max(input.uv.y, 0.0);
                // Gaussian falloffs that reach nothing at the outline, so the cone's edge never shows.
                float body = saturate((exp(-off * _Softness) - exp(-_Softness)) / (1.0 - exp(-_Softness)));
                float core = exp(-off * _Softness * 6.0) * pow(saturate(1.0 - along * 1.6), 2.0);
                float fade = pow(saturate(1.0 - along), _Falloff);

                // Flicker: brightness waves running down the plume, and the whole plume breathing unevenly.
                float time = _OwnClock > 0.5 ? _Clock : _Time.y;
                float t = time * _FlickerSpeed + _Seed * 17.0;
                float waves = sin(along * 26.0 - t) * 0.5 + sin(along * 11.0 - t * 0.63 + 1.7) * 0.5;
                float breath = sin(t * 0.41 + _Seed) * 0.6 + sin(t * 0.97 + _Seed * 3.1) * 0.4;
                float flicker = 1.0 + _Flicker * (0.28 * waves + 0.22 * breath);

                // The owner's color hinted at the edge and more toward the tip, the core always white.
                float3 glow = lerp(_CoreColor.rgb, _EdgeColor.rgb, _EdgeTint * saturate(0.3 + along));
                float3 color = glow * (body * 0.8) + _CoreColor.rgb * (core * 1.6);
                return half4(color * (fade * flicker * _Intensity), 0.0);
            }
            ENDHLSL
        }
    }
}
