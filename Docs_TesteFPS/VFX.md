# VFX: receita para montar na Unity

Texturas em `Assets/TesteFPS/VFX/Texturas/`. Créditos em `Assets/TesteFPS/VFX/CREDITOS.md` (tudo CC0). Os valores são ponto de partida, ainda não testados em jogo.

## Regras gerais

- **Importação:** Default, sRGB ligado, Alpha Is Transparency ligado, Wrap Clamp, Mip Maps ligados. Só `Linhas_Velocidade` usa Wrap Repeat. Compressão BC7.
- **Material:** URP Particles/Unlit. Bastam dois por textura, no máximo: um **aditivo** e um **alpha**. A cor vem do Start Color, não do material.
- **Arena clara:** o aditivo perde a cor sobre o concreto claro. Por isso fogo, anéis grandes e chamas estão em alpha.
- **Flipbook:** o nome diz a grade, em colunas x linhas. Quadro 0 em cima à esquerda. Texture Sheet Animation em Grid, Whole Sheet, curva linear de 0 a 1. Quadros por segundo = quadros ÷ duração. O padrão é 12 e a fumaça pesada usa 6, como pede o Art Bible.
- **Folhas 2x2:** são variações, não animação. Frame over Time constante em 0 e Start Frame fixo ou sorteado.
- **Escala em curva**, sempre começando rápido e terminando devagar. Sem gravidade, luz, colisão ou sombra, a menos que a linha diga.
- **Limite:** morte comum é 1 sistema com até 3 partículas. Acima de 12 efeitos do jogador na tela, baixar a opacidade para 40%.
- **Pool:** um ParticleSystem compartilhado por efeito frequente, com `Emit()`, como já é feito com os destroços.

## Cores

| Uso | Hex |
| --- | --- |
| Jogador, energia | `#88E5F2`, forte `#2EE6F2` |
| Fogo do jogador | `#FFB45C` (escolha minha: mais claro que o laranja inimigo, para não parecer aviso) |
| Inimigo e perigo | `#FF3B2F`, explosão `#FF7A1A` |
| Sombra | preto `#020204`, violeta `#C44DFF`, ouro `#FFE066` |
| Fumaça | `#6B7480` |
| Comum, incomum, raro, lendário | `#9AA6B2`, `#7FD1A0`, `#5C9DFF`, `#F2F5F7` com miolo `#020204` |

## Folhas que são variações

| Textura | Quadros |
| --- | --- |
| `Raio_1x4` | 0 e 1 raio simples, 2 e 3 raio trançado. Cada linha é uma faixa inteira na horizontal |
| `Corte_2x2` | 0 arco longo, 1 duplo fino, 2 duplo forte, 3 lâmina reta. 0 a 2 giram em volta do centro do quadro |
| `Descarga_2x2` | 0 e 1 fortes, 2 e 3 fracas |
| `Raridade_2x2` | 0 comum, 1 incomum, 2 raro, 3 lendário |
| `Simbolos_2x2` | 0 cruz (reparo), 1 seta (subir de nível), 2 energia (célula), 3 escudo |

## 1. Almas e progresso

| Efeito | Textura | Quadros e fps | Cor | Blend | Duração | Tamanho | Partículas | Movimento e escala |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sucção de alma | a esfera `Alma` já existente, com Trail usando `Brilho` | fixo | `#88E5F2` | aditivo | trail 0,15 s | 0,25 m de largura | 0 | Trail afina de 1 a 0 |
| Coleta de alma | `Impacto_4x2` | quadros 1 a 5, 12 | `#88E5F2` | aditivo | 0,4 s | 0,6 m | 1; no máximo 10 por segundo | Preso ao mecha, escala 0,6 → 1 |
| Coletor ou Sucção (todas as almas) | `Vortice_4x4` | 16, 16 | `#2EE6F2` | alpha 60% | 1 s | 8 m, deitado no chão | 1 | Escala 1,2 → 0,3, gira 90° |
| Subir de nível: chão | `Anel` | fixo | `#88E5F2` | aditivo | 0,5 s | 1 → 7 m, deitado | 1 | Abre rápido, alpha 1 → 0 |
| Subir de nível: setas | `Simbolos_2x2`, quadro 1 | fixo | `#F2F5F7` | alpha | 0,7 s | 0,4 m | 5 | Sobe 2 m/s em círculo de 1,5 m, some no fim |
| Carta escolhida | `Raios` | fixo | cor da raridade | aditivo | 0,35 s | 3 m | 1 | Escala 0,4 → 1,3, gira 20° |
| Evolução escolhida | `Raios` e `Vortice_4x4` | 16, 16 | `#F2F5F7` e `#2EE6F2` | aditivo | 1 s | 5 m | 1 + 1 | Vórtice fecha, raios abrem aos 0,6 s |

## 2. Inimigos e chefes

| Efeito | Textura | Quadros e fps | Cor | Blend | Duração | Tamanho | Partículas | Movimento e escala |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Morte comum** | `Impacto_4x2` | 8, 16 | `#FF7A1A` | aditivo | 0,5 s | 1,8 a 2,6 m | **3 em 1 sistema** | Rotação sorteada, espalha 0,3 m, escala 0,8 → 1,1. Destroços já existentes completam |
| Morte de elite | `Explosao_4x4` | 16, 16 | `#FF7A1A` | alpha | 1 s | 5 m | 1 | Escala 0,8 → 1,1 |
| Morte de elite: faíscas | `Faisca_4x2` | 8, 16 | `#FFFFFF` | aditivo | 0,5 s | 3 a 4 m | 3 | Rotação sorteada, parado |
| Morte de chefe, fase 1 (0 a 1,2 s) | `Explosao_4x4` | quadros 0 a 9, 16 | `#FF7A1A` | alpha | 0,6 s | 2 a 3 m | 8, uma a cada 0,15 s | Pontos sorteados no corpo |
| Fase 2 (1,2 a 1,6 s) | `Vortice_4x4` | quadros 8 a 15, 20 | `#F2F5F7` | alpha | 0,4 s | 8 → 1 m | 1 | Fecha no centro, depois 0,1 s de silêncio |
| Fase 3 (1,7 s): bola | `Explosao_4x4` | 16, 12 | `#FF7A1A` | alpha | 1,3 s | 14 m | 1 | Escala 0,6 → 1,2 |
| Fase 3: anel | `Anel` | fixo | `#F2F5F7` | aditivo | 0,6 s | 2 → 24 m, deitado | 1 | Abre rápido, alpha 1 → 0 |
| Fase 3: fumaça | `Fumaca_4x4` | 16, 6 | `#6B7480` | alpha | 2,6 s | 4 a 6 m | 8 | Sobe 1 m/s, escala 0,7 → 1,3, alpha some no último terço |
| Chegada de chefe: chão | `Circulo_Chao` | fixo | `#FF3B2F` | alpha | 1,5 s | 10 m, deitado | 1 | Escala 1,3 → 1, pisca a 6 fps |
| Chegada de chefe: coluna | `Feixe_Vertical` | fixo | `#FF3B2F` | aditivo | 1 s | 5 × 25 m, base no chão | 1 | Largura 0 → 1 → 0 |
| Chegada de chefe: pouso | `Fumaca_4x4` | 16, 12 | `#6B7480` | alpha | 1,3 s | 3 a 4 m | 8 | Sai em círculo a 6 m/s e freia |
| Investida: aviso | o `Aviso` atual, em faixa | – | `#FF3B2F` | – | 0,8 s | 25 m de comprimento | 0 | Sem mudança |
| Investida: corrida | `Linhas_Velocidade` | rola a 3 voltas por segundo | `#FF3B2F` | aditivo 60% | enquanto corre | 5 × 3 m | 2 quads cruzados atrás do corpo | Alpha 0 → 1 em 0,1 s e volta no fim |
| Chuva: projétil caindo | `Feixe_Vertical` | fixo | `#FF7A1A` | aditivo | 0,25 s | 0,8 × 8 m | 1 por círculo | Desce a 60 m/s, só no fim do aviso |
| Chuva: impacto | `Explosao_4x4` | quadros 1 a 12, 18 | `#FF7A1A` | alpha | 0,67 s | igual ao círculo de dano | 1 por círculo | Escala 0,8 → 1 |
| Onda no chão | `Anel_Fogo_4x4` | 16 em loop, 12 | `#FF3B2F` | alpha | igual à onda | diâmetro igual ao dano | 1, deitado, a 0,2 m | Escala linear, guiada pelo código da onda |

O tamanho de aviso, onda e chuva tem de vir do raio de dano. O anel desenhado ocupa cerca de 75% da largura de `Anel` e `Circulo_Chao` e 92% da de `Anel_Fogo_4x4`: para um diâmetro de 10 m, use quads de 13,3 m e 10,9 m.

## 3. Módulos

| Efeito | Textura | Quadros e fps | Cor | Blend | Duração | Tamanho | Partículas | Movimento e escala |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Morteiro: rastro | `Fumaca_4x4` | 16, 12 | `#6B7480` | alpha | 0,6 s | 0,5 m | 12 por segundo por bomba | Parada no ar, escala 1 → 0,2 |
| Morteiro: explosão | `Explosao_4x4` | 16, 16 | `#FFB45C` | alpha | 1 s | 8 m (dano em 4 m de raio) | 1 | Escala 0,7 → 1 |
| Arco elétrico: raio | `Raio_1x4` em LineRenderer | troca de linha a 12 fps | `#88E5F2` | aditivo | 0,2 s | 0,8 m de largura | 0; no máximo 12 linhas | Largura 1 → 0,3 |
| Arco elétrico: acerto | `Descarga_2x2` | sorteado | `#88E5F2` | aditivo | 0,15 s | 1,5 m | 1 por salto | Rotação sorteada, escala 1 → 1,2 |
| Anel orbital: serras | `Serra` em quad, deitado | fixo | `#D8D6CF` | alpha | sempre | 1,2 m | 2 a 4 quads a 5 m | Gira 720° por segundo no próprio eixo |
| Anel orbital: rastro | Trail com `Brilho` | fixo | `#88E5F2` | aditivo | 0,12 s | 0,6 → 0 m | 0 | Afina até o fim |
| Rastro de fogo | `Chamas_4x4` | 16 em loop, 12 | `#FFB45C` | alpha | 3 s | 2,5 × 1,6 m, base no chão | 1 por metro, até 24 | Quadro inicial sorteado, escala 0 → 1 em 0,15 s e → 0 nos últimos 0,5 s |
| Campo térmico | `Anel_Fogo_4x4` | 16 em loop, 12 | `#FFB45C` | alpha 25% a 70%, conforme o calor | sempre | quad de 13 m (6 m de raio), deitado | 1 | Segue o mecha, gira 20° por segundo |
| Torreta: clarão | `Faisca_4x2` | quadros 0 a 2, 24 | `#88E5F2` | aditivo | 0,12 s | 0,7 m | 1 | No cano |
| Torreta: bala | Trail com `Brilho` | fixo | `#88E5F2` | aditivo | 0,08 s | 0,15 m | 0 | Afina até o fim |
| Torreta: acerto | `Faisca_4x2` | quadros 1 a 7, 24 | `#88E5F2` | aditivo | 0,3 s | 1 m | 1 | Rotação sorteada |
| Lâmina | `Corte_2x2`, quadro 0; no golpe final, 2 | fixo | `#88E5F2` | aditivo | 0,2 s | 6 m | 1 | Gira 120° no sentido do golpe, alpha 1 → 0 no terço final |
| Óptica: crítico | `Mira_Critico` | fixo | `#F2F5F7` | aditivo | 0,2 s | 1,2 m | 1; no máximo 10 por segundo | Escala 1,5 → 0,8, gira 45° |

**Linha do `Raio_1x4`:** tiling Y 0,25 e offset Y 0, 0,25, 0,5 ou 0,75. O offset 0,75 é a linha 0. Texture Mode em Stretch.

## 4. Evoluções

| Evolução | O que muda |
| --- | --- |
| FORNALHA | Tiro explode com `Explosao_4x4` `#FFB45C`, quadros 1 a 9, 0,5 s, 6 m, 1 partícula. Se passar de 6 por segundo, usar `Impacto_4x2` |
| ENXAME | Mesmo míssil, com rastro `Brilho` `#2EE6F2`. Explosão com 60% do tamanho |
| SENTINELA | Torreta em `#2EE6F2`, bala com 0,25 m de largura e `Anel` de 1 m no acerto, 0,2 s |
| BARRAGEM | Morteiro em sequência, uma explosão a cada 0,08 s. `Fumaca_4x4` só em metade das bombas |
| TEMPESTADE | `Raio_1x4`, linhas 2 e 3, 1,4 m, `#F2F5F7`. No crítico, `Mira_Critico` |
| ÉGIDE | 6 serras em `#2EE6F2` e `Anel_Energia_4x4` deitado, quad de 12,5 m, 12 fps, alpha 40%. Bala destruída: `Faisca_4x2` de 0,6 m |
| REENTRADA | Fim do dash: `Explosao_4x4` de 12 m, 1 s, e `Anel` de 2 → 16 m. Chamas por 5 s, em `#FFD9A0` |
| COLAPSO | `Vortice_4x4` fecha em 0,3 s, de 8 para 1 m. Depois, `Anel_Fogo_4x4` abre de 1 para 26 m em 0,5 s, `#FFB45C` |

## 5. Powerups

| Efeito | Textura | Quadros e fps | Cor | Blend | Duração | Tamanho | Partículas | Movimento e escala |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Brilho por raridade | `Raridade_2x2`, quadro 0 a 3 | fixo | cor da raridade | aditivo | loop de 1,5 s | 1 / 1,3 / 1,7 / 2,2 m | 1 | Pulsa de 0,9 a 1,1. Lendário leva antes um `Brilho` `#020204` em alpha de 1,2 m |
| Feixe de item no chão | `Feixe_Vertical` | fixo | cor da raridade | aditivo | sempre, até 30 s | 0,5 × 3 / 5 / 8 / 12 m | 1 quad virado para a câmera só no eixo Y | Pulsa alpha de 0,6 a 0,9; pisca a 6 fps nos últimos 5 s |
| Contêiner quebrando | `Faisca_4x2` e destroços atuais | 8, 16 | `#D8D6CF` | aditivo | 0,5 s | 3 m | 2 | Rotação sorteada |
| Contêiner: poeira | `Fumaca_4x4` | 16, 12 | `#9AA6B2` | alpha | 1,3 s | 1,5 a 2 m | 4 | Sai a 2 m/s, escala 0,6 → 1,2 |
| Pulso orbital: feixe | `Feixe_Vertical` | fixo | `#F2F5F7` | aditivo | 0,5 s | 10 × 60 m | 1 | Largura 0,1 → 1 → 0 |
| Pulso orbital: onda | `Anel` | fixo | `#F2F5F7` | aditivo | 0,8 s | 4 → 105 m, deitado (dano em 40 m de raio) | 1 | Abre rápido. Sem explosão por inimigo: só `Impacto_4x2` nos 20 mais perto |
| Interferência: onda | `Anel_Energia_4x4` | 16, 20 | `#5C9DFF` | alpha | 0,8 s | 2 → 40 m, deitado | 1 | Abre linear, alpha some no fim |
| Interferência: inimigo parado | `Descarga_2x2` | sorteado a 6 fps | `#5C9DFF` | aditivo | 6 s | 1,2 m | 1 por inimigo, só até 25 m e no máximo 30 | Presa ao inimigo |
| Blindagem de fase | `Anel_Energia_4x4` | 16 em loop, 12 | `#F2F5F7` | aditivo 50% | 6 s | 5 m, um em pé e um deitado | 2 | Segue o mecha, pisca no último 1 s. Em primeira pessoa, só o deitado |
| Placa extra | `Simbolos_2x2`, quadro 3 | fixo | `#5C9DFF` | alpha | 0,6 s | 1,2 m | 1 | Escala 1,6 → 1 e some |
| Reparo | `Simbolos_2x2`, quadro 0 | fixo | `#9AA6B2` | alpha | 0,8 s | 0,3 a 0,5 m | 6 | Sobe 1,5 m/s em círculo de 1,2 m |
| Célula | `Simbolos_2x2`, quadro 2 | fixo | `#9AA6B2` | alpha | 0,6 s | 1 m | 1 | Escala 0,6 → 1,1 e some |

## 6. Engrama, extração e Sombra

| Efeito | Textura | Quadros e fps | Cor | Blend | Duração | Tamanho | Partículas | Movimento e escala |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Engrama no chão | `Raridade_2x2` atrás de uma malha de poliedro | fixo | cor da raridade | aditivo | sempre | 1,5 m | 1 | Gira 30° por segundo. O poliedro separa do powerup |
| Engrama: feixe | `Feixe_Vertical` | fixo | cor da raridade | aditivo | sempre | 0,7 × 10 m | 1 | Alpha pulsa de 0,6 a 1 |
| Extração: círculo | `Circulo_Chao` | fixo | `#88E5F2` | alpha | 60 s | quad com 1,33 × o diâmetro da zona | 1, deitado | Gira 10° por segundo; pisca nos últimos 10 s |
| Extração: coluna | `Feixe_Vertical` | fixo | `#88E5F2` | aditivo 50% | 60 s | 8 × 50 m | 1 | Alpha sobe com os 6 s de espera |
| Extração: concluída | `Vortice_4x4` | 16, 16 | `#F2F5F7` | alpha | 1 s | 12 m, deitado | 1 | Escala 1,2 → 0,2 |
| Sombra: corpo e rastro | `Sombra_4x4` | 16 em loop, 6 | **branco** (a cor já está na textura) | **alpha** | 1 s | 1,5 a 2,5 m | 10 por segundo, até 16 | Sobe 0,8 m/s, escala 1 → 0,3 |
| Sombra: surgir | `Sombra_4x4` | 16, 12 | branco | alpha | 1,3 s | 2 a 4 m | 14 | Nasce num raio de 6 m e converge |
| Sombra: dissolver | `Sombra_4x4` | 16, 12 | branco | alpha | 1,3 s | 1 a 3 m | 16 | Sai do corpo a 3 m/s para cima, escala 1 → 0. O corpo encolhe junto |
| Sombra: chamas no corpo | `Chamas_4x4` | 16 em loop, 12 | `#C44DFF` | alpha | fase 3 | 3 × 2 m | 3 | Preso ao corpo |
| Sombra: anéis | `Anel_Energia_4x4` | 16 em loop, 12 | `#FFE066` | alpha | fase 3 | 3 a 6 m | 3 | Eixos diferentes, 60° por segundo |
| Eco: cópia | `Sombra_4x4` | 16, 12 | branco | alpha | 0,6 s | 2 m | 6 | Fica no caminho da investida e encolhe |
| Feixe varrendo: aviso | o `Aviso` atual, em faixa | – | `#FF3B2F` | – | 1 s | – | 0 | Sem mudança |
| Feixe varrendo: miolo | `Linhas_Velocidade` em LineRenderer | rola a 4 voltas por segundo | `#FF3B2F`; na Sombra, `#C44DFF` | aditivo | tempo da varredura | 1,2 m de largura | 0 | Largura 0 → 1 em 0,1 s. Texture Mode em Tile |
| Feixe varrendo: borda | segundo LineRenderer sem textura | – | `#F2F5F7`; na Sombra, `#020204` | alpha | igual | 0,5 m | 0 | No centro do primeiro |
| Feixe varrendo: ponta | `Descarga_2x2` | sorteado a 12 fps | cor do feixe | aditivo | igual | 2 m | 1 | Segue o ponto de contato |

O Sombra é o único que usa violeta e ouro. Não tinja efeito do jogador com essas cores.

## Pontos fracos

- `Anel_Energia_4x4`, `Anel_Fogo_4x4` e `Chamas_4x4` vêm de arte em pixel, com serrilhado visível de perto. Ajuda o ar gráfico, mas o campo de 12 m em primeira pessoa precisa ser visto em jogo.
- `Serra` tem contorno escuro próprio. Em aditivo ele some.
- `Faisca_4x2` abre mais para cima e à direita. A rotação sorteada disfarça.
- Engrama precisa de uma malha simples de poliedro; não há textura para isso.
- Os loops de 16 quadros foram tirados de 30 e 64. A medição quadro a quadro não mostrou salto maior na emenda, mas ninguém viu em movimento.
