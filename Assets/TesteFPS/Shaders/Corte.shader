// Risco de luz do golpe corpo a corpo. _Progress 0 a 1: acende de uma ponta à outra e apaga.
Shader "TesteFPS/Corte"
{
    Properties
    {
        [HDR] _Color ("Cor", Color) = (0.55, 1.5, 1.9, 1)
        _Progress ("Andamento", Range(0, 1)) = 0.5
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
                float _Progress;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float head = _Progress * 2.2;
                float lit = step(input.uv.x, head) * (1 - smoothstep(0.6, 1.0, _Progress));
                float tail = saturate(1 - (head - input.uv.x) * 0.7);
                float edge = pow(input.uv.y, 2.5);
                float alpha = lit * tail * (edge * 0.9 + input.uv.y * 0.15);
                return half4(_Color.rgb * (1 + edge * step(0.86, input.uv.y)), alpha);
            }
            ENDHLSL
        }
    }
}
