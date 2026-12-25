# Plano: gravidade zero, armas corpo a corpo e mais conteúdo

Escrito em 25/12/2026. Todos os números são **provisórios**: servem para começar a jogar e ajustar.

## 1. O que foi pedido e como foi entendido

| Pedido | Leitura usada |
| --- | --- |
| Arena de combate aéreo com gravidade zero | Um lugar novo no mapa de contratos, em **Órbita e Cinturões**, com contrato de 20 e de 5 minutos |
| Mecânicas de gravidade zero só em mapas de gravidade zero | Uma chave única (`ZeroGravity.Active`), ligada só por essa arena. Sem ela, todo o código antigo segue igual |
| Dobro de powerups e peças | 22 viram 44 powerups; 20 viram 40 peças. Valem no jogo todo |
| Inimigos novos exclusivos da arena | 5 comuns, 2 minibosses, 1 chefe e 1 chefe final que só existem nela |
| Novas armas | 17 viram 34: 9 de tiro e **8 corpo a corpo** |
| Corpo a corpo com mecânicas exclusivas | Família nova, sem balas e sem superaquecimento (seção 6) |
| Trocar a habilidade dos mísseis | 6 habilidades, escolhidas no Hangar (seção 7) |

## 2. O que os jogos de benchmark ensinam

| Jogo | O que ele faz | O que foi aproveitado |
| --- | --- | --- |
| Zone of the Enders: The 2nd Runner | Um botão sobe, outro desce, o dash vale em qualquer direção | Pular = subir, botão novo = descer, dash em 3D |
| Armored Core VI | Sobe no botão de pulo; o avanço rápido segue a câmera; a mira ajuda a seguir quem se move em 3D | Para a frente = para onde a câmera olha. A trava de mira existente já funciona em 3D |
| Space Junkies | Gravidade zero pura enjoa. Eles cortaram a inércia, mantiveram um "em cima" claro e fizeram arenas esféricas com cobertura | O mecha nunca fica de cabeça para baixo, freia sozinho, e a arena tem destroços como cobertura e referência |
| Sublevel Zero | Endireita a nave sozinho e usa luz e objetos para orientar | Sol fixo e anel quebrado sempre à vista |
| Gundam Battle Operation 2 | Nos mapas de espaço, o pulo vira subir e o agachar vira descer | Mesmos dedos do mapa com gravidade |

Fontes: [ZOE 2](https://almarsguides.com/retro/walkthroughs/ps2/games/zoneoftheenders2the2ndrunner/misc/controls/), [ZOE 1](https://www.konami.com/games/zoe/english/system/system1.html), [crítica à câmera de ZOE](https://www.destructoid.com/reviews/review-zone-of-the-enders-the-2nd-runner-mars/), [controles do AC6](https://samurai-gamers.com/armored-core-6-fires-of-rubicon/game-controls-59/), [Space Junkies](https://developers.meta.com/vr/blog/space-junkies-locomotion-level-design/), [Sublevel Zero](https://80.lv/articles/the-creation-of-procedural-shooter-sublevel-zero), [corpo a corpo do AC6](https://game8.co/games/armored-core-6/archives/424849), [mísseis do AC6](https://samurai-gamers.com/armored-core-6-fires-of-rubicon/back-weapons-list/). O caso do Gundam veio só do resumo da busca. Dos guias de corpo a corpo e de mísseis saíram os **tipos** (lâmina, estaca, bastão de choque, plasma, fragmentação, vertical); os números e as regras daqui são próprios.

## 3. Voo

| Comando | Teclado | Controle | Com gravidade |
| --- | --- | --- | --- |
| Voar | WASD, na direção da câmera | Analógico esquerdo | Andar |
| Subir | Espaço | A | Pular |
| Descer | Ctrl | X | Não faz nada |
| Dash | Shift, nas 6 direções | B | Só na horizontal |

- 24 m/s, aceleração 70, freio 34: para em menos de 1 segundo.
- Voar não gasta propulsor. O dash continua custando energia.
- Fora do limite (elipse de 105 x 58 x 105 m) o mecha é empurrado de volta aos poucos. Não há parede invisível seca.
- O corpo inclina na direção do voo; a câmera fica sempre em pé.

## 4. O resto do jogo sem chão

- **Inimigos:** perseguem, se separam e desviam de destroços em 3D. Nascem numa casca em volta do jogador, fora da vista, e vêm voando.
- **Almas, engramas, powerups, caixas e contêineres:** flutuam onde surgem. Pegar usa a distância em 3D.
- **Jazida, coletor, terminal e extração:** viram esferas.
- **Avisos de ataque:** esfera (explosão) e linha (investida, tiro de precisão), no lugar das marcas no chão.
- **Módulos:** morteiro vai direto ao grupo, campo vira esfera, rastro queima no ar, anel gira inclinado.
- **Radar:** um traço em cima ou embaixo do ponto mostra quem está acima ou abaixo. O marcador da extração mostra a diferença de altura.

## 5. Arena "Cemitério de Colônias" (concept C28)

Céu preto com estrelas, sem névoa, sol branco e duro. Um cilindro de colônia partido, costelas de treliça, blocos de prédios deitados e estilhaços de espelho solar. O centro é aberto para lutar, e as coberturas ficam em três camadas de altura. Os objetos escurecem aos poucos com a distância, de 40 m até o preto a 600 m (`Orbit Fade` em `ContractArena`).

| Inimigo | Papel |
| --- | --- |
| RÊMORA | Enxame: vem em bando e bate |
| ZÊNITE | Fica acima ou abaixo do jogador e atira: obriga a olhar para cima e para baixo |
| ESPORÃO | Mostra uma linha e investe nela |
| OURIÇO | Mina lenta: explode numa esfera e machuca também os outros inimigos |
| FAROLEIRO | Atirador de longe, com linha de mira antes do tiro |
| GUINDASTE (miniboss) | Leque de balas e investida |
| COLMEIA (miniboss) | Solta Rêmoras e esferas de balas |
| ARÍETE (chefe) | Investidas em sequência e explosões em esfera |
| ZELADOR (chefe final) | Junta tudo e varre a arena com feixes |

Nomes e textos não contam nada da história além do que o jogo já mostra.

## 6. Armas

**Corpo a corpo (8).** Mecânicas só delas:

1. **Investida:** o golpe puxa o mecha até o alvo travado.
2. **Combo:** três golpes; o terceiro é mais forte e empurra.
3. **Golpe carregado:** segurar o tiro solta a técnica da arma.
4. **Corta-balas:** a lâmina destrói as balas inimigas que cruzarem o golpe.
5. **Ímpeto:** no lugar do calor. Acertar enche, parar esvazia, e quanto mais cheio, mais rápido e forte. Com 100%, o golpe carregado gasta tudo e solta uma descarga em volta.

| Arma | Raridade mínima | Técnica carregada |
| --- | --- | --- |
| ESPADA ALVORADA | Comum | Onda cortante que voa |
| SERRA DE DESMANCHE | Comum | Moedor: vários cortes no mesmo lugar |
| ADAGAS GÊMEAS | Incomum | Rajada de golpes |
| LANÇA METEORO | Incomum | Atravessa todos em linha reta |
| MARTELO BIGORNA | Rara | Impacto em área |
| FOICE DE CARGA | Rara | Giro completo |
| ESTACA HIDRÁULICA | Rara | Um golpe enorme num alvo só |
| CABO DE REBOQUE | Lendária | Puxa todos em volta para perto |

**De tiro (9).** Cada uma com uma regra nova:

| Arma | Raridade mínima | Regra |
| --- | --- | --- |
| RIFLE TRÍADE | Comum | Rajada de 3 |
| ESCOPETA QUIQUE | Incomum | As balas quicam |
| METRALHADORA BRASA | Incomum | Quanto mais quente, mais rápida |
| FUZIL CORRENTE | Rara | O tiro salta para mais 3 inimigos |
| ESCOPETA ESTILHAÇO | Rara | Cada bala explode |
| RIFLE ROJÃO | Rara | Granadas de 4 m |
| METRALHADORA ENXAME | Lendária | As balas perseguem |
| RIFLE DE PRECISÃO FAROL | Lendária | Acertos seguidos no mesmo alvo somam dano |
| CANHÃO ECLIPSE | Lendária | Explosão de 6 m |

## 7. Habilidades dos mísseis

Escolhidas no Hangar, num espaço próprio. Todas liberadas desde o começo, para experimentar.

| Habilidade | O que faz |
| --- | --- |
| ENXAME RASTREADOR | A de sempre: um míssil por marca |
| TORPEDO | Junta todas as marcas num só, enorme |
| CHUVA VERTICAL | Sobem e caem em cima do alvo; passam por cima das coberturas |
| FRAGMENTAÇÃO | Cada míssil se abre em cinco perto do alvo |
| PLASMA | Deixa uma esfera que queima por 4 s |
| SUPRESSÃO | Menos dano, mas paralisa quem for atingido |

## 8. Powerups e peças

- **Powerups:** 4 comuns, 7 incomuns, 7 raros e 4 lendários. A chance de cada raridade não muda.
- **Peças:** 5 por espaço (duas simples, duas com poder próprio e um protótipo), com 12 poderes novos.

## 9. Riscos e testes

| Risco | Como tratar |
| --- | --- |
| Estragar os mapas com gravidade | Todo desvio testa a chave. Conferir o Pátio e o Treino depois |
| Enjoo e desorientação | Câmera em pé, pouca inércia, referências fixas |
| Peso com centenas de inimigos | Grade de vizinhos em 3D, malhas simples |
| Jogo salvo antigo | Itens novos só no fim das listas; campo novo começa em zero |

Testes: compilar sem erro, percorrer menu e Hangar, uma partida curta na órbita, uma no Pátio, e golpes e mísseis conferidos por script.
