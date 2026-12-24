# Sons e músicas da horda

Arquivos em `Assets/TesteFPS/Audio/Horda/` e `Assets/TesteFPS/Musica/`. Origem e licença de cada um: [Audio/Horda/CREDITOS.md](../Assets/TesteFPS/Audio/Horda/CREDITOS.md) e [Musica/CREDITOS.md](../Assets/TesteFPS/Musica/CREDITOS.md).

**Ninguém ouviu estes sons ainda.** Foram escolhidos por nome, descrição, espectro e medidas. Os volumes são calculados, não testados no jogo.

## Efeitos

- **Força:** o trecho mais alto de 400 ms, em LUFS. Em sons com menos de 400 ms, o silêncio em volta entra na conta.
- **No jogo:** força + volume + ganho atual do grupo no `Mixer_Teste` (Armas −3,5, Explosoes +1,5, Interface −3, Movimento −3, Inimigos −2 dB). Não inclui distância, EQ nem compressão do mixer.
- **Para comparar:** o tiro do mecha (volume 0,44) dá −23 e a explosão comum (0,65) dá cerca de −16.

| Som | Duração (s) | Canais | Pico (dBFS) | RMS (dB) | Força (LUFS) | Silêncio inicial (ms) | Volume | Grupo | Toca em | No jogo (LUFS) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `Alma_Coleta` | 0.18 | mono | -3.0 | -16.1 | -18.1 | 0 | 0.25 | Interface | 2D | -33 |
| `Nivel_Subiu` | 2.20 | estéreo | -3.0 | -19.2 | -11.6 | 0 | 0.48 | Interface | 2D | -21 |
| `Carta_Escolhida` | 0.75 | estéreo | -3.0 | -22.3 | -16.2 | 0 | 0.64 | Interface | 2D | -23 |
| `Caixa_Aparece` | 1.29 | mono | -3.0 | -23.5 | -19.5 | 0 | 0.94 | Interface | 3D | -23 |
| `Caixa_Aberta` | 1.80 | estéreo | -3.0 | -22.1 | -12.2 | 0 | 0.57 | Interface | 2D | -20 |
| `Chefe_Aviso` | 1.00 | mono | -3.0 | -13.2 | -8.9 | 0 | 0.47 | Explosoes | 2D | -14 |
| `Chefe_Chega` | 3.80 | estéreo | -3.0 | -21.2 | -15.0 | 0 | 0.84 | Explosoes | 2D | -15 |
| `Chefe_Investida` | 1.30 | mono | -3.0 | -15.1 | -11.9 | 0 | 0.70 | Inimigos | 3D | -17 |
| `Chefe_Onda` | 1.40 | mono | -3.0 | -14.9 | -11.8 | 0 | 0.52 | Explosoes | 3D | -16 |
| `Chefe_Explosao` | 2.60 | mono | -3.0 | -16.7 | -13.7 | 0 | 0.73 | Explosoes | 3D | -15 |
| `Torreta_Tiro` | 0.20 | mono | -3.0 | -18.7 | -20.7 | 0 | 0.46 | Armas | 3D | -31 |
| `Cerco` | 1.91 | estéreo | -3.0 | -16.9 | -12.9 | 0 | 0.70 | Interface | 2D | -19 |
| `Horda_Final` | 3.95 | estéreo | -3.0 | -18.1 | -12.6 | 0 | 0.86 | Interface | 2D | -17 |
| `Extracao` | 4.20 | estéreo | -3.0 | -18.0 | -13.4 | 0 | 0.66 | Interface | 2D | -20 |
| `Fatura` | 1.79 | estéreo | -3.0 | -19.9 | -12.1 | 0 | 0.57 | Interface | 2D | -20 |
| `Evolucao` | 3.00 | estéreo | -3.0 | -18.8 | -12.2 | 0 | 0.72 | Interface | 2D | -18 |
| `Engrama_Cai` | 1.20 | mono | -3.0 | -17.8 | -11.3 | 0 | 0.33 | Interface | 3D | -24 |
| `Engrama_Coletado` | 1.00 | estéreo | -3.0 | -23.0 | -16.1 | 0 | 0.71 | Interface | 2D | -22 |
| `Engrama_Decodifica` | 3.40 | estéreo | -3.0 | -20.8 | -9.7 | 0 | 0.39 | Interface | 2D | -21 |
| `Morteiro_Lanca` | 0.80 | mono | -3.0 | -24.5 | -21.2 | 0 | 0.69 | Armas | 3D | -28 |
| `Morteiro_Explode` | 1.30 | mono | -3.0 | -20.4 | -15.6 | 0 | 0.71 | Armas | 3D | -22 |
| `Arco_Eletrico` | 0.42 | mono | -3.0 | -23.0 | -21.7 | 0 | 0.65 | Armas | 3D | -29 |
| `Anel_Corte` | 0.24 | mono | -3.0 | -19.4 | -20.4 | 0 | 0.39 | Armas | 3D | -32 |
| `Rastro_Fogo` | 5.00 | mono | -3.0 | -18.5 | -15.1 | 0 | 0.21 | Armas | 3D | -32 |
| `Campo_Loop` | 5.24 | mono | -3.0 | -13.6 | -13.6 | 0 | 0.11 | Armas | 3D | -36 |
| `Lamina_Corte` | 0.54 | mono | -3.0 | -17.0 | -15.7 | 0 | 0.46 | Armas | 3D | -26 |
| `Jazida_Loop` | 3.20 | mono | -3.0 | -17.3 | -16.8 | 0 | 0.31 | Interface | 3D | -30 |
| `Extracao_Carrega` | 6.00 | estéreo | -3.0 | -23.0 | -12.9 | 0 | 0.44 | Interface | 2D | -23 |
| `Soldado_Rajada` | 0.50 | mono | -3.0 | -18.1 | -16.6 | 0 | 0.60 | Inimigos | 3D | -23 |
| `Artilharia_Lanca` | 1.70 | mono | -3.0 | -21.6 | -17.9 | 0 | 0.78 | Inimigos | 3D | -22 |
| `Blindado_Defende` | 0.50 | mono | -3.0 | -19.2 | -18.0 | 0 | 0.40 | Inimigos | 3D | -28 |
| `Sombra_Aparece` | 4.20 | estéreo | -3.0 | -21.3 | -11.4 | 0 | 0.59 | Inimigos | 2D | -18 |
| `Sombra_Tiro` | 0.50 | mono | -3.0 | -16.8 | -15.7 | 0 | 0.61 | Inimigos | 3D | -22 |
| `Sombra_Feixe` | 3.00 | mono | -3.0 | -17.2 | -15.7 | 0 | 0.96 | Inimigos | 3D | -18 |
| `Interface_Equipar` | 0.60 | estéreo | -3.0 | -17.5 | -12.5 | 0 | 0.42 | Interface | 2D | -23 |
| `Interface_Negado` | 0.42 | estéreo | -3.0 | -19.6 | -16.5 | 0 | 0.60 | Interface | 2D | -24 |
| `Dinheiro_Abate` | 0.60 | estéreo | -3.0 | -27.1 | -19.2 | 0 | 0.36 | Interface | 2D | -31 |

### Como usar
- `Chefe_Aviso`, `Chefe_Chega`, `Chefe_Onda` e `Chefe_Explosao` ficam em **Explosoes** porque é esse grupo que abaixa a música e o grupo Armas. `Chefe_Aviso` precisa tocar com `PlayImportant`, para não ser cortado.
- `TesteAssets` manda para Interface todo som que não estiver em um `SetGroup`. Os sons de Armas, Inimigos e Explosoes precisam entrar lá.
- `Morteiro_Explode` fica em **Armas**. Em Explosoes, a música abaixaria a cada bomba.
- `Alma_Coleta`: tom de 0,9 a 1,5. Acima disso fica agudo demais.
- `Rastro_Fogo`, `Campo_Loop` e `Jazida_Loop` são loops. Um de cada por vez basta, com 0,2 s de entrada e saída no volume.
- `Extracao_Carrega` tem 6 s e sobe até o fim, igual ao tempo no círculo. Pare o som se o jogador sair.
- `Chefe_Investida` chega ao pico em 0,47 s e `Chefe_Explosao` em 0,34 s, mas a explosão já começa forte.
- `Soldado_Rajada` já tem os 3 tiros, com 0,11 s entre eles. Toque uma vez por rajada.
- `Sombra_Feixe` dura 3 s. Ajuste se o feixe tiver outra duração.

## Músicas

| Música | Duração (s) | Canais | Pico (dBFS) | RMS (dB) | Média (LUFS) | Volume | Com o volume (LUFS) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Musica_Treino.flac` | 153.60 | estéreo | -4.8 | -22.2 | -20.5 | 0.28 | -31.5 |
| `Musica_Combate.flac` | 112.00 | estéreo | -0.1 | -14.0 | -13.2 | 0.13 | -31.0 |
| `Musica_Combate_2.ogg` | 98.00 | estéreo | 0.3 | -14.2 | -11.9 | 0.11 | -31.0 |
| `Musica_Chefe.ogg` | 112.00 | estéreo | -0.9 | -13.6 | -11.0 | 0.11 | -30.0 |
| `Musica_Sombra.ogg` | 130.91 | estéreo | -1.2 | -13.8 | -11.3 | 0.12 | -30.0 |
| `Musica_Base.flac` | 74.01 | estéreo | -3.1 | -22.2 | -20.1 | 0.26 | -32.0 |

Todas no grupo **Musica** (+1,2 dB). Os dois primeiros volumes são os que o jogo já usa.

### A música de combate serve para 10 minutos?
Sozinha, não. `Musica_Combate` tem 112 s: repetiria mais de 5 vezes em 10 minutos e mais de 10 num contrato de 20, quase sem mudança de intensidade (de −13 a −15 dB do começo ao fim). Por isso entrou a `Musica_Combate_2`, também a cerca de 120 BPM.

Sugestão, com os horários do plano:

| Momento | Etapa 1 (5 min) | Contrato completo (20 min) | Música |
| --- | --- | --- | --- |
| Início | 0:00 | 0:00 | Musica_Combate |
| Miniboss e chefe | 2:30 e 5:00 | 3:00, 6:00, 8:30, 11:00, 14:00 e 17:00 | Musica_Chefe |
| Depois de cada um | 2:30 em diante | alternando | Musica_Combate_2, depois Musica_Combate |
| Silhueta no prédio | não tem | 10:15 | 5 s sem música |
| Chefe Sombra | não tem | 20:00 | Musica_Sombra |

### Emendas
| Loop | Resultado |
| --- | --- |
| Musica_Chefe, Musica_Sombra | O autor diz que são feitas para loop. Sem salto na onda e sem silêncio nas pontas. O volume cai uns 3 dB no fim e volta no primeiro tempo |
| Musica_Combate_2 | Sem salto e sem silêncio. A página não diz que é loop; a duração exata de 98 s indica que sim |
| Musica_Base | Loop montado aqui, com 3 s de transição. Está em FLAC porque a versão OGG ganhava um estalo na emenda. É a que mais precisa ser ouvida na Unity, que comprime de novo ao importar |
| Rastro_Fogo, Campo_Loop, Jazida_Loop | Sem salto |

## O que ouvir primeiro
1. `Alma_Coleta` repetida 30 vezes com o tom subindo.
2. `Chefe_Aviso` no meio da horda: tem que passar por cima de tudo.
3. `Chefe_Chega`, `Cerco` e `Horda_Final`: usam trechos da mesma sirene e podem se confundir.
4. A volta da `Musica_Base`.
5. `Anel_Corte`, `Dinheiro_Abate` e `Extracao_Carrega`: têm bastante agudo e podem cansar.
