// Campo térmico no chão: brasa que gira, mais forte e mais laranja conforme a arma esquenta.
Shader "TesteFPS/Campo"
{
    Properties
    {
        [HDR] _Cold ("Cor fria", Color) = (0.25, 0.7, 0.9, 0.35)
        [HDR] _Hot ("Cor quente", Color) = (2.4, 0.7, 0.15, 0.8)
        _MainTex ("Textura de fogo ou fumaça", 2D) = "white" {}
        _Heat ("Calor da arma", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-40" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Cold;
                half4 _Hot;
                float4 _MainTex_ST;
                float _Heat;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv * 2 - 1;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float distance = length(input.uv);
                if (distance > 1) discard;
                // Distância e ângulo viram as coordenadas da textura: ela corre para fora e gira.
                float angle = atan2(input.uv.y, input.uv.x) / 6.28318;
                float2 uv = float2(angle * 4 + _Time.y * 0.05, distance * 1.2 - _Time.y * (0.15 + _Heat * 0.5));
                half4 tex = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, float2(0.004, 0), float2(0, 0.004));
                half fire = tex.r * tex.a;
                half border = smoothstep(0.93, 0.98, distance);
                half4 color = lerp(_Cold, _Hot, _Heat);
                color.a *= max(border * 0.7, fire * distance * distance);
                return color;
            }
            ENDHLSL
        }
    }
}
