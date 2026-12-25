// Limite da Órbita: domo de triângulos em linhas. Só acende o pedaço que está perto do mecha.
Shader "TesteFPS/LimiteOrbita"
{
    Properties
    {
        [HDR] _Color ("Cor", Color) = (0.55, 1.25, 1.9, 1)
        [HDR] _WarnColor ("Cor de quem está encostado", Color) = (2.2, 0.62, 0.14, 1)
        _Width ("Largura da linha (pixels)", Float) = 1.6
        [HideInInspector] _Warn ("0 = longe, 1 = encostado", Float) = 0
        [HideInInspector] _Player ("Posição do mecha", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Range ("Distância que acende: tudo (x), nada (y)", Vector) = (12, 38, 0, 0)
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
                float4 _WarnColor;
                float4 _Player;
                float4 _Range;
                float _Width;
                float _Warn;
            CBUFFER_END
            // corner: 1 no próprio vértice e 0 nos outros dois. Perto de zero = em cima de uma aresta do triângulo.
            struct Attributes { float4 position : POSITION; float3 corner : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float3 corner : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.corner = input.corner;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float show = 1 - smoothstep(_Range.x, _Range.y, distance(input.world, _Player.xyz));
                float3 pixels = input.corner / max(fwidth(input.corner), 1e-5); // distância até cada aresta, em pixels
                float edge = min(pixels.x, min(pixels.y, pixels.z));
                float core = 1 - smoothstep(_Width * 0.5, _Width * 0.5 + 1, edge);
                float glow = exp(-edge * 0.35) * 0.25;
                float alpha = (core * 0.85 + glow) * show;
                clip(alpha - 0.002);
                return half4(lerp(_Color.rgb, _WarnColor.rgb, _Warn), alpha);
            }
            ENDHLSL
        }
    }
}
