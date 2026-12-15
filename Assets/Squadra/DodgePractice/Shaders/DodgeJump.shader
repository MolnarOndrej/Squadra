// Dodge Practice's jump between sectors: a veil standing across the view far ahead, behind the rocks and the dust
// but in front of the planet, the moon, the star and the space backdrop, which hides that distant layer while it
// changes. It is the deep blue of a jump, darkest round the point the Dart flies toward, with thin streaks of light
// rushing out from that point as stars do at a jump's speed: each streak keeps to its own narrow wedge, so the streaks
// never cross, and their dashes speed up as they near the edges, as things passing do.
//
// _Amount is how much of the distant layer the veil hides, from 0 for none to 1 for all of it; the sectors set it,
// with _Clock, the drill's own seconds, so the streaks stand still under the pause menu, _Aspect, the quad's width
// over its height, and _Span, its height in the view's heights, through a property block: the streaks are laid out
// by the view, however much larger than it the quad is. Alpha-blended and drawn after what is nearer, so the stage
// stays on top.
Shader "Squadra/DodgeJump"
{
    Properties
    {
        _VoidColor ("Deep color, at the point flown toward", Color) = (0.01, 0.025, 0.08, 1)
        _EdgeColor ("Color toward the edges", Color) = (0.04, 0.1, 0.24, 1)
        [HDR] _StreakColor ("Streak color", Color) = (0.9, 1.35, 2.3, 1)
        _Streaks ("Wedges round the view, each with at most one streak", Range(16, 256)) = 120
        _StreakShare ("Share of the wedges with a streak", Range(0, 1)) = 0.42
        _StreakSpeed ("How fast the streaks rush out", Float) = 1.4
        [PerRendererData] _Amount ("How much of the distant layer is hidden", Range(0, 1)) = 0
        [PerRendererData] _Clock ("The drill's seconds", Float) = 0
        [PerRendererData] _Aspect ("Width over height", Float) = 1.78
        [PerRendererData] _Span ("Height in the view's heights", Float) = 1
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
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _VoidColor;
                half4 _EdgeColor;
                half4 _StreakColor;
                float _Streaks;
                half _StreakShare;
                float _StreakSpeed;
            CBUFFER_END

            // Per renderer.
            half _Amount;
            float _Clock;
            float _Aspect;
            float _Span;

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

            float Hash(float n)
            {
                return frac(sin(n * 12.9898) * 43758.5453);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // From the point flown toward, the quad's middle, in half the view's heights.
                float2 p = (input.uv - 0.5) * 2.0 * _Span;
                p.x *= _Aspect;
                float r = length(p);
                float turn = atan2(p.y, p.x) / (2.0 * PI) + 0.5;

                // Each wedge has its own streak, or none, at its own speed and phase.
                float wedge = floor(turn * _Streaks);
                float seed = Hash(wedge + 1.0);
                float across = abs(frac(turn * _Streaks) - 0.5) * 2.0;
                float ray = pow(saturate(1.0 - across), 5.0);

                // Dashes spaced by the log of the distance out, so they lengthen and speed up toward the edges.
                float speed = _StreakSpeed * (0.6 + 0.8 * Hash(wedge + 7.3));
                float dash = frac(log(r + 0.08) * 1.6 - _Clock * speed + seed * 4.0);
                float head = smoothstep(0.0, 0.08, dash) * (1.0 - smoothstep(0.08, 0.55, dash));
                float lit = step(1.0 - _StreakShare, Hash(wedge + 3.1));
                // None at the very middle, where they would bunch into a glare.
                float streak = head * ray * lit * smoothstep(0.08, 0.5, r);

                half3 color = lerp(_VoidColor.rgb, _EdgeColor.rgb, saturate(r * 0.6));
                color += _StreakColor.rgb * streak;
                return half4(color, _Amount);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
