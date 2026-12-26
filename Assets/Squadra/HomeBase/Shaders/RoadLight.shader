// The light of the base's heart on its way along the roads (BaseHeart.cs): it runs from one painted dash to the next down
// a road's middle and lays a faint shine on the deck beside them. It comes in from the end that is nearer to the heart,
// or from both where they are about as near, and meets in between.
Shader "Squadra/RoadLight"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (3.6, 8.4, 17, 1)
        _Deck ("Its shine on the deck", Range(0, 1)) = 0.055
        _Trail ("How long it trails (units)", Float) = 2.4
        _Dash ("Dashes: from one to the next, their length, half their width, where the first starts", Vector) = (0.14, 0.07, 0.009, 0.042)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Squadra/HomeBase/Shaders/HeartPulse.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Deck;
                float _Trail;
                float4 _Dash;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 place : TEXCOORD0;
                float3 reaches : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 place : TEXCOORD0;
                nointerpolation float3 reaches : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = _HeartBeat.w > 0.0 ? TransformObjectToHClip(input.positionOS.xyz) : float4(0, 0, 0, 0);
                output.place = input.place;
                output.reaches = input.reaches;
                return output;
            }

            // How much of a pixel lies within half a width of a line's middle: thin lines get fainter, not jagged.
            half Within(float off, float half2, float pixel)
            {
                return saturate((half2 - abs(off)) / pixel + 0.5) * saturate(2.0 * half2 / pixel);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float along = input.place.y;
                float away = min(input.reaches.x + along, input.reaches.y + input.reaches.z - along);
                float behind = _HeartBeat.z - away;
                half lit = smoothstep(-0.35, 0.0, behind) * exp(-max(behind, 0.0) / _Trail) * _HeartBeat.w;

                float across = input.place.x * input.place.z;
                float dash = (frac((along - _Dash.w) / _Dash.x) - 0.5) * _Dash.x + 0.5 * (_Dash.x - _Dash.y);
                half on = Within(across, _Dash.z, max(fwidth(across), 1e-5)) * Within(dash, 0.5 * _Dash.y, max(fwidth(along), 1e-5));
                half shine = 1.0 - input.place.x * input.place.x;
                // The deck shines most where the light just is.
                return half4(_Color.rgb * (lit * (on + _Deck * shine * shine * (0.4 + 0.6 * lit))), 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
