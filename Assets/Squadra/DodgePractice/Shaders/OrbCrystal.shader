// An Orb's crystal: a cut amber gem glowing from inside. Every face glows amber in a shade of its own, darker toward
// the outline, and the faces turned to the eye burn brighter with the light inside, which breathes with _Pulse, from
// 0 to 1, as the Orb sets it on the drill's clock; so the cut reads even when the crystal is a few pixels across. The
// edges between faces catch a thin bright gold line (each face carries its own corners in its UVs), fading out when
// the faces get too small for a line to read, and a key light glints off the faces turned to it. Unlit, in HDR
// colors kept low enough that the bloom softens the crystal without swallowing its cut.
Shader "Squadra/OrbCrystal"
{
    Properties
    {
        [HDR] _BodyColor ("Body color", Color) = (1, 0.38, 0.03, 1)
        [HDR] _CoreColor ("Inner glow, on the faces turned to the eye", Color) = (1.2, 0.72, 0.18, 1)
        [HDR] _EdgeColor ("Cut edges", Color) = (1.8, 1.25, 0.45, 1)
        [HDR] _GlintColor ("Glint", Color) = (1.6, 1.25, 0.7, 1)
        _KeyDirection ("Key light direction, toward the light", Vector) = (-0.5, 0.75, -0.45, 0)
        _EdgeWidth ("Edge width, in pixels", Range(0.3, 3)) = 0.7
        [PerRendererData] _Pulse ("Pulse", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BodyColor;
                half4 _CoreColor;
                half4 _EdgeColor;
                half4 _GlintColor;
                float4 _KeyDirection;
                half _EdgeWidth;
            CBUFFER_END

            // Per renderer.
            float _Pulse;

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
                float3 corners : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.corners = float3(input.uv, 1.0 - input.uv.x - input.uv.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float facing = saturate(dot(normal, view));

                // Each face a shade of its own, so neighbouring faces never read as one.
                float shade = frac(sin(dot(normal, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                float3 body = _BodyColor.rgb * (0.4 + 0.6 * facing) * (0.7 + 0.6 * shade);

                // The light inside shows through the faces turned to the eye, breathing.
                float3 core = _CoreColor.rgb * pow(facing, 4.0) * (0.45 + 0.55 * _Pulse);

                float key = saturate(dot(normal, normalize(_KeyDirection.xyz)));
                float3 glint = _GlintColor.rgb * pow(key, 18.0);

                // A thin line along the cut, as wide in pixels at any distance.
                float nearest = min(input.corners.x, min(input.corners.y, input.corners.z));
                float change = fwidth(nearest);
                float width = change * _EdgeWidth;
                float edge = 1.0 - smoothstep(width * 0.5, width * 1.5, nearest);
                // A face under some twenty pixels across keeps its glow rather than turn into lines.
                edge *= saturate(1.5 - change * 12.0);

                float3 color = body + core + glint;
                color = lerp(color, _EdgeColor.rgb, edge * 0.8);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
