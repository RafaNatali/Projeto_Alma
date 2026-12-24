# Pós-processamento: análise e plano

Só vale para a branch `teste/FPS`. Nada em `Docs/` foi alterado.

## O que a direção de arte pede

Fontes: `Docs/ArtDirection/03_Art_Bible_v1.md` (seção 4 e decisões Q5 e Q6), `LLM_CONTEXT.md` e o moodboard de shaders.

- Visual de anime em vídeo dos anos 90, **presente mas moderado**. A régua é o jogo *Orbitals* (REF-10).
- Contorno fino a nanquim **só em quem se move** (mechas, inimigos, pilotos). Cenário pintado, sem linha.
- A linha falha e treme um pouco, e só é redesenhada quando a câmera se move.
- Bloom só no que brilha, e halo quente alaranjado (*halation*) em volta das luzes.
- Grão fino de filme, cores separadas só nas bordas da tela, desfoque leve nas bordas.
- Interface sempre nítida, fora do efeito.

## O que o jogo tinha

| Item | Antes |
| --- | --- |
| Contorno | não existia |
| Halo quente | não existia |
| Bloom | intensidade 0,1 com limiar 0,63: quase invisível e pegando placa clara |
| Cor | sem ajuste nenhum, tudo num cinza esverdeado parecido |
| Grão, lente, desfoque | não existiam |

## O que foi feito

| Etapa | Onde | Como |
| --- | --- | --- |
| Contorno | `FilmFeature.cs`, antes dos transparentes | máscara dos atores (camada de renderização 2, `CelActors` na bíblia), depois profundidade e normais |
| Halo | `FilmFeature.cs`, antes do pós do URP | separa o que passa de 1,05 de brilho, borra em 1/8 da tela e soma em laranja |
| Bloom, cor, vinheta | Volume do URP | sombras puxadas para o azul-petróleo, luzes para o quente, mais contraste |
| Lente e grão | `FilmFeature.cs`, depois do pós | centro da tela intacto por causa da mira. Grão a 12 quadros por segundo |
| Foco da nave | `Volume_Nave` e `ShipInterior.cs` | o foco acompanha a câmera de cada aba |

Arquivos: `Assets/TesteFPS/Render/` (renderer e volumes), `Assets/TesteFPS/Shaders/Filme.shader`, `Assets/TesteFPS/Scripts/Render/`.

O renderer é uma cópia (`Renderer_Filme`), usada só pelas câmeras do teste. A cena `Playground` continua com o `PC_Renderer` de sempre. No `PC_RPAsset` entrou só uma linha: o renderer novo na lista.

## Como regular

Abra `Render/Volume_Filme` (partida e menu) ou `Render/Volume_Nave` (base). Tudo fica no bloco **Filme**. A bíblia manda baixar de 25% a 40% se a mira perder nitidez no dash.

O jogador também regula em Configurações, Gráficos, **Efeito de filme**. A qualidade Baixa desliga o contorno e o halo.

## Custo

Medido no editor, em 1080p, com a horda na tela, ligando e desligando o efeito na mesma cena: entre 0,3 e 0,8 ms por quadro com 106 inimigos. Com 148 inimigos a diferença ficou menor que a variação da própria medida.

## O que ficou de fora

- Sombra em três faixas no mecha do jogador. Os inimigos da horda já têm.
- Efeitos de fumaça e faísca a 12 quadros por segundo (decisão Q5).
- Cenário com pincelada (`EnvGouache`).

São mudanças de material e de efeitos, não de pós-processamento.
