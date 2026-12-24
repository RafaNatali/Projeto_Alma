// Visual de anime dos anos 90. Cada Pass é uma etapa do FilmFeature.cs, na mesma ordem dos números de lá.
Shader "Hidden/TesteFPS/Filme"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

        TEXTURE2D_X(_ActorMask);
        float4 _LineData;   // grossura, força, distância, semente do tremor
        half4 _LineColor;
        float4 _HaloData;   // força, limiar
        half4 _HaloTint;
        float4 _TubeData;   // força, chiado, tempo
        float4 _LensData;   // separação de cores, desfoque, grão, quadro do grão

        float Hash(float2 p)
        {
            float3 q = frac(float3(p.xyx) * 0.1031);
            q += dot(q, q.yzx + 33.33);
            return frac((q.x + q.y) * q.z);
        }

        // Ruído suave: usado para a linha afinar e falhar um pouco.
        float SmoothNoise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
        }

        half3 Read(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb; }

        half3 Blur(float2 uv, float2 direction)
        {
            const float weights[7] = { 0.137, 0.129, 0.109, 0.082, 0.056, 0.034, 0.0215 };
            half3 sum = Read(uv) * weights[0];
            for (int i = 1; i < 7; i++) sum += (Read(uv + direction * i * 1.6) + Read(uv - direction * i * 1.6)) * weights[i];
            return sum;
        }
        ENDHLSL

        Pass // 0: máscara. Desenha os atores de branco onde eles não estão escondidos.
        {
            Name "Mascara"
            ZTest LEqual
            Offset -1, -1
            ColorMask R
            HLSLPROGRAM
            #pragma vertex MaskVert
            #pragma fragment MaskFrag
            #pragma multi_compile_instancing
            struct MaskInput { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 MaskVert(MaskInput input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.position.xyz);
            }
            half4 MaskFrag() : SV_Target { return 1; }
            ENDHLSL
        }

        Pass // 1: contorno
        {
            Name "Contorno"
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag

            half Mask(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_ActorMask, sampler_PointClamp, uv, 0).r; }
            float Eye(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float noise = SmoothNoise(uv * _ScreenParams.xy / 9 + _LineData.w);
                float2 step = _LineData.x * lerp(0.7, 1.15, noise) / _ScreenParams.xy;
                const float2 sides[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };

                half here = Mask(uv);
                half around = here;
                float2 near[4];
                for (int i = 0; i < 4; i++)
                {
                    near[i] = uv + sides[i] * step;
                    around = max(around, Mask(near[i]));
                }
                if (around < 0.5) return 0; // longe de qualquer ator: nada a fazer

                float depth = Eye(uv);
                float3 normal = SampleSceneNormals(uv);
                half outer = 0, inner = 0;
                float closest = depth;
                for (int k = 0; k < 4; k++)
                {
                    half actor = Mask(near[k]);
                    float other = Eye(near[k]);
                    // Silhueta: o vizinho é um ator e está na frente deste ponto.
                    if (actor > 0.5 && depth - other > 0.12 + other * 0.012)
                    {
                        outer = 1;
                        closest = min(closest, other);
                    }
                    // Quina: dois pontos do mesmo ator virados para lados bem diferentes.
                    else if (actor > 0.5 && here > 0.5 && abs(depth - other) < 0.3)
                        inner = max(inner, smoothstep(0.55, 0.2, dot(normal, SampleSceneNormals(near[k]))));
                }
                half ink = max(outer, inner * 0.55);
                ink *= lerp(1, smoothstep(0.12, 0.3, noise), 0.6);                       // pequenas falhas no traço
                ink *= 1 - smoothstep(_LineData.z * 0.35, _LineData.z, closest);          // some de longe
                return half4(_LineColor.rgb, ink * _LineData.y);
            }
            ENDHLSL
        }

        Pass // 2: separa as partes claras
        {
            Name "Claros"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings input) : SV_Target
            {
                float2 texel = 2 / _ScreenParams.xy;
                half3 sum = 0;
                float total = 0;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                    {
                        half3 color = min(Read(input.texcoord + float2(x, y) * texel), 12);
                        half light = Max3(color.r, color.g, color.b);
                        half weight = 1 / (1 + light); // um ponto minúsculo muito claro não pisca
                        sum += color * saturate((light - _HaloData.y) / max(light, 0.001)) * weight;
                        total += weight;
                    }
                return half4(sum / total, 1);
            }
            ENDHLSL
        }

        Pass // 3
        {
            Name "Borrar X"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings input) : SV_Target { return half4(Blur(input.texcoord, float2(8 / _ScreenParams.x, 0)), 1); }
            ENDHLSL
        }

        Pass // 4
        {
            Name "Borrar Y"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings input) : SV_Target { return half4(Blur(input.texcoord, float2(0, 8 / _ScreenParams.y)), 1); }
            ENDHLSL
        }

        Pass // 5: soma o halo tingido
        {
            Name "Halo"
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings input) : SV_Target
            {
                half3 color = Read(input.texcoord);
                // Na película é a camada vermelha que espalha: a força vem do brilho, a cor vem do tom quente.
                half light = Max3(color.r, color.g, color.b);
                return half4(lerp(color, light * _HaloTint.rgb, 0.8) * _HaloData.x, 0);
            }
            ENDHLSL
        }

        Pass // 6: lente e película
        {
            Name "Lente"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 center = uv - 0.5;
                float edge = smoothstep(0.08, 0.5, dot(center, center) * 1.4); // 0 no meio da tela, 1 nos cantos
                float2 shift = center * edge * _LensData.x * 0.012;

                half3 color = half3(Read(uv + shift).r, Read(uv).g, Read(uv - shift).b);
                float blur = edge * _LensData.y;
                if (blur > 0.01)
                {
                    float2 r = blur * 3.2 * (_ScreenParams.y / 1080) / _ScreenParams.xy;
                    half3 soft = 0;
                    const float2 dots[6] = { float2(1, 0), float2(0.5, 0.87), float2(-0.5, 0.87), float2(-1, 0), float2(-0.5, -0.87), float2(0.5, -0.87) };
                    for (int i = 0; i < 6; i++)
                    {
                        float2 at = uv + dots[i] * r;
                        soft += half3(Read(at + shift).r, Read(at).g, Read(at - shift).b);
                    }
                    color = lerp(color, (color + soft) / 7, saturate(blur * 2));
                }

                // Grão: mais forte nos tons médios, some no preto e no branco.
                float2 pixel = floor(uv * _ScreenParams.xy / max(1, _ScreenParams.y / 1080));
                float2 offset = float2(_LensData.w * 37, _LensData.w * 17);
                float noise = Hash(pixel + offset) + Hash(pixel + offset + 91.7) - 1;
                noise = noise * 0.6 + (SmoothNoise((pixel + offset) / 1.8) - 0.5) * 0.8;
                half3 shown = sqrt(max(color, 0));
                half light = saturate(dot(shown, half3(0.3, 0.59, 0.11)));
                shown += noise * _LensData.z * 0.16 * (0.25 + 3 * light * (1 - light));
                shown = max(shown, 0);
                return half4(shown * shown, 1);
            }
            ENDHLSL
        }

        Pass // 7: névoa. Devolve a luz somada (RGB) e quanto da cena ainda aparece (alfa).
        {
            Name "Nevoa"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #define _MAIN_LIGHT_SHADOWS_CASCADE 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _MistData;   // densidade, altura, força do sol, passos
            half4 _MistColor;

            half4 frag(Varyings input) : SV_Target
            {
                float depth = SampleSceneDepth(input.texcoord);
                float3 end = ComputeWorldSpacePosition(input.texcoord, depth, UNITY_MATRIX_I_VP);
                float3 ray = end - _WorldSpaceCameraPos;
                float far = min(length(ray), 130);
                float3 direction = normalize(ray);
                int steps = (int)_MistData.w;
                // Cada ponto da tela começa num lugar um pouco diferente. O borrado da etapa seguinte junta tudo.
                float start = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715))));

                half toSun = dot(direction, _MainLightPosition.xyz);
                half glow = 0.35 + 1.3 * pow(saturate(toSun * 0.5 + 0.5), 5); // mais forte olhando para o sol
                half3 light = 0;
                half seen = 1;
                float last = 0;
                for (int i = 0; i < steps; i++)
                {
                    float t = (i + start) / steps;
                    t = t * t * far; // passos curtos perto da câmera
                    float size = t - last;
                    last = t;
                    float3 at = _WorldSpaceCameraPos + direction * t;
                    float drift = SmoothNoise(at.xz * 0.045 + _Time.y * 0.12) * 0.65 + SmoothNoise(at.xz * 0.13 - _Time.y * 0.2 + at.y * 0.2) * 0.35;
                    float density = _MistData.x * exp(-max(at.y, 0) / _MistData.y) * (0.35 + 1.3 * drift);

                    half cascade = ComputeCascadeIndex(at);
                    float3 place = mul(_MainLightWorldToShadow[cascade], float4(at, 1)).xyz;
                    half sun = cascade > 3.5 || place.z <= 0 || place.z >= 1 ? 1 : SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, place);

                    half faded = exp(-density * size);
                    half3 color = _MistColor.rgb * 0.55 + _MainLightColor.rgb * lerp(half3(1, 1, 1), _MistColor.rgb * 3, 0.45) * (sun * glow * _MistData.z * 0.25);
                    light += color * (seen * (1 - faded));
                    seen *= faded;
                }
                return half4(light, seen);
            }
            ENDHLSL
        }

        Pass // 8: borra a névoa e põe por cima da cena
        {
            Name "Somar nevoa"
            Blend One SrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings input) : SV_Target
            {
                float2 texel = 2 / _ScreenParams.xy;
                float here = LinearEyeDepth(SampleSceneDepth(input.texcoord), _ZBufferParams);
                half4 sum = 0;
                half total = 0.0001;
                for (int x = -1; x <= 2; x++)
                    for (int y = -1; y <= 2; y++)
                    {
                        float2 uv = input.texcoord + (float2(x, y) - 0.5) * texel;
                        float there = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                        half weight = 1 / (0.05 + abs(there - here) / here); // não deixa a névoa do fundo vazar no mecha
                        sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0) * weight;
                        total += weight;
                    }
                return sum / total;
            }
            ENDHLSL
        }

        Pass // 9: TV de tubo
        {
            Name "Tubo"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag

            half3 Line(float2 uv, float2 size)
            {
                // Uma linha da TV: pontos largos, borrados para os lados, com vermelho e azul fora do lugar.
                float2 at = float2(uv.x, (floor(uv.y * size.y) + 0.5) / size.y);
                float dot1 = 1 / size.x;
                half3 sum = 0;
                float total = 0;
                for (int i = -3; i <= 3; i++)
                {
                    float w = exp(-i * i * 0.22);
                    float2 p = at + float2(i * dot1, 0);
                    sum += w * half3(Read(p + float2(dot1 * 1.6, 0)).r, Read(p).g, Read(p - float2(dot1 * 1.6, 0)).b);
                    total += w;
                }
                return sum / total;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float power = _TubeData.x;
                float live = _TubeData.y;
                float time = _TubeData.z;
                float frame = floor(time * 24);
                half3 clean = Read(input.texcoord).rgb;

                // Vidro curvo
                float2 p = input.texcoord * 2 - 1;
                p *= 1 + 0.055 * p.yx * p.yx;
                float2 uv = p * 0.5 + 0.5;
                float2 size = float2(560, 240); // pontos e linhas da TV

                // Tremor de linha e a faixa que desce, puxando a imagem para o lado
                float row = floor(uv.y * size.y);
                float band = frac(uv.y + time * 0.09);
                float pull = smoothstep(0.86, 0.97, band) * (1 - smoothstep(0.97, 1, band));
                uv.x += live * ((Hash(float2(row, frame)) - 0.5) * 0.0022 + pull * (0.012 + 0.02 * (Hash(float2(row, frame + 7)) - 0.5)));

                half3 color = Line(uv, size);
                half3 shown = sqrt(max(color, 0));
                half light = dot(shown, half3(0.3, 0.59, 0.11));
                shown = lerp(shown, light * half3(0.62, 1.12, 0.95), 0.55); // fósforo esverdeado
                shown = shown / (1 + shown * 0.75) * 0.9 + 0.012;                               // preto lavado, pouco contraste

                float beam = abs(frac(uv.y * size.y) - 0.5) * 2;
                shown *= lerp(1.25, 0.25, beam * beam);                      // linhas escuras entre uma e outra
                int column = (int)fmod(input.texcoord.x * _ScreenParams.x / max(1, _ScreenParams.y / 1080), 3);
                shown *= 0.8 + 0.5 * half3(column == 0, column == 1, column == 2); // grade de cor do tubo

                shown += live * (Hash(float2(floor(uv.x * size.x), row) + frame * 3.7) - 0.5) * 0.055;
                shown += pull * 0.03;
                shown *= 1 + live * (Hash(float2(frame, 3)) - 0.5) * 0.04;
                float2 border = smoothstep(1, 0.93, abs(p));
                shown *= border.x * border.y * (1 - 0.35 * dot(p, p) * 0.5);
                shown = max(shown, 0);
                return half4(lerp(clean, shown * shown, power), 1);
            }
            ENDHLSL
        }
    }
}
