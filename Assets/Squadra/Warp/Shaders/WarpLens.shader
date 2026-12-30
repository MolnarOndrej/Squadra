// How a warp bends what lies behind it. As space gathers, the stars and worlds behind the point are drawn into arcs round
// it, as by a heavy mass, a little further in blue than in red. In the hush it is dark round the point. At the jump the
// tension runs off as a ripple. Drawn before every other light of the warp, on a quad turned to the camera, from the
// picture the camera has taken of what is solid (_CameraOpaqueTexture). What is nearer than the point is not bent, and
// however near the point is, the bend stays small on the screen, where it would else make porridge of a detailed place. A
// camera that takes no picture only gets the dark (_HasPicture, set by WarpEffects.cs).
Shader "Squadra/WarpLens"
{
    Properties
    {
        _Reach ("How far round the point it bends, in Dart lengths", Range(0.5, 6)) = 2.6
        _Bend ("Radius of the ring that light is bent into, in Dart lengths", Range(0, 2)) = 0.42
        _Ripple ("How far the ripple shifts the picture, in Dart lengths", Range(0, 0.5)) = 0.13
        _RippleWidth ("The ripple's width, in Dart lengths", Range(0.02, 1)) = 0.17
        _RippleSeconds ("Seconds the ripple runs", Range(0.1, 4)) = 1.3
        _Split ("How much further blue is bent than red", Range(0, 0.6)) = 0.16
        _Most ("Most it bends, as a share of the screen's height", Range(0.01, 0.3)) = 0.075
        _MostSplit ("Most that blue is bent further than red, as a share of the screen's height", Range(0, 0.05)) = 0.009
        _Dark ("How dark it gets in the hush", Range(0, 1)) = 0.66
        _DarkReach ("How far round the point it gets dark, in Dart lengths", Range(0.5, 10)) = 4.4
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-60" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Warp.hlsl"
            #include "WarpPicture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Reach;
                float _Bend;
                float _Ripple;
                float _RippleWidth;
                float _RippleSeconds;
                float _Split;
                float _Most;
                float _MostSplit;
                float _Dark;
                float _DarkReach;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 corner : TEXCOORD0;
                uint instance : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 at : TEXCOORD0;                         // from the point, in Dart lengths
                nointerpolation float4 screen : TEXCOORD1;     // the point on the screen; one Dart length right and up there
                nointerpolation uint instance : TEXCOORD2;
                nointerpolation float depth : TEXCOORD3;       // from the camera, where the warp ends
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                WarpRecord warp = WarpOf(input.instance);
                float since = Since(warp);
                output.positionCS = Nowhere();
                // Only a Dart alone and a squadron as a whole bend space.
                if (warp.shares.w <= 0.6 || warp.state.x <= 0.0 && (since < 0.0 || since > _RippleSeconds)) return output;

                float3 middle = WarpToWorld(warp, float3(Focus(warp), 0.0, 0.0));
                float4 middleCS = TransformWorldToHClip(middle);
                if (middleCS.w <= 0.0) return output;

                float3 right = UNITY_MATRIX_V[0].xyz * warp.place.w;
                float3 up = UNITY_MATRIX_V[1].xyz * warp.place.w;
                float reach = max(_Reach * 1.35, _DarkReach);
                output.positionCS = WarpToScreen(middle + (right * input.corner.x + up * input.corner.y) * reach);
                output.at = input.corner.xy * reach;
                // The quad lies level with the picture, so one length there is the same all over it.
                float2 point_ = ScreenOf(middleCS);
                output.screen = float4(point_, ScreenOf(TransformWorldToHClip(middle + right)).x - point_.x,
                    ScreenOf(TransformWorldToHClip(middle + up)).y - point_.y);
                output.instance = input.instance;
                output.depth = WarpDepth(warp);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                WarpRecord warp = WarpOf(input.instance);
                float since = Since(warp);
                float off = max(length(input.at), 1e-4);
                float2 round = input.at / off;
                float reach = _Reach * 1.35;
                float height = max(abs(input.screen.w), 1e-5); // of one Dart length on the screen
                float border = smoothstep(reach, reach * 0.62, off);

                float shift;
                float dark = 0.0;
                if (since < 0.0)
                {
                    float ring = min(_Bend, _Most / height) * warp.state.x * (1.0 - 0.75 * warp.state.y);
                    shift = -ring * ring / max(off, 0.22 * ring + 1e-4) * smoothstep(_Reach, _Reach * 0.25, off);
                    dark = _Dark * warp.state.y;
                }
                else
                {
                    float share = saturate(since / _RippleSeconds);
                    float front = _Reach * 1.25 * (1.0 - pow(1.0 - share, 2.2));
                    float from = (off - front) / (_RippleWidth * (1.0 + share));
                    shift = min(_Ripple, 0.5 * _Most / height) * from * exp(-from * from) * 2.3 * pow(1.0 - share, 1.5);
                    dark = _Dark * exp(-since / 0.12);
                }

                float strength = warp.state.w * smoothstep(0.6, 0.7, warp.shares.w);
                shift *= border * strength;
                float away = saturate(off / _DarkReach);
                dark *= strength * (1.0 - away * away) * (1.0 - away * away);
                // Past its border there is no picture to bend.
                float2 seen = min(input.positionCS.xy, _ScreenParams.xy - input.positionCS.xy) / (0.09 * _ScreenParams.y);
                shift *= smoothstep(0.0, 1.0, min(seen.x, seen.y));
                if (_HasPicture < 0.5 || abs(shift) < 1e-5) return half4(0.0, 0.0, 0.0, dark);

                float2 unit = input.screen.zw;
                float2 here = input.screen.xy + input.at * unit;
                float split = min(_Split, _MostSplit / max(abs(shift) * height, 1e-5));
                float3 unbent = SampleSceneColor(here);
                // Red, green and blue each over a stretch of their own, so that a star becomes a streak and not three dots.
                float3 behind = 0.0;
                float3 all = 0.0;
                [unroll] for (int i = 0; i < 8; i++)
                {
                    float hue = i / 7.0;
                    float3 share = saturate(1.6 - 3.2 * abs(hue - float3(0.12, 0.5, 0.88)));
                    float2 there = here + round * shift * (1.0 + split * (2.0 * hue - 1.0)) * unit;
                    behind += share * PictureBeyond(there, input.depth, unbent);
                    all += share;
                }

                behind /= all;
                return half4(behind * (1.0 - dark), 1.0) * smoothstep(0.0, 0.004, abs(shift)) + half4(0.0, 0.0, 0.0, dark) * (1.0 - smoothstep(0.0, 0.004, abs(shift)));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
