// Aviso em gravidade zero: casca transparente com a borda acesa. _Fill sobe conforme o golpe se aproxima.
Shader "TesteFPS/AvisoEspaco"
{
    Properties
    {
        [HDR] _Color ("Cor", Color) = (2.2, 0.62, 0.14, 1)
        _Fill ("Quanto falta (0 a 1)", Range(0, 1)) = 0
        [Toggle] _Line ("Linha (enche no comprimento)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Fill;
                float _Line;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 local : TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.local = input.position.xyz;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - input.world);
                float rim = pow(1 - abs(dot(normalize(input.normal), view)), 3);
                // Bola: a faixa cheia cresce do meio para os polos. Linha: enche da origem até a ponta.
                float filled = _Line > 0.5 ? step(input.local.z, _Fill) : step(abs(input.local.y) * 2, _Fill);
                float alpha = _Line > 0.5 ? 0.04 + rim * 0.25 + 0.10 * filled : 0.03 + rim * 0.55 + filled * 0.07;
                return half4(_Color.rgb, alpha * _Color.a);
            }
            ENDHLSL
        }
    }
}
