// Aviso de ataque no chão. _Shape: 0 = círculo que enche, 1 = faixa que enche, 2 = anel.
Shader "TesteFPS/Aviso"
{
    Properties
    {
        [HDR] _Color ("Cor", Color) = (2.2, 0.45, 0.12, 1)
        _Fill ("Enchimento", Range(0, 1)) = 0
        _Shape ("Forma", Float) = 0
        _Size ("Tamanho (m)", Vector) = (1, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+50" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Size;
                float _Fill;
                float _Shape;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 meters = (input.uv - 0.5) * _Size.xy;
                float alpha;
                float dark = 0; // filete escuro por dentro da borda: é ele que aparece no piso claro
                if (_Shape > 0.5 && _Shape < 1.5)
                {
                    float2 edge = _Size.xy * 0.5 - abs(meters);
                    float inside = min(edge.x, edge.y);
                    float border = step(inside, 0.22);
                    dark = step(inside, 0.44) - border;
                    // Setas que mostram o lado da investida.
                    float arrows = step(0.5, frac((meters.y - abs(meters.x)) / 3.0));
                    alpha = max(border, step(input.uv.y, _Fill) * (0.3 + arrows * 0.25) + 0.1);
                }
                else
                {
                    float radius = _Size.x * 0.5;
                    float distance = length(meters);
                    if (distance > radius) discard;
                    if (_Shape > 1.5)
                    {
                        alpha = smoothstep(radius - 2.2, radius - 0.2, distance);
                        dark = step(radius - 0.25, distance);
                    }
                    else
                    {
                        float inside = radius - distance;
                        alpha = max(step(inside, 0.22), step(distance, radius * _Fill) * 0.45 + 0.2);
                        dark = step(inside, 0.44) - step(inside, 0.22);
                    }
                }
                return half4(lerp(_Color.rgb, half3(0.02, 0.01, 0.01), dark), saturate(max(alpha, dark * 0.9)) * _Color.a);
            }
            ENDHLSL
        }
    }
}
