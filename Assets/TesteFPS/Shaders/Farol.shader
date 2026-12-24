// Coluna de luz do ponto de extração: forte embaixo, some no alto. Não some na névoa, para aparecer de qualquer canto do pátio.
Shader "TesteFPS/Farol"
{
    Properties
    {
        [HDR] _Color ("Cor", Color) = (0.4, 2.2, 0.8, 0.6)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; float height : TEXCOORD2; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.height = input.position.y * 0.5 + 0.5; // o cilindro da Unity vai de -1 a 1
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half facing = abs(dot(normalize(input.normal), normalize(GetWorldSpaceViewDir(input.world))));
                half bands = 0.8 + 0.2 * sin(input.world.y * 0.6 - _Time.y * 6); // ondas subindo
                half4 color = _Color;
                color.a *= facing * facing * bands * (1 - input.height) * step(abs(input.normal.y), 0.5);
                return color;
            }
            ENDHLSL
        }
    }
}
