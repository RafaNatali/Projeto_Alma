// Esfera preta que não recebe luz, com uma linha clara na borda. Desenhada por instância pelo SoulOrbs.
Shader "TesteFPS/Alma"
{
    Properties
    {
        [HDR] _BaseColor ("Miolo", Color) = (0.008, 0.008, 0.015, 1)
        [HDR] _RimColor ("Borda", Color) = (0.7, 1.2, 1.3, 1)
        _RimWidth ("Largura da borda", Range(0.05, 0.9)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                float _RimWidth;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float3 view : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.view = GetWorldSpaceViewDir(world);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float facing = saturate(dot(normalize(input.normal), normalize(input.view)));
                float rim = smoothstep(_RimWidth, _RimWidth * 0.55, facing);
                return half4(lerp(_BaseColor.rgb, _RimColor.rgb, rim), 1);
            }
            ENDHLSL
        }
    }
}
