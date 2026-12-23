// The same relief draws through instance transforms or a combined mesh. Its panel normals
// turn with it, while the sun stays at the upper left of the orthographic view.
Shader "Squadra/BattlefieldDart"
{
    Properties
    {
        _PaintLight ("Paint brightness", Range(0, 2)) = 1.18
        _Polish ("Metal highlight", Range(0, 1)) = 0.42
        [HDR] _Eye ("Sensor emission", Color) = (2, 2.4, 2.5, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma multi_compile_instancing
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _PaintLight;
                float _Polish;
                float4 _Eye;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Ships)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Owner)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Weapon)
            UNITY_INSTANCING_BUFFER_END(Ships)

            struct InstanceInput { UNITY_VERTEX_INPUT_INSTANCE_ID };

            struct Varyings
            {
                float4 position : SV_POSITION;
                centroid float3 normal : TEXCOORD0;
                nointerpolation float2 code : TEXCOORD1;
                nointerpolation float3 paint : COLOR;
                nointerpolation float4 weapon : TEXCOORD2;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, float2 code : TEXCOORD0,
                float4 tint : COLOR, float4 weapon : TEXCOORD1, InstanceInput input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.normal = TransformObjectToWorldNormal(normal);
                o.code = code;
                #if defined(UNITY_INSTANCING_ENABLED)
                    o.paint = UNITY_ACCESS_INSTANCED_PROP(Ships, _Owner).rgb;
                    weapon = UNITY_ACCESS_INSTANCED_PROP(Ships, _Weapon);
                    if (position.y < 0) weapon.rgb = -weapon.rgb;
                #else
                    o.paint = tint.rgb;
                #endif
                o.weapon = weapon;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float tone = i.code.y;
                if (tone > 3.5) return half4(_Eye.rgb, 1);

                // Centroid sampling keeps the normal inside even a subpixel triangle.
                // Broad reflections keep turning panels from flashing between frames.
                float3 n = normalize(i.normal);
                const float3 sun = normalize(float3(-.56, .68, -.56));
                const float3 halfway = normalize(sun + float3(0, 0, -1));
                float key = saturate(dot(n, sun));
                float gloss = pow(saturate(dot(n, halfway)), 18);
                float3 warm = float3(1, .91, .78);
                float3 fill = float3(.26, .36, .51) * (.80 - .34 * dot(n.xy, sun.xy));

                float3 reflected = i.weapon.w * float3(1, .53, .24) * (.4 + .6 * abs(n.z))
                    * lerp(.45, 1, smoothstep(45, 175, _ScaledScreenParams.y / unity_OrthoParams.y));
                if (i.code.x > .5)
                {
                    float3 enamel = i.paint * _PaintLight * (fill + warm * key * 1.38);
                    return half4(enamel + reflected + warm * (.055 * gloss), 1);
                }

                // The engine is a cold nozzle. Only the firing side has positive emission.
                // Fade the tiny port rims and gun plates toward gunmetal as their
                // diameter falls below two pixels. Keep the wide wing edges crisp.
                float pixelsPerUnit = _ScaledScreenParams.y / unity_OrthoParams.y;
                float detail = smoothstep(110, 285, pixelsPerUnit);
                if (tone > 2.5) tone = .18;
                else if (tone > 1.5) tone = lerp(.28, .48, detail);
                else if (tone > .70) tone = lerp(.42, tone, detail);
                float metal = smoothstep(.08, .42, tone);
                if (i.code.y > .70) metal *= lerp(.28, 1, detail);
                float3 steel = float3(.74, .86, 1) * (tone * tone * 1.82 + .004);
                float3 armor = steel * (fill + warm * key * 1.65);
                armor += metal * (_Polish * warm * gloss + float3(.055, .09, .16) * (1 - key));
                if (i.code.y > 1.5 && i.code.y < 2.5) armor += max(0, i.weapon.rgb);
                return half4(armor + reflected, 1);
            }
            ENDHLSL
        }
    }
}
