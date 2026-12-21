// The Dart's shield, as a hit lights it: a bubble of hexagonal cells round the Dart, drawn on the built-in sphere
// stretched about the hull. It is seen only where a hit lights it: a bright flare where the bolt struck
// (_HitDirection, in the sphere's own space), a ring of lit cells spreading from there part of the way round the
// bubble (_Reach) as _Spread goes from 0 to 1, and a faint rim glow round its outline, all fading as _Fade goes from
// 1 to 0. The cells are a hexagon grid laid on the sphere from its three axes, blended where they meet, so they keep
// one size everywhere and need no UVs. Both sides are drawn, so a strike on the far side shows through. Additive and
// unlit: the bloom gives it its glow. Every per-renderer value is set through a property block on the drill's clock.
Shader "Squadra/DodgeShield"
{
    Properties
    {
        [HDR] _BaseColor ("Color", Color) = (0.5, 1.5, 3.2, 1)
        _CellScale ("Cells across the sphere's radius", Float) = 5
        _LineWidth ("Cell outline width, as a share of a cell", Range(0.01, 0.3)) = 0.08
        _RimPower ("Rim falloff", Range(0.5, 8)) = 4
        _RimStrength ("Rim brightness", Range(0, 2)) = 0.12
        _WaveWidth ("Ring width, in radians over the bubble", Range(0.05, 1.5)) = 0.35
        _FlareSize ("Flare size, in radians round the strike", Range(0.05, 1.5)) = 0.5
        _Reach ("How far round the bubble the ring spreads, as a share of the way", Range(0.1, 1)) = 0.6
        [PerRendererData] _HitDirection ("Where the bolt struck, from the middle, in the sphere's space", Vector) = (0, 0, 1, 0)
        [PerRendererData] _Spread ("How far the ring has spread, 0 to 1", Range(0, 1)) = 0
        [PerRendererData] _Fade ("Fade, 1 at the hit and 0 when gone", Range(0, 1)) = 1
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
                float _CellScale;
                half _LineWidth;
                half _RimPower;
                half _RimStrength;
                half _WaveWidth;
                half _FlareSize;
                half _Reach;
            CBUFFER_END

            // Per renderer.
            half4 _BaseColor;
            float4 _HitDirection;
            half _Spread;
            half _Fade;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 direction : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.direction = input.positionOS.xyz;
                return output;
            }

            // How far inside its hexagon a point of a flat hexagon grid lies: 0 on an outline, 0.5 in the middle
            // (after the usual two offset rectangular grids, the nearest centre of the two).
            half HexInside(float2 p)
            {
                const float2 s = float2(1.0, 1.7320508);
                float4 centre = floor(float4(p, p - float2(0.5, 1.0)) / s.xyxy) + 0.5;
                float4 local = float4(p - centre.xy * s, p - (centre.zw + 0.5) * s);
                float2 q = dot(local.xy, local.xy) < dot(local.zw, local.zw) ? local.xy : local.zw;
                q = abs(q);
                return 0.5 - max(dot(q, s * 0.5), q.x);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float3 normal = normalize(input.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half facing = saturate(abs(dot(normal, view)));

                // The grid from each of the three axes, weighted by how the bubble faces it.
                float3 weights = pow(abs(direction), 4.0);
                weights /= dot(weights, float3(1.0, 1.0, 1.0));
                float3 p = direction * _CellScale;
                half inside = HexInside(p.zy) * weights.x + HexInside(p.xz) * weights.y + HexInside(p.xy) * weights.z;
                half outline = 1.0 - smoothstep(0.0, _LineWidth, inside);
                half cell = 0.05 + 0.95 * outline;

                // Round the bubble from where the bolt struck: the flare there, the ring spreading out from it.
                float3 struck = normalize(_HitDirection.xyz + 1e-5);
                half away = acos(clamp(dot(direction, struck), -1.0, 1.0));
                half front = _Spread * _Reach * PI;
                half ring = exp(-pow((away - front) / max(_WaveWidth, 0.01), 2.0));
                half flare = exp(-pow(away / max(_FlareSize, 0.01), 2.0)) * (1.0 - _Spread);
                half rim = pow(1.0 - facing, _RimPower) * _RimStrength * (0.35 + 0.65 * outline);

                half lit = (ring * cell + flare * (0.6 + cell) + rim) * _Fade;
                return half4(_BaseColor.rgb * lit, 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
