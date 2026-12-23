Shader "Hidden/Squadra/BattlefieldReview"
{
    Properties { _Color ("Paint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            float4 _Color;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 code : TEXCOORD0;
            };
            Varyings Vert(float3 position : POSITION, float2 code : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.code = code;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float tone = i.code.y;
                float3 color = lerp(float3(.78,.87,1) * tone * tone, _Color.rgb * tone, i.code.x);
                if (tone > 1.5) color = float3(.38,.47,.56);
                if (tone > 2.5) color = float3(.1,.78,1);
                if (tone > 3.5) color = 1;
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
