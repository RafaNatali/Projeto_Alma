// Modelos da horda: cor por vértice, luz suave (ou em 3 faixas) e borda clara. O alfa da cor marca o que emite luz (o olho).
// Um material só para todos, então a placa de vídeo desenha a horda quase sem troca de estado.
Shader "TesteFPS/HordaVertice"
{
    Properties
    {
        _BaseColor ("Tinta", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _DetailMap ("Tinta gasta", 2D) = "white" {}
        _DetailStrength ("Força da tinta gasta", Range(0, 1)) = 0
        _MinColor ("Cor mais escura permitida", Color) = (0, 0, 0, 0)
        [HDR] _EmissionColor ("Brilho extra (piscada e aviso)", Color) = (0, 0, 0, 1)
        _GlowTint ("Cor da luz (alfa 0 = a do modelo)", Color) = (0, 0, 0, 0)
        _GlowStrength ("Força do olho", Range(0, 8)) = 2.6
        _RimColor ("Borda de luz", Color) = (0.55, 0.72, 0.8, 1)
        _RimStrength ("Força da borda", Range(0, 1)) = 0.35
        _RimStart ("Onde a borda começa (maior = mais fina)", Range(0, 0.92)) = 0.62
        _RimTop ("Borda nas faces viradas para cima", Range(0, 1)) = 1
        _Bands ("Luz em faixas de anime (0 = luz suave)", Range(0, 1)) = 1
        _Gloss ("Reflexo do metal na luz suave", Range(0, 1)) = 0.35
        _NearFade ("Some perto da câmera, em metros (0 = nunca)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _MinColor;
            half4 _RimColor;
            half4 _GlowTint;
            half _GlowStrength;
            half _RimStrength;
            half _RimStart;
            half _RimTop;
            half _Bands;
            half _Gloss;
            float _NearFade;
            half _DetailStrength;
        CBUFFER_END

        float _PlayerDistance; // da câmera até o mecha, enviada pelo ViewModeController

        // Tira pontos do modelo, cada vez mais, conforme ele chega perto da câmera. Assim ele não tapa a visão do jogador.
        void FadeNearCamera(float4 screen)
        {
            const float pattern[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            uint2 pixel = uint2(screen.xy) % 4;
            float distance = LinearEyeDepth(screen.z, _ZBufferParams);
            float fade = min(_NearFade, max(_PlayerDistance - 2, 0));
            float visible = fade > 0 ? smoothstep(fade * 0.6, fade, distance) : 1;
            clip(visible - (pattern[pixel.y * 4 + pixel.x] + 0.5) / 16);
        }

        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; half4 color : TEXCOORD2; half fog : TEXCOORD3; float2 uv : TEXCOORD4; };
            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);

            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.color = input.color;
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.position.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                FadeNearCamera(input.position);
                float3 normal = normalize(input.normal);
                float3 view = normalize(GetWorldSpaceViewDir(input.world));
                Light light = GetMainLight(TransformWorldToShadowCoord(input.world));

                // Três faixas (sombra, meio-tom e luz) nas peças e engramas. Nos inimigos, a luz cai aos poucos.
                half lit = dot(normal, light.direction) * light.shadowAttenuation;
                half band = smoothstep(0.02, 0.06, lit) * 0.55 + smoothstep(0.5, 0.54, lit) * 0.45;
                half soft = saturate((dot(normal, light.direction) + 0.4) / 1.4) * lerp(0.35, 1, light.shadowAttenuation);
                band = lerp(soft, band, _Bands);
                half3 base = max(input.color.rgb * _BaseColor.rgb, _MinColor.rgb);
                // Riscos e manchas da tinta: a textura só clareia ou escurece a cor da peça.
                half paint = dot(SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, input.uv).rgb, half3(0.3, 0.6, 0.1));
                base *= lerp(1, paint * 1.51, _DetailStrength);
                half3 color = base * (lerp(max(SampleSH(normal) * 1.1, 0.46 + 0.14 * normal.y), SampleSH(normal), _Bands) + light.color * band);

                half rim = smoothstep(_RimStart, lerp(1, _RimStart + 0.08, _Bands), 1 - saturate(dot(normal, view))) * lerp(1, _RimTop, smoothstep(0.7, 0.95, normal.y));
                half shine = pow(saturate(dot(normal, normalize(light.direction + view))), 28) * light.shadowAttenuation;
                color += light.color * (shine * _Gloss * 0.35 * (1 - _Bands));
                rim = lerp(rim * rim * 0.5, rim, _Bands);
                color = lerp(color, lerp(base, _GlowTint.rgb, _GlowTint.a) * _GlowStrength, input.color.a);
                color += _RimColor.rgb * (rim * _RimStrength);
                color += _EmissionColor.rgb;
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            float4 vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = TransformObjectToWorld(input.position.xyz);
                float4 clip = TransformWorldToHClip(ApplyShadowBias(world, TransformObjectToWorldNormal(input.normal), _LightDirection));
                return ApplyShadowClamping(clip);
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            float4 vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.position.xyz);
            }
            half frag(float4 position : SV_POSITION) : SV_Target { FadeNearCamera(position); return position.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; };
            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.normal = TransformObjectToWorldNormal(input.normal);
                return output;
            }
            half4 frag(Varyings input) : SV_Target { FadeNearCamera(input.position); return half4(NormalizeNormalPerPixel(input.normal), 0); }
            ENDHLSL
        }
    }
}
