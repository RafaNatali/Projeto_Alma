// Feixe de luz que desce das claraboias: soma luz, some perto do chão e nas bordas vistas de lado.
Shader "TesteFPS/FeixeLuz"
{
    Properties
    {
        [HDR] _BaseColor ("Cor", Color) = (0.5, 0.75, 0.85, 1)
        _Strength ("Força", Range(0, 1)) = 0.12
        _Bottom ("Altura onde some (m)", Float) = 0
        _Top ("Altura onde nasce (m)", Float) = 36
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Strength, _Bottom, _Top;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 toCamera = _WorldSpaceCameraPos - input.world;
                float height = saturate((input.world.y - _Bottom) / max(0.01, _Top - _Bottom));
                float facing = abs(dot(normalize(input.normal), normalize(toCamera)));
                float near = saturate(length(toCamera) / 12); // a câmera pode atravessar o feixe sem um corte
                return half4(_BaseColor.rgb * (_Strength * height * height * smoothstep(0.05, 0.6, facing) * near), 1);
            }
            ENDHLSL
        }
    }
}
