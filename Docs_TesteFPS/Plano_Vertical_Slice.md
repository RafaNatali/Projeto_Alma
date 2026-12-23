# Plano do vertical slice: Projeto Alma

**Em uma frase:** hordas em 3D com um mecha ágil. Você sobrevive a um contrato de 20 minutos, suga as almas dos inimigos para montar uma build, enfrenta minibosses e chefes, extrai com engramas e volta à base para trocar armas e peças, ou morre e recebe a conta.

## Mudanças desta versão (23/12)

**Última rodada: raridades e chefe final**

1. **A Sombra entra aos 20:00, sem limite de tempo.** A vitória depende de derrotá-la, não do relógio. Durante a luta não há Neferium, engramas nem níveis, então alongar não rende nada (seção 4).
2. **14:00 a 20:00 refeito:** dupla de minibosses aos 17:00, última extração aos 18:15 e a Maré das 18:30 às 19:30.
3. **Quatro raridades** iguais no jogo inteiro: comum, incomum, raro e lendário, com cor, marcas e som próprios (seção 5).
4. **Cartas com raridade**, com chances que melhoram por ato, e 12 **Protocolos** com poderes únicos (seção 5).
5. **12 powerups** em contêineres pelo mapa (seção 7).
6. **Peças com atributos, peso e perks:** raridade no estilo Destiny e troca de vantagens no estilo Armored Core (seção 8).

**Rodada anterior**

1. **Partida de 20 minutos**, em quatro atos, com curva de vida e custo do nível novos.
2. **Três encontros novos:** Bateria, Bastião e Eco. Inimigos comuns ganham versões de Sombra.
3. **Quarto módulo** aos 11 minutos. **Extração antecipada em janelas**, com pagamento parcial.
4. **Trocar peças é obrigatório** e aparece no corpo do mecha.
5. **Assets prontos** no lugar de gerados por código (seção 10).
6. **O `game-designer` aprova os valores em toda etapa** (seção 11).
7. **Dados da arena separados** em `ArenaDefinition`.

A etapa 1 continua com o contrato curto de 5 minutos. O que muda nela está na seção 12. A duração, a curva de vida e o custo do nível precisam ser campos da `RunDefinition`.

## Base do trabalho

- **Branch:** tudo só na `teste/FPS`. Nada na `main`.
- **Somente leitura:** `Docs/` e `.agents/rules/`. As diferenças em relação à documentação estão na seção 14.
- **Mecânicas atuais:** todas ficam. A seção 3 mostra o papel de cada uma na horda.
- **Quem faz:** Claude implementa sem consultar o Rafael. Os revisores estão na seção 11.
- **Etapa 1:** detalhada em [etapa-1-loop-minimo.md](etapa-1-loop-minimo.md).
- **Números:** são ponto de partida, calculados e ainda não jogados. Os inimigos e chefes vêm de uma simulação simples (seção 4).

## 1. O que o slice precisa provar

1. Mirar e desviar continua divertido com centenas de inimigos na tela, em FPS e em TPS.
2. Duas partidas com builds diferentes parecem jogos diferentes.
3. Voltar à base dá vontade de sair de novo.
4. A dívida pesa, sem travar quem perde.

**Dentro:** uma arena, um contrato de 20 minutos, 8 armas de partida, 9 sistemas, 8 evoluções, 8 inimigos e versões de Sombra, 3 minibosses, 3 chefes, engramas, 5 armas principais, 12 peças de mecha que mudam o visual, base com três estações, dívida salva.

**Fora:** segunda arena, nave andável completa, afinidade com a tripulação, multiplayer, modo sem fim, dublagem.

## 2. O que a pesquisa mostrou

| Achado | Como usamos |
| --- | --- |
| Vampire Survivors define, por minuto, um mínimo de inimigos vivos e um intervalo. No Mad Forest começa em 15 e chega a 300, com minutos de alívio no meio ([wiki](https://vampire.survivors.wiki/w/Mad_Forest)) | Mínimo de vivos por minuto e quedas de ritmo depois de cada pico |
| Um diretor de ondas pode ser só uma lista de linhas com tempo e taxa. O teto descarta o excesso, e 40% nascem na direção do movimento ([fórum Godot](https://forum.godotengine.org/t/how-my-survivors-like-decides-what-to-spawn-a-stage-is-a-list-of-spawn-lines-and-the-whole-director-is-about-90-lines/147072)) | É o modelo do `WaveDirector` |
| A evolução pede a arma no nível máximo, o acessório certo e um baú de chefe ou elite ([Digital Trends](https://digitaltrends.com/gaming/vampire-survivors-evolution-guide/?rand=12284), [SteelSeries](https://steelseries.com/en-gb/blog/vampire-survivors-guide-evolutions-667)) | Mesma regra, com a receita visível na carta |
| Espaços limitados e escolhas sem volta criam a build. Pouca variedade empurra todos para as mesmas armas ([Tampere](https://www.tuni.fi/playlab/objective-survive-vampire-survivors)) | 3 módulos e 4 sistemas por partida, com 6 e 9 disponíveis |
| Megabonk usa cerca de 10 minutos, chefe e uma horda final quando o tempo acaba ([dtgre](https://www.dtgre.com/2025/10/megabonk-beginners-guide-survive-first-10-minute-run.html)). Pontos no mapa dão bônus, ímã ou risco ([Treyex](https://www.treyexgaming.com/megabonk-beginner-guide/)) | Três tipos de ponto de interesse, sem a horda final. A duração é de 20 minutos, por decisão do Rafael |
| 20 Minutes Till Dawn tem a mesma duração. No mapa Temple: chefes em 5:00 e 15:00, encontros fortes em 3:00, 11:20 e 18:00, inimigo comum de 24 a 300 de vida e tetos de até 600 vivos ([wiki](https://20minutestilldawn.wiki.gg/wiki/Temple)) | É a referência principal de ritmo, vida e densidade |
| No Vampire Survivors, chegar ao nível 20 custa 1.805 de experiência ([wiki](https://vampire.survivors.wiki/w/Level_up)) | O nosso nível 20 custa 1.632 |
| Críticas ao Megabonk: morte instantânea sem aviso e trechos que exigem pulo preciso ([PC Gamer](https://pcgamer.com/games/roguelike/megabonk-review)) | Todo ataque forte tem aviso. Nenhum pulo é obrigatório |
| Bloodshed, em primeira pessoa, mistura mira manual com habilidades automáticas. Lugares altos com uma entrada só quebram o desafio ([PlayDay](https://playday.one/2025/10/30/bloodshed-review/)) | Rifle na mão, módulos automáticos. Nenhum ponto da arena é seguro |

## 3. As mecânicas atuais na horda

| Mecânica | Papel |
| --- | --- |
| FPS e TPS | Livre a qualquer momento. TPS lê melhor o cerco; FPS mira melhor. Nenhum modo dá mais dano |
| Mira automática no círculo | Limpar a horda sem cansar |
| Mira manual e tiro na cabeça (1,5x) | Derrubar elite e chefe mais rápido |
| Calor e trava de 2 s | O ritmo do rifle. O Radiador e a evolução dele brincam com isso |
| Mísseis com marcação | Resposta a grupos e a alvos fortes |
| Energia única | Decisão a cada segundo: fugir com dash ou atacar com mísseis |
| Dash | Atravessa cerco, desvia de investida e deixa rastro com o módulo certo |
| Pulo duplo e planar | Desvia de ondas no chão, ganha visão e pega almas por cima |
| Radar | Mostra de onde vem a pressão, chefes, caixas e saída |
| Treino, tutorial e botão da arena | Continuam no menu, com os valores de hoje |

Dentro da partida, os upgrades multiplicam os valores do prefab. Fora dela, tudo vale 1.

## 4. O contrato, minuto a minuto

Cada ato tem uma ideia própria. Se um trecho de 2 minutos não traz inimigo, chefe, evento ou decisão nova, ele está errado.

| Tempo | Evento | Pressão |
| --- | --- | --- |
| **Ato 1: aprender** | | |
| 0:00 | Só drones. Primeiro nível em até 20 s | leve |
| 1:00 | Atiradores | sobe |
| 2:00 | Cerco de 24. Primeira elite. Pontos de interesse ligam | pico |
| 2:30 | Pesados | sobe |
| **3:00** | **Miniboss VANGUARDA.** Solta sempre um engrama de peça | pico |
| 3:30 | Rastejadores | sobe |
| 4:30 | Cerco de 30 | pico |
| 5:00 | Soldados | sobe |
| **Ato 2: montar a build** | | |
| **6:00** | **Chefe COMANDANTE.** Primeira evolução possível | pico |
| 7:00 | 20 s de alívio. Primeira janela de extração | cai |
| 7:30 | Cerco de 36 | pico |
| 8:00 | Artilharia | sobe |
| **8:30** | **Miniboss BATERIA** | pico |
| 9:00 | Blindados | sobe |
| 9:45 | Cerco de 40 | pico |
| 10:15 | A música some por 5 s. Uma silhueta escura observa do alto de um prédio e desaparece | estranho |
| **Ato 3: testar a build** | | |
| **11:00** | **Chefe BASTIÃO.** Ao cair, libera o quarto módulo | pico |
| 12:30 | Cerco de 48 por dois lados | pico |
| 13:30 | Entram os drones de Sombra | estranho |
| **14:00** | **Miniboss ECO** | pico |
| 15:00 | O céu da colônia escurece. Um terço dos soldados vem na versão Sombra | sobe |
| **Ato 4: sobreviver** | | |
| 16:00 | Cerco de 60, com duas elites | pico |
| **17:00** | **VANGUARDA e BATERIA juntas.** Uma empurra, a outra bombardeia | pico |
| 18:15 | Última janela de extração, com aviso claro: depois dela, só vencendo | decisão |
| 18:30 a 19:30 | **Maré:** o mínimo sobe para 240 vivos. É o teste máximo da build | máxima |
| 19:40 | O spawn para. 20 s de quase silêncio para pegar almas, energia e vida | cai |
| **20:00** | **Chefe SOMBRA**, sem limite de tempo | clímax |

Depois de cada chefe há 20 s com metade da taxa, para respirar, pegar almas e escolher cartas.

### A luta final

- **Entrada:** os inimigos comuns que sobraram se desfazem e a Sombra suga o que resta. Eles não dão alma. As extrações se fecham.
- **Relógio:** ao chegar a `20:00` ele para, muda para `ELIMINAR: SOMBRA` e mostra ao lado um cronômetro que sobe, como `+01:34`. Não há contagem regressiva. A tela final mostra o tempo do contrato e o da luta.
- **Horda na luta:** até 40 drones de Sombra vivos, repostos a no máximo 1 por segundo, para builds de área e de abate continuarem funcionando. Cada troca de fase traz um anel de 16.
- **Nada para acumular:** do minuto 20 em diante, inimigos não soltam Neferium, engramas nem caixas, não existem elites e o nível não sobe. O prêmio é fixo: 300 de Neferium e 1 engrama raro ou lendário. Lutar 1 ou 15 minutos paga igual.
- **Sem punição por demora:** vida e dano do chefe não crescem com o tempo, e nenhum golpe final força a derrota. A mochila e o Neferium já conquistados continuam em risco até vencer.
- **Socorro:** um contêiner aparece a cada 45 s, só com reparo ou energia. A regeneração atual continua igual.
- **Vitória:** 2 s de câmera lenta, tudo que está no chão é puxado, e a extração automática acontece em 8 s, sem dano possível.
- **Morte:** mesma fatura das outras. Se os dois caírem no mesmo quadro, vale a derrota, como na etapa 1.

### Linhas de spawn (`Contrato_S01_20min`)

| Inimigo | Janela | Por minuto (começo → fim) | Grupo | Máx. vivos |
| --- | --- | --- | --- | --- |
| Drone | 0:00 a 6:00 | 45 → 120 | 3 | teto |
| Atirador | 1:00 a 19:40 | 4 → 12 | 1 | 12 |
| Pesado | 2:30 a 10:00 | 4 → 10 | 1 | 12 |
| Rastejador | 3:30 a 19:40 | 24 → 110 | 6 | teto |
| Soldado | 5:00 a 19:40 | 6 → 26 | 2 | 24 |
| Drone reforçado | 6:00 a 14:00 | 90 → 150 | 4 | teto |
| Artilharia | 8:00 a 19:40 | 4 → 10 | 1 | 6 |
| Blindado | 9:00 a 19:40 | 4 → 16 | 1 | 12 |
| Drone de Sombra | 13:30 a 19:40 | 110 → 220 | 5 | teto |

- **Teto de vivos: 300**, em `RunDefinition.maxAlive`. A meta é 500.
- **Mínimo de vivos:** 10 em 0:00, 28 em 3:00, 60 em 6:00, 110 em 10:00, 150 em 14:00, 200 em 18:00 e 240 de 18:30 a 19:30. Com chefe vivo: 60. O diretor repõe no máximo 2 inimigos a cada 0,5 s.
- **Vida:** a vida base é multiplicada por esta curva, em linha reta entre os pontos:

| Minuto | 0 | 5 | 10 | 15 | 20 |
| --- | --- | --- | --- | --- | --- |
| Multiplicador | 1 | 1,6 | 2,6 | 4,2 | 6,5 |

- O dano dos inimigos não cresce. A pressão vem da quantidade e da mistura.
- **Elite:** uma a cada 75 s a partir de 2:00, cerca de 14 por partida. Tem 4x a vida, é 1,3x maior e brilha na borda. Solta 25 de Neferium, reparo de 30 e chance de engrama.

### O que a simulação deu

| Jogador | Nível aos 6, 12 e 20 min | Abates | Neferium | O que acontece |
| --- | --- | --- | --- | --- |
| Iniciante: 45 de dano por segundo, +7,5% por nível | 15, 20, 23 | 1.910 | 2.280 | A horda enche o teto por volta de 12:00. Deve morrer ou extrair antes |
| Médio: 60, +8% | 19, 25, 31 | 3.960 | 4.940 | Chega à Sombra pressionado. A luta dura perto de 140 s |
| Com algumas peças: 70, +8,5% | 20, 28, 36 | 6.140 | 7.360 | Luta de cerca de 70 s |
| Bem equipado: 80, +8,5% | 20, 30, 39 | 7.590 | 8.750 | Luta de cerca de 50 s |

A conta supõe 85% das almas coletadas e metade do dano nos chefes durante a horda e 70% na Sombra. Ela não modela posição, dano em área, desvio nem morte. Serve para achar trechos mortos e escolher o ponto de partida; quem confirma são as partidas da seção 11.

## 5. A build

**Espaços por partida:** arma principal, mísseis, 3 módulos automáticos e 4 sistemas. O quarto módulo abre ao vencer o Bastião. Arma principal e mísseis já começam no nível 1. Todos vão até o nível 5, menos os sistemas, que têm os níveis da etapa 1.

**Custo do nível:** `8 × nível`, mais 4 por nível acima do 12 e mais 8 por nível acima do 20. Exemplos: 8 no nível 1, 80 no 10, 192 no 20 e 392 no 30. Meta: no máximo 5 cartas por minuto nos primeiros 3 minutos e pelo menos uma a cada 60 s até o fim.

**Tamanho da build:** com tudo aberto cabem até 46 escolhas. A partida média dá de 30 a 38 níveis e mais 7 a 9 upgrades de caixa, então a build fica quase completa perto da Sombra, sem sobrar tempo morto. Depois de completa, cada nível dá **Sobrecarga**: +2% de dano, sem limite.

### Armas e evoluções

| Arma | O que faz | Nível 1 | Níveis 2 a 5 | Sistema par | Evolução |
| --- | --- | --- | --- | --- | --- |
| **Arma principal** | A que já existe | valores atuais | +15% de dano, atravessa +1, +15% de dano, atravessa +1 | Radiador | **FORNALHA:** ao chegar a 100% de calor, em vez de travar, 3 s de tiros que explodem em 3 m. Depois trava 2 s |
| **Mísseis** | Os que já existem | valores atuais | +2 marcas em cada nível par, +20% de dano em cada ímpar | Capacitor | **ENXAME:** cada míssil vira 3 com 45% do dano. Abate com míssil devolve 3 de energia |
| **Torreta de ombro** | Atira no mais próximo | 8 a cada 0,5 s, 35 m | +4 de dano por nível, +1 alvo nos níveis 3 e 5 | Cadência | **SENTINELA:** duas torretas, atravessam 2 e priorizam quem vai atirar |
| **Morteiro** | Cai no grupo mais cheio até 40 m | 40 em 4 m, a cada 3 s | +12 de dano por nível, +1 bomba nos níveis 3 e 5 | Calibre | **BARRAGEM:** 8 bombas em linha à frente do mecha |
| **Arco elétrico** | Salta entre inimigos | 14, 3 saltos de 8 m, a cada 1,2 s | +4 de dano e +1 salto por nível | Óptica | **TEMPESTADE:** o salto pode dar crítico, e crítico cria um arco novo (máximo de 12) |
| **Anel orbital** | Lâminas giram a 5 m | 2 lâminas, 12 por toque, 0,5 s por alvo | +4 de dano por nível, +1 lâmina nos níveis 3 e 5 | Blindagem | **ÉGIDE:** 6 lâminas que também destroem balas inimigas |
| **Rastro térmico** | O dash deixa fogo por 3 s | 20 por segundo, 2,5 m de largura | +8 por segundo por nível | Propulsor | **REENTRADA:** o dash explode no fim (80 em 6 m) e o rastro dura 5 s |
| **Campo térmico** | Queima em volta, conforme o calor da arma | 6 a 18 por segundo em 6 m | +4 por segundo no máximo e +0,5 m por nível | Ogiva | **COLAPSO:** quando a arma trava, pulso de 120 em 12 m |

Rastro e Campo usam o dash e o calor de propósito: transformam mecânicas que já existem em build.

### Sistemas

| Sistema | Níveis | Por nível |
| --- | --- | --- |
| Calibre | 5 | +15% de dano em tudo |
| Cadência | 5 | −10% no intervalo de tudo que atira |
| Radiador | 3 | −20% de calor por tiro, +20% de resfriamento |
| Capacitor | 4 | +15 de energia, +15% de recarga |
| Ogiva | 3 | +20% de área em tudo |
| Óptica | 4 | +8% de chance de crítico (1,5x) para rifle e módulos. O tiro na cabeça continua sempre crítico |
| Blindagem | 4 | +25 de vida e cura 25 |
| Propulsor | 3 | +8% de velocidade, +20% de combustível |
| Coletor | 3 | +35% de alcance. No nível 3, puxa todas as almas a cada 45 s |

`Perfuração` e `Marcação`, da etapa 1, viram os níveis da arma principal e dos mísseis na etapa 2.

### Raridades: uma escala para o jogo inteiro

| | Comum | Incomum | Raro | Lendário |
| --- | --- | --- | --- | --- |
| Cor | `#9AA6B2` | `#7FD1A0` | `#5C9DFF` | preto `#020204` com borda `#F2F5F7` |
| Marcas | 1 | 2 | 3 | 4 |
| Som ao aparecer | seco | seco, com nota | duas notas | silêncio de 0,2 s e grave |

O lendário é preto porque é feito de Neferium. Violeta e dourado ficam só para as Sombras, vermelho para perigo e âmbar para aviso. As marcas repetem a informação para quem não distingue cores. Formas também separam: alma é esfera, engrama é poliedro, powerup é cápsula.

**O que os outros jogos usam**

| Jogo | Número | Origem |
| --- | --- | --- |
| Megabonk, força | Comum 1x, Incomum 1,2x, Raro 1,4x, Épico 1,6x, Lendário 2x | [Guia da comunidade no Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3576905235) |
| Megabonk, cartas | Pesos 1,5 / 0,3 / 0,15 / 0,04 / 0,0085, perto de 75%, 15%, 7,5%, 2% e 0,4% | [Calculadora de fãs](https://gamertools.net/megabonk/luck-calculator), sem origem declarada; porcentagens calculadas aqui |
| Megabonk, baús | 75,7%, 16,2%, 6,5% e 1,6% com sorte 0 | [Site de fãs](https://www.megabonkinfo.org/player-stats/luck), marcado como aproximado |
| Soulstone Survivors, cartas | Pesos 50 / 25 / 12 / 4 / 1, ou 54%, 27%, 13%, 4,3% e 1,1% | [Wiki](https://soulstone-survivors.fandom.com/wiki/Powers) |
| Brotato, loja | Sobe por onda e tem teto: 60%, 25% e 8% para os níveis 2, 3 e 4 | [Wiki](https://brotato.wiki.spellsandguns.com/Shop) |
| Vampire Survivors, itens do chão | Pesos: moeda 50, frango 12, saco 10, congelar 2, ímã 2, limpar a tela 1 | [Wiki](https://vampire.survivors.wiki/w/Light_source) |

Não encontrei nenhum desses números publicado pelos próprios estúdios: são de wikis, guias e sites de fãs. **O padrão que se repete:** mais da metade é comum, o topo fica em torno de 1%, a força do topo é cerca do dobro, e a chance melhora com o tempo ou com a sorte. Os valores abaixo seguem esse padrão, mas são **nossos**.

**Chance de cada carta, por ato**

| | Comum | Incomum | Raro | Lendário |
| --- | --- | --- | --- | --- |
| Ato 1 (0:00) | 70% | 24% | 5,5% | 0,5% |
| Ato 2 (6:00) | 58% | 29% | 11% | 2% |
| Ato 3 (11:00) | 47% | 32% | 17% | 4% |
| Ato 4 (16:00) | 38% | 33% | 22% | 7% |

- **Força:** a raridade multiplica o bônus numérico do nível: 0,8x, 1x, 1,25x e 1,6x. As tabelas de armas e sistemas mostram o valor do incomum. Do comum ao lendário dá 2x, como no Megabonk.
- **Partes inteiras não multiplicam:** mais um alvo, salto, lâmina ou míssil vale igual em toda raridade.
- Toda carta sobe **um** nível, seja qual for a raridade. Uma arma no 5 evolui mesmo se todas as cartas foram comuns.
- **Sorte (S):** multiplica o peso do incomum por `1+S`, do raro por `(1+S)²` e do lendário por `(1+S)³`, e depois refaz as porcentagens. Teto de 0,5. Vem de peças e da Jazida.
- **Proteção:** 10 níveis seguidos sem raro garantem um raro no próximo.
- **Caixas:** a de miniboss traz pelo menos incomum. A de chefe, pelo menos raro.
- **Na simulação de 20 mil partidas**, sem sorte e com 36 níveis: 58% comum, 28% incomum, 12% raro e 2,4% lendário. O jogador vê em média 2,6 cartas lendárias, e 93% das partidas mostram pelo menos uma. Alternando entre a melhor carta e a que a build pede, a força média fica em 1,0, então o equilíbrio da seção 4 não muda.

### Protocolos: cartas que mudam as regras

Não ocupam espaço e não têm nível. Máximo de 3 por partida, sem repetir. Quando uma carta sai incomum ou melhor, há 20% de chance de ser um Protocolo dessa raridade.

| Raridade | Protocolo | Efeito |
| --- | --- | --- |
| Incomum | Sangria | Cada abate reduz 1% do calor |
| Incomum | Rebote | Bala do rifle que acerta parede quica uma vez no inimigo mais próximo |
| Incomum | Pouso pesado | Pousar causa 30 em 5 m |
| Incomum | Reserva | Acima de 80% de energia, +10% de dano |
| Raro | Primeiro golpe | +40% de dano em inimigo com a vida cheia |
| Raro | Corrente | 15 abates em 3 s dão +20% de cadência por 5 s |
| Raro | Dash de choque | O dash empurra e causa 60 em 4 m |
| Raro | Margem de risco | −25% de vida máxima, +25% de dano |
| Lendário | Trava dupla | Cada marca de míssil dispara dois mísseis, sem gastar mais energia |
| Lendário | Sem trava | A arma nunca superaquece. Acima de 100% de calor, cada tiro custa 0,5 de vida, e isso não mata |
| Lendário | Colheita | Cada 100 almas soltam um pulso de 150 em 15 m. Na luta final, um pulso a cada 20 s |
| Lendário | Horizonte | Módulos ganham +50% de alcance e área, e atiram 15% mais devagar |

`Sem trava` e FORNALHA se somam: com as duas, os tiros que explodem duram enquanto o calor passar de 100%.

### Regras das cartas
- 3 cartas por nível, 2 trocas por partida e 1 banimento. Cada carta sorteia primeiro a raridade e depois o conteúdo.
- Peso 2 para o que o jogador já tem e 3 para o sistema que completa uma evolução.
- A carta de um sistema mostra o ícone da arma que ele evolui.
- Com os espaços cheios, só aparece o que o jogador já tem.
- Bônus somam dentro do mesmo sistema e multiplicam entre sistemas. Cadência multiplica. Intervalo nunca passa de 0,06 s.

**Caixas:** a de miniboss dá uma evolução pronta ou, se não houver, um upgrade. A de chefe dá uma evolução e um upgrade, ou dois upgrades. Uma partida boa termina com 3 ou 4 evoluções.

### Três builds que precisam funcionar

| Build | Peças | Como se joga |
| --- | --- | --- |
| **Forno** | Rifle, Campo térmico, Radiador, Ogiva | Fica perto do limite de calor de propósito, no meio da horda |
| **Cometa** | Rastro, Anel, Propulsor, Capacitor, Blindagem | Atravessa a horda com dash e quase não mira |
| **Salva** | Mísseis, Morteiro, Capacitor, Calibre, Ogiva | Fica longe, marca muitos e explode grupos |

O teste de balanceamento compara as três: nenhuma pode ter mais de 1,5x o dano total de outra na mesma duração.

## 6. Inimigos

Bloco Terrestre: metal cinza-oliva, um olho vermelho, formas pesadas e próprias. As referências de Zaku e Sazabi servem só de clima.

| Inimigo | Vida | Vel. (m/s) | Ataque | Neferium | Pergunta que faz ao jogador |
| --- | --- | --- | --- | --- | --- |
| Drone `T-12` | 20 | 7,5 | contato 5 | 1 | Você está se mexendo? |
| Drone reforçado | 28 | 8 | contato 5 | 1 | A sua área já dá conta? |
| Atirador | 50 | 6 | bala 10, aviso 0,4 s | 2 | Quem você derruba primeiro? |
| Pesado | 140 | 5 | contato 12 | 6 | Vale gastar míssil? |
| Rastejador | 14 | 9 | contato 4, pelo chão, em grupo | 1 | Você sabe subir? |
| Soldado `07` | 90 | 5,5 | rajada de 3 balas de 6, para a 20 m | 4 | Você sai da linha de tiro? |
| Artilharia | 120 | 3 | círculo no chão por 1,3 s, dano 20, a 45 m | 5 | Você vai buscar quem está longe? |
| Drone de Sombra | 30 | 8 | contato 6; ao morrer, uma cópia menor com 25% da vida surge em 1 de cada 5 | 1 | Você confere se morreu mesmo? |
| Blindado | 260 | 4,5 | contato 15; a frente recebe 60% do dano | 10 | Você flanqueia? |

- As versões de Sombra usam o mesmo modelo com material preto e borda violeta. A leitura muda bastante e o custo de arte é baixo.
- Só o rastejador chega perto da velocidade do jogador (10 m/s). Recuar sempre funciona, mas não resolve.
- Máximo de 6 avisos de ataque à distância ao mesmo tempo.
- A regra atual do FPS continua: atirador fora da tela espera. Artilharia segue ativa, porque o círculo no chão e a seta avisam.

### Chefes e minibosses

| | Tempo | Vida base | Vida na luta | Duração desejada | Neferium | Engrama |
| --- | --- | --- | --- | --- | --- | --- |
| VANGUARDA | 3:00 | 1.100 | 1.500 | 15 a 30 s | 40 | 1 de peça |
| COMANDANTE | 6:00 | 2.600 | 4.700 | 25 a 45 s | 80 | 1 incomum ou melhor |
| BATERIA | 8:30 | 2.900 | 6.700 | 25 a 45 s | 60 | 1 |
| BASTIÃO | 11:00 | 6.000 | 17.500 | 45 a 90 s | 140 | 1 incomum ou melhor |
| ECO | 14:00 | 4.200 | 16.300 | 35 a 70 s | 90 | 1 |
| VANGUARDA e BATERIA | 17:00 | 4.500 somados | 23.000 | 30 a 90 s | 120 | nenhum; soltam caixa de chefe |
| SOMBRA | 20:00 | 9.000 | 58.500 | 60 a 180 s, sem limite | 300 | 1 raro ou lendário |

- **VANGUARDA** e **COMANDANTE:** ataques da etapa 1. O Comandante também chama 8 soldados aos 50% de vida.
- **BATERIA:** plataforma de mísseis que foge do jogador a 6 m/s. Marca 5 círculos em sequência, com aviso de 1,2 s, e recarrega parada por 3 s. A resposta é perseguir com dash.
- **BASTIÃO:** muralha que anda a 2,5 m/s. Varre um feixe de 90° com aviso de 1 s e tem dois geradores nas laterais; enquanto existem, ele recebe 60% do dano. Mísseis travam nos geradores.
- **ECO:** uma Vanguarda feita de Sombra. Repete a investida dela e, 1 s depois, uma cópia refaz o mesmo caminho. Quem aprendeu aos 3 minutos entende na hora.

**SOMBRA**, em três fases, com 2 s sem levar dano em cada troca. Ela imita o que você pilota:
1. **100% a 65%:** silhueta parecida com o seu mecha. Atira rajadas de 5 balas lentas em leque e usa dash para os lados, com rastro escuro.
2. **65% a 30%:** marca você com 8 pontos por 1,2 s e solta 8 projéteis que curvam. Dash no fim da curva escapa.
3. **30% a 0%:** o corpo se desfaz em anéis. Ondas no chão alternam com um feixe que varre 120°, com aviso de 1 s. Pular e planar passam por cima.

Entre os ataques, ela para por 1,5 s: é a janela de dano. Dano máximo de qualquer ataque de chefe: 35 de 200. Nada mata de uma vez com a vida cheia.

## 7. Pontos de interesse

Ligam aos 2:00 e aparecem no radar. Funcionam por proximidade, sem botão novo.

| Ponto | Quantos | Como | Prêmio |
| --- | --- | --- | --- |
| Jazida | 5, uma nova a cada 3 min | Ficar 8 s num círculo de 6 m | Escolher 1 de 3 bônus: +8% de dano, +15 de vida ou +0,1 de sorte |
| Coletor magnético | 4, um novo a cada 4 min | Tocar | Puxa todas as almas do mapa |
| Terminal de risco | 2, aos 5:00 e aos 12:00 | Ficar 4 s | +25% de spawn e +25% de Neferium até o fim |

**Extração antecipada:** janelas de 60 s em 7:00, 10:00, 12:30, 15:15 e 18:15, com 15 s de aviso e lugar diferente a cada vez. Ficar 6 s no círculo encerra o contrato e salva almas e engramas. O pagamento do contrato é parcial: 25% nas duas primeiras janelas, 50% na terceira, 60% na quarta e 75% na última. Durante chefe ela não abre, e depois de 19:15 só a vitória tira o jogador da arena com o que juntou.

### Powerups

Itens temporários que caem no mapa, pegos ao encostar. Não abrem tela e não ocupam espaço.

**De onde vêm:** 8 contêineres espalhados pela arena, quebrados com um tiro ou módulo; outro nasce longe do jogador 20 s depois. Elites soltam um incomum ou melhor. Inimigos comuns têm 0,2% de chance. A conta dá de 30 a 45 por partida.

**Chance (valor nosso):** comum 62%, incomum 25%, raro 10%, lendário 3%. No Vampire Survivors os efeitos fortes também pesam pouco perto de moeda e cura, e a maioria dura 10 s ([wiki](https://vampire.survivors.wiki/w/Pickups)).

| Raridade | Powerup | Efeito |
| --- | --- | --- |
| Comum | Reparo | Cura 25 |
| Comum | Célula | Enche energia e combustível |
| Comum | Fragmento | 15 de Neferium |
| Incomum | Dissipador | 10 s sem gerar calor |
| Incomum | Propulsão livre | 8 s de dash sem custo e +20% de velocidade |
| Incomum | Carga perfurante | 10 s atravessando 3 inimigos a mais |
| Raro | Sucção | Puxa todas as almas da arena |
| Raro | Interferência | Inimigos comuns param por 6 s; chefes ficam 30% mais lentos |
| Raro | Placa extra | Absorve 60 de dano, por até 20 s |
| Lendário | Pulso orbital | Destrói comuns em 40 m e causa 1.000 nos outros |
| Lendário | Sincronia | 8 s com +100% de cadência em tudo, sem calor |
| Lendário | Blindagem de fase | 6 s sem levar dano |

- Pegar um igual reinicia o tempo; não soma. No máximo 3 efeitos temporários ativos.
- Cada raridade tem luz própria, e raro ou melhor aparece no radar. Ficam no chão por 30 s.
- Na luta final só saem Reparo e Célula.

## 8. Engramas, base e dívida

### Engramas
Caem dos inimigos como poliedros brilhantes, são puxados como almas e só ficam com o jogador se ele extrair. A mochila leva 8.

| Fonte | Chance | Média em 20 min |
| --- | --- | --- |
| Miniboss e chefe | certo | 6 |
| Elite | 12% | 1,7 |
| Inimigo comum | 0,01% | 0,5 |

Com a mochila cheia, um engrama novo troca de lugar com o de menor raridade, e o antigo vira 50 de Neferium.

| Raridade por fonte (valor nosso) | Comum | Incomum | Raro | Lendário |
| --- | --- | --- | --- | --- |
| Inimigo comum | 60% | 30% | 9,5% | 0,5% |
| Elite | 40% | 42% | 16% | 2% |
| Miniboss | 20% | 48% | 30% | 2% |
| Chefe | 0% | 50% | 44% | 6% |
| Sombra | 0% | 0% | 88% | 12% |

Uma vitória rende cerca de 1,6 comum, 3,3 incomuns, 3 raros e 0,3 lendário, ou um lendário a cada 3 vitórias. **Proteção:** 3 partidas extraídas sem lendário garantem um no próximo chefe.

A cor do engrama é a raridade do que sai dele. Numa amostra de jogadores do primeiro Destiny, só 35% dos 55 engramas lendários viraram item lendário ([PC Invasion](https://planetdestiny.pcinvasion.com/engram-statistics/)); aqui isso não acontece. Não encontrei chance oficial de item exótico publicada pela Bungie.

**Decodificar na Oficina:** escolha `ARMA` ou `PEÇA`, pague em Neferium e escolha 1 de 2 resultados. Custo: 600, 1.000, 1.600 ou 4.000, do comum ao lendário.

**Itens repetidos têm valor:** cada peça e arma sai com atributos e perks sorteados, então duas iguais raramente são iguais de fato.
- **Desmontar** devolve 25% do custo de decodificar.
- **Calibrar** consome outro item do mesmo espaço e sobe 1 nível, até 3. Cada nível dá +1 ponto no atributo principal da peça ou +4% de dano na arma.
- O cofre guarda 40 itens. Item equipado ou marcado como favorito não pode ser desmontado.

### Armas principais fabricadas
Todas usam o `PlayerWeapons` atual com outro perfil, então mira, calor, coice e evolução continuam valendo.

| Arma | Raridade mínima | Dano | Intervalo | Calor por tiro | Diferença |
| --- | --- | --- | --- | --- | --- |
| Rifle padrão | inicial | 10 | 0,18 s | 0,0222 | a de hoje |
| Metralhadora | comum | 6 | 0,09 s | 0,014 | dispersão 1,6x |
| Escopeta | raro | 7 × 8 | 0,75 s | 0,08 | abre 7°, alcance 30 m |
| Canhão de precisão | raro | 70 | 1,1 s | 0,12 | atravessa 3, cabeça 2x |
| Fuzil `NFS` | lendário | 13 | 0,2 s | 0,03 | abates com ele puxam a alma na hora |

**Raridade nas armas:** dano 1x, 1,04x, 1,08x e 1,12x, com 0, 1, 2 e 2 perks. O Fuzil `NFS` já tem o efeito único dele. Armas usam os perks gerais das peças, sem os de espaço.

**Lâmina de serviço** (módulo, raro): entra no sorteio da partida depois de fabricada. Corta sozinha à frente quando há inimigo a menos de 5 m: 45 de dano a cada 1,6 s, +15 por nível. Não tem evolução no slice. É o corpo a corpo situacional que a documentação pede.

### Peças do mecha

**O que vem de cada referência**

| Referência | O que ela faz | O que usamos |
| --- | --- | --- |
| Destiny 2 | Armadura lendária tem 5 níveis, de 52 a 75 pontos: o topo tem 1,4x a base. Cada peça tem atributo principal, segundo e terceiro ([TheGamer](https://www.thegamer.com/destiny-2-edge-of-fate-armor-rework-guide/)) | Raridade define a soma de pontos, com 1,6x entre as pontas |
| Destiny 2 | Armas raras têm 1 perk e lendárias têm 2, sorteados de uma lista fixa ([wiki](https://d2.destinygamewiki.com/wiki/Trait)) | Número de perks por raridade |
| Destiny 2 | Uma arma e uma armadura exóticas por vez ([Twinfinite, 2017](https://twinfinite.net/?p=301628)) | Uma peça lendária equipada por vez |
| Armored Core VI | Sem raridade: a escolha é entre vantagens. O núcleo leve NACHTREIHER pesa 9.820 e tem 2.630 de vida; o pesado VE-40A pesa 21.100 e tem 4.320, com impulso pior ([comparação](https://game-rack.com/en/articles/en-ac6-head-core-parts-comparison-1356)) | Peso em toda peça. Pesada não é melhor, é diferente |

**Modelo:** cada espaço tem três linhas, com modelo próprio. São as 12 peças do slice.

| Linha | Peso | Atributo principal (60% dos pontos) | Para quem |
| --- | --- | --- | --- |
| **Leve** | 1 | Mobilidade | Desvia e nunca para |
| **Média** | 2 | Energia | Dash e mísseis o tempo todo |
| **Pesada** | 3 | Blindagem | Fica no meio da horda |

O segundo atributo (25%) vem do espaço: Sensores dá Mira, Núcleo dá Energia, Asas dá Propulsão, Pernas dá Mobilidade. O terceiro (15%) é sorteado. Se dois caírem no mesmo atributo, somam.

| Atributo | Cada ponto dá |
| --- | --- |
| Blindagem | +3 de vida |
| Energia | +1,5 de energia máxima |
| Mobilidade | +0,4% de velocidade |
| Propulsão | +2% de combustível |
| Mira | trava 1,5% mais rápido |

| Raridade | Pontos | Perks |
| --- | --- | --- |
| Comum | 10 | nenhum |
| Incomum | 12 | 1 geral |
| Raro | 14 | 1 geral e 1 do espaço |
| Lendário | 16 | 1 geral e 1 poder único |

**Peso total** (as peças padrão somam 8):

| Classe | Peso | Efeito |
| --- | --- | --- |
| Ágil | 4 a 6 | dash custa 22; −15 de vida |
| Equilibrada | 7 a 9 | valores de hoje |
| Pesada | 10 a 12 | +20 de vida; dash custa 28 e velocidade −6% |

**Perks gerais** (sorteio igual entre eles): +20% de alcance das almas; +10% de dano por 3 s depois do dash; +15% de dano em elites e chefes; +20% de dano em inimigo abaixo de 30% da vida; abate com míssil devolve 2 de energia; +0,1 de sorte.

| Espaço | Perk do espaço (raro) | Poder único (lendário) |
| --- | --- | --- |
| Sensores | círculo da mira +10% | **Olho de Auditoria:** elites aparecem no radar e recebem +20% de dano |
| Núcleo | dash custa 5 a menos | **Cláusula de Retorno:** o primeiro golpe fatal deixa 1 de vida e 2 s sem dano, uma vez por partida |
| Asas | terceiro pulo | **Planeio de Assalto:** planando, +15% de cadência |
| Pernas | pousar causa 40 em 5 m | **Passo de Ruptura:** o dash atravessa inimigos e causa 30 |

**Limites, para somas não quebrarem o jogo:** dash custa no mínimo 15; velocidade até +20%; bônus de dano de perks iguais não acumula; Primeiro golpe, perks e sistemas se multiplicam uma vez cada. A melhor montagem deve render até 1,35x o dano e a sobrevivência da montagem padrão. Acima disso, o `game-designer` reduz.

### Trocar peças: obrigatório no slice

O ciclo precisa funcionar inteiro: **achar o engrama na horda, extrair, decodificar, equipar, ver no mecha e sentir na partida.**

- **Garantia:** a VANGUARDA, aos 3 minutos, sempre solta um engrama de peça. A primeira decodificação de peça é grátis, para o ciclo aparecer já na primeira volta.
- **No corpo:** cada peça tem modelo próprio, preso ao osso certo: Sensores na cabeça, Núcleo no peito e ombros, Asas nas costas, Pernas nas canelas. A peça padrão some quando outra entra. Se o modelo atual for uma malha só, o `artist-3d` separa essas quatro partes no Blender numa cópia do arquivo.
- **Onde aparece:** hangar, terceira pessoa, sombra em primeira pessoa, menu e tela final. A arma principal também muda de modelo, na mão e no cockpit.
- **Raridade visível:** a linha define o modelo, e a raridade define o detalhe. Comum é placa simples, incomum e raro têm filete na cor deles, lendário tem núcleo preto de Neferium com borda clara.
- **Na Oficina e no Hangar:** o mecha gira ao lado da lista. Passar por uma peça mostra o modelo e compara os cinco atributos, o peso e os perks antes e depois, com seta para cima ou para baixo. Trocar é livre e sem custo entre partidas.
- **Dados:** `PartData` guarda espaço, linha, peso, prefab e osso. `PartInstance`, que vai para o salvamento, guarda raridade, pontos sorteados, perks, nível e favorito. `MechaLoadout` monta o corpo e envia os bônus ao `RunStats` no começo da partida.

### Dívida
A moeda é uma só, o Neferium. O que você gasta na Oficina é o que deixa de abater a dívida.

| Item | NFS-0 |
| --- | --- |
| Dívida inicial | 249.800 de 282.000 (11,4% pago) |
| Contrato cumprido | +5.000 e as almas sugadas |
| Extração antecipada | almas e de 25% a 75% do contrato |
| Morte: reimpressão 2.750, Soul Frame 6.270, reindexação 480 | −9.500 na dívida, e perde almas e engramas |

- Uma vitória rende de 12.000 a 13.500. A morte custa 1,9 vez a base do contrato, dentro da faixa de 1,5 a 2,2 da documentação.
- Decodificar tudo de uma vitória custa perto de 10.000. Dá para pagar, mas pouco sobra para a dívida: é esse o dilema.
- A dívida inteira pede mais de 20 vitórias. No slice, as metas são os marcos de 25%, 50% e 75%.
- O contrato curto da etapa 1 usa a mesma fatura e paga 1.250.
- Ao extrair, o ganho vai para a **carteira**. No terminal, o jogador decide quanto abate da dívida: 25%, 50% ou tudo.
- Sem juros no slice. Dívida acima de 282.000 bloqueia só a decodificação de lendários. Rifle padrão e contrato ficam sempre livres.

### A base
Um hangar 3D com câmera fixa de cima e três estações, navegado por menu. Mostra o mecha do jogador com as peças equipadas.

| Estação | Função |
| --- | --- |
| **Hangar** | Equipar arma e peças, iniciar contrato |
| **Oficina** | Decodificar engramas. Quem fala é a Chefia de Oficina |
| **Ponte** | Dívida, histórico e abatimento. Quem fala é o Oficialato de Operações |

Cada volta mostra uma fala curta, escolhida nesta ordem: primeira Sombra vista, morte, marco da dívida, engrama trazido, fala comum. Mínimo de 4 falas por caso, sem repetir a última. Depois de morrer, a tripulação lembra da partida e o protagonista não. Nada além disso é explicado.

**Salvamento:** um JSON em `Application.persistentDataPath`, com número de versão. Escrever num arquivo temporário e trocar, mantendo uma cópia anterior. Se o arquivo estiver ilegível, usar a cópia. Sair pelo menu durante a partida conta como abandono: perde o que não extraiu, sem fatura.

## 9. Desempenho com centenas de unidades

**Meta:** 300 inimigos em combate a até 11 ms por quadro na build, também na Maré, às 19:00 de uma partida inteira, em FPS e TPS, na RTX 3070. Depois, 500 a até 16 ms.

**Medido até agora, no editor, sem VSync, uma vez por caso:**

| Inimigos | Quadros por segundo | Tempo por quadro |
| --- | --- | --- |
| 332, antes da primeira correção | 12 | 83 ms |
| 332 | 47 | 21 ms |
| 532 | 36 | 28 ms |
| 1.032 | 23 | 43 ms |

- Depois da correção, cada inimigo a mais custa cerca de 0,03 ms, em linha quase reta. O custo fixo pesa mais que a horda.
- O GPU Resident Drawer reduziu os desenhos de cerca de 3.150 para 273 com 532 inimigos, sem ganho de tempo no editor. O gargalo ali provavelmente não é o desenho; o Profiler da build confirma.
- O editor é bem mais lento que a build. O teto continua em 300 até a medição da build em 1080p.

Fazer nesta ordem e medir depois de cada item. Pare quando a meta for atingida:

1. **Um gerente para todos.** `EnemyManager` move os inimigos num laço só, com grade de vizinhos. Inimigo a mais de 60 m decide a cada 4 frames, mas anda em todos.
2. **Burst e Jobs.** Posição, velocidade e separação em `NativeArray`, aplicadas com `TransformAccessArray`. O tiro do jogador, a vida e os eventos continuam em GameObject, e nenhuma mecânica precisa ser reescrita.
3. **Desenho em lote.** Ligar o GPU Resident Drawer, que pede Forward+ (já usado) e `BatchRendererGroup Variants` em `Keep All`. Ele ignora objetos com `MaterialPropertyBlock` e objetos dentro de um `Animator` ([manual 6000.7](https://docs.unity.com/en-us/engine/6000.7/manual/analysis/graphics-performance-profiling/in-urp/reduce-draw-calls-urp/reduce-rendering-work-on-cpu/gpu-resident-drawer)). O `Enemy.UpdateFlash` atual usa esse bloco para piscar, então confira se ele volta a `null` logo depois.
4. **Inimigos com pernas** usam animação gravada em textura (VAT) no lugar de `Animator`. A Unity cita grupos que passaram de dezenas para milhares de personagens com isso ([blog](https://unity.com/blog/rendering-at-scale-efficient-strategies-for-massive-object-counts)). Vale para rastejador e soldado. Elites e chefes mantêm `Animator`.
5. **Sombras e efeitos.** Sombra só até 35 m para inimigos comuns, no máximo 12 explosões completas por vez e uma versão simples além disso.
6. **ECS, se ainda faltar.** Só para inimigos comuns, com uma ponte para mira, mísseis e dano. O Rafael liberou, mas fica por último: exige reescrever mira, colisão e eventos que já funcionam, e desenvolvedores relatam dúvidas sobre o futuro da parte gráfica do pacote ([análise da comunidade, agosto de 2026](https://discussions.unity.com/t/august-2026-ecs-stack-review/1733474)). Se o teste comparativo mostrar que só ele chega a 500, vale a troca.

**Partida longa:** a memória e o número de objetos nos pools não podem crescer depois do minuto 10. O `qa` compara os minutos 5, 10 e 19, e uma luta final de 15 minutos.

Também conferir com 300 vivos: `AimSystem.FindClosest`, `CanLock` (raio por candidato), `HudRadar` e `EnemyHealthBars`, que percorrem a lista inteira. Dano em área usa a mesma grade de vizinhos.

## 10. Arte, som e interface

### Conceitos do Gemini

| Conceito | Uso |
| --- | --- |
| `v2_12_Gameplay_HUD_Mockup_v2` | **Alvo visual do slice:** pátio, luz, HUD e almas pretas |
| `v2_01_Protagonist_IterA_GrimBael` | Mecha do jogador e silhueta que a Sombra imita |
| `05_Enemy_Minion` | Drone `T-12` |
| `06_Enemy_Soldier` | Soldado `07` e base da Vanguarda |
| `v2_08_Enemy_ShadowBoss` e `07_Enemy_Miniboss` | Chefe Sombra |
| `v2_09_Base_ShipHUB_TopDown_v2` | Hangar e Oficina |
| `v2_11_Mission_Mars_Colony_v2` | Aparência do Neferium |
| `v2_05_Enemy_ZakuScout` e `v2_07_Enemy_SazabiCommander` | **Só clima.** São parecidos demais com Zaku e Sazabi para virar modelo |

### De onde vêm os assets

Ordem pedida pelo Rafael: **1. sites de uso livre, 2. Kenney e gratuitos da Asset Store.** Gerar por código só quando nada pronto servir, e com o motivo anotado.

| Fonte | Licença conferida | Uso |
| --- | --- | --- |
| [Quaternius: Animated Mech Pack](https://quaternius.com/packs/animatedmech.html) | CC0 | 4 mechas animados: base de Soldado, Vanguarda, Bateria e Bastião |
| [Quaternius: Sci-Fi Essentials](https://quaternius.com/packs/scifiessentialskit.html) | CC0 | Robôs inimigos animados, armas, caixas, telas |
| [Quaternius: Modular Sci-Fi MegaKit](https://opengameart.org/content/modular-sci-fi-megakit) | CC0 | Hangar e estruturas da arena |
| [Unity Labs: flipbooks de fumaça, fogo e explosão](https://unity.com/blog/engine-platform/free-vfx-image-sequences-flipbooks) | CC0 | Explosões, rastro térmico, fumaça em 12 quadros por segundo |
| [Boss Battle (loop), de Alex McCulloch](https://opengameart.org/content/boss-battle-loop) | CC0; o autor pede crédito | Candidata para chefe, ainda não ouvida |
| [Poly Haven, ambientCG](https://app.cinevva.com/guides/game-assets-guide.html) | CC0, segundo o guia | Concreto, metal, céu |
| [Freesound, OpenGameArt, Sonniss, Incompetech](https://app.cinevva.com/guides/free-sound-effects-music) | varia por arquivo | Efeitos e músicas |
| Kenney e Free Quick Effects, já no projeto | CC0 e licença da Asset Store | Interface, partículas e o que faltar |

**Regras de licença**
- Aceitar CC0 e CC BY com crédito. Sonniss pode entrar no jogo, mas os arquivos soltos não podem ser redistribuídos: não subir para repositório público.
- Recusar NC, ND, SA, GPL e itens sem licença clara. Música da Mixkit não é permitida em jogos. No Pixabay, conferir registro de Content ID.
- Cada arquivo entra em `CREDITOS.md` com nome, autor, link, licença e data. O `qa` recusa asset sem linha.
- Copiar para `Assets/TesteFPS/`. Se o site pedir conta ou pagamento, escolher outro.
- Um asset pronto quase nunca segue a direção de arte sozinho. Todos passam pelo mesmo shader cel, paleta e escala antes de ir ao `art-director`.

### Lista de VFX, SFX e música

| Grupo | Itens |
| --- | --- |
| VFX de combate | tiro de cada arma principal, 6 módulos, lâmina, 8 evoluções, impacto em metal e em Sombra, explosão pequena, média e grande |
| VFX de leitura | círculo, faixa e anel de aviso, alma, engrama, powerup e carta por raridade, contêiner, caixa, extração, subir de nível |
| VFX de Sombra | surgimento, cópia, dissolução, feixe |
| SFX de armas | 5 armas, 6 módulos, lâmina, míssil, trava, superaquecimento |
| SFX de inimigos | carga, tiro, passos pesados, morte por tamanho, voz de cada chefe |
| SFX de jogo | 12 powerups, quatro sons de raridade, Protocolo, alma, nível, carta, evolução, caixa, engrama, peça encaixada, extração, fatura |
| Ambiente | colônia, hangar, silêncio antes da Sombra |
| Música | menu, hangar, atos 1 e 2, atos 3 e 4, chefe, Sombra, extração, óbito |

Com 20 minutos, repetição cansa: tiros e impactos têm de 4 a 6 variações, e cada ato troca ou soma uma camada de música. Nenhum trecho deve tocar igual por mais de 4 minutos.

### Quem prepara

| Peça | Quem | Etapa |
| --- | --- | --- |
| Ícones de 9 armas e módulos, 9 sistemas, 8 evoluções, 12 Protocolos, 12 powerups e 12 peças | `artist-2d` | 2 e 3 |
| Escolha e adaptação dos inimigos, com silhueta própria | `artist-3d` | 2 em versão simples, 4 final |
| **12 peças de mecha e 5 armas**, encaixadas no modelo | `artist-3d` | 3, com ajuste final na 4 |
| Comandante: ombros largos, um olho, manto de placas | `artist-2d`, depois `artist-3d` | 4 |
| Sombra e Eco | `artist-3d` | 2 em versão simples, 4 final |
| Retratos da Chefia e do Oficialato | `artist-2d` | 4 |

Conceitos novos ficam na pasta própria da branch.

### Regras visuais
- Pátio brutalista dentro de uma colônia O'Neill, com o céu curvo da outra face. Cores frias e claras, para o mecha e os avisos aparecerem.
- Mecha `#D8D6CF`, `#2B3038` e `#88E5F2`. Inimigos cinza-oliva com olho `#FF3B2F`. Neferium `#020204`.
- Cel shading com 3 faixas e borda de luz. Sem contorno no cenário. Só efeitos rodam em 12 ou 6 quadros por segundo.
- **Prioridade de leitura:** aviso de perigo, chefe, bala inimiga, mira, almas, meus efeitos, horda. Os efeitos do jogador perdem opacidade quando passam de 12 na tela.
- Avisos no chão usam forma e cor: círculo para explosão, faixa para investida, anel para onda.

### Arena
`ArenaDefinition` guarda cena, limites, pontos de interesse, lugares de extração, paleta, músicas e a `RunDefinition`. Uma arena nova deve ser só dados e cena, sem mexer em código.

Usar uma cena própria para o contrato, de cerca de 160 × 160 m, e deixar a arena de treino como está. Blocos de 4 a 8 m para subir, corredores com pelo menos 12 m, nenhum canto com uma entrada só e altura máxima ao alcance do pulo duplo.

### Som
- Reaproveitar o mixer atual. Aviso de ataque forte nunca é cortado.
- Conferir a licença dos sons de `StorePackages/Audio` antes de publicar fora do teste.

## 11. Equipe: quem aprova o quê

Os agentes já existem em `.claude/agents/`. Quem implementa coordena, mexe na Unity e faz os commits.

| Agente | Entrega | Aprova | Quando |
| --- | --- | --- | --- |
| `game-designer` | Tabelas, partidas automáticas e relatório comparado | **Todos os valores da etapa. Sem a aprovação dele, a etapa não fecha** | Antes de codar números novos e no fim de cada etapa |
| `ui-designer` | Cartas, HUD, base | Leitura em 2 segundos, mouse, teclado e controle | Antes de montar a tela e na captura final |
| `artist-2d` | Ícones, conceitos, retratos | não aprova | Antes do 3D correspondente |
| `artist-3d` | Modelos, shaders, efeitos | Custo de cada modelo e efeito | Antes de entrar na cena |
| `narrative-writer` | Nomes, falas, faturas | Todo texto do jogo, sem revelar segredos | Antes da build da etapa |
| `qa` | Lista de falhas com arquivo e linha, licenças conferidas | **Fecha ou segura a etapa** | No fim de cada etapa e antes de cada build |
| `art-director` (o diretor) | Até 8 ajustes por revisão | Conjunto da experiência e da arte | No meio e no fim de cada etapa |

**Ordem no fim de cada etapa:** testes de quem implementou, `qa`, correções, `game-designer` e `ui-designer`, `art-director`, build, commit.

- Falha grave do `qa` (travamento, perda de progresso, mecânica antiga alterada, tempo parado errado) segura a etapa.
- O diretor pode pedir no máximo duas voltas. O que sobrar entra na etapa seguinte.
- Se dois agentes discordarem, vale nesta ordem: pedido do Rafael, regras da documentação, leitura do combate, beleza.

### Como o game-designer testa

**Piloto automático** (`AutoPilot`, só no editor e na build de desenvolvimento). Ele substitui a leitura do `GameInput` por comandos: foge do lado mais cheio, mira no alvo mais próximo, usa dash quando cercado ou avisado, busca almas e escolhe cartas por uma regra.

| Perfil | Comportamento |
| --- | --- |
| Iniciante | Reage em 0,6 s, acerta 60%, escolhe cartas ao acaso |
| Médio | Reage em 0,35 s, acerta 75%, prefere o que já tem |
| Bom | Reage em 0,2 s, acerta 90%, busca uma das três builds |

- **Por etapa:** 3 perfis × 3 builds × 3 sementes, 27 partidas. O Iniciante também joga sem peças; o Bom joga com e sem peças.
- Acelerar para 4x só se a mesma semente der resultado parecido em 1x (nível final com diferença de até 2). Desempenho se mede sempre em 1x.
- Cada partida grava um CSV a cada 10 s: tempo, vivos, nível, vida, dano por arma, Neferium, pausas, distância do inimigo mais próximo e quadros por segundo.
- Mudar **um grupo de valores por vez** e guardar a versão anterior.

**Alvos e referências**

| Medida | Alvo | Referência |
| --- | --- | --- |
| Primeiro nível | até 20 s | alvo nosso |
| Custo somado até o nível 20 | 1.600 a 1.900 | Vampire Survivors: 1.805 |
| Encontros fortes em 20 min | 7, com a Sombra | 20 Minutes Till Dawn, Temple: 2 chefes e pelo menos 3 inimigos únicos fortes |
| Vida do inimigo comum, do começo ao fim | 9 a 13 vezes (20 → 195, com a troca de tipo) | Temple: 24 → 300, 12,5 vezes |
| Vivos no fim | 200 a 300, meta 500 | Mad Forest: mínimo de 300; Temple: teto de 600 |
| Maior intervalo sem novidade | 2 min | alvo nosso |
| Tempo com menos de 10 vivos depois de 1:00 | menos de 5% | alvo nosso |
| Vitória do perfil Iniciante, Médio e Bom | até 5%, 20 a 40%, 60 a 80% | alvo nosso |
| Morte média do Iniciante | entre 7 e 13 min | alvo nosso |
| Uma arma no dano total | até 50% | alvo nosso |
| Duração da luta final | mediana de 60 a 180 s nos perfis Médio e Bom | alvo nosso |
| Ganho por alongar a luta final | zero | regra da seção 4 |
| Cartas sorteadas em 36 níveis | 58 / 28 / 12 / 2,4%, com desvio de até 1 ponto | Soulstone: 54 / 27 / 13 / 4,3 / 1,1 |
| Vitória sem nenhuma carta lendária | pelo menos metade da taxa normal do perfil | alvo nosso |
| Melhor peça contra a padrão | até 1,35x | Destiny 2: 1,4x em pontos de armadura |

As chances de cartas, powerups e engramas também passam por um teste automático de 100 mil sorteios por tabela, sem abrir a partida.

**O que o relatório precisa ter:** tabela com alvo, medido e referência com link; três problemas em ordem de impacto; valores antigos e novos; aprovado ou não.

**Limite do método:** o piloto automático mostra se os valores são coerentes, justos e sem trechos vazios. Ele não prova que é divertido. Para isso, o `game-designer` também assiste a três gravações por etapa (começo, meio e fim), e a resposta final vem das partidas do Rafael (seção 15).

## 12. Etapas

Cada etapa termina com uma build jogável e um commit na `teste/FPS`.

### Etapa 1: loop mínimo
Contrato de 5 minutos com horda, almas, cartas, torreta, miniboss, chefe, extração ou fatura e reinício. Detalhes no [arquivo próprio](etapa-1-loop-minimo.md).

**O que muda agora por causa das raridades e do chefe:**
1. Enum `Rarity` (Comum, Incomum, Raro, Lendário) e um campo na carta oferecida, não no `UpgradeData`. Tudo sai Comum por enquanto.
2. `RunProgress` guarda, para cada upgrade, o nível e a soma de força. Cada carta soma `1 × multiplicador`, e nesta etapa o multiplicador é 1.
3. O sorteio fica numa função só, `UpgradeRoller`, com semente opcional.
4. A carta reserva o lugar da cor e das marcas.
5. O contrato termina ao derrotar o chefe, sem limite de tempo. No contrato curto ele entra aos 5:00.

Chances, multiplicadores, Protocolos e powerups ficam para a etapa 2. Raridade de engramas, peças e armas, para a etapa 3.

### Etapa 2: builds e contrato de 20 minutos
1. `WeaponBase` para módulos automáticos; migrar a torreta para ela.
2. Os outros 5 módulos: Morteiro, Arco, Anel, Rastro, Campo.
3. Espaços, Óptica, níveis da arma principal e dos mísseis, troca e banimento de cartas.
4. Caixas, elites e as 8 evoluções.
5. Rastejador, Soldado, Artilharia, Blindado, versões de Sombra, `ArenaDefinition` e a `RunDefinition` de 20 minutos.
6. Bateria, Bastião, Eco e Sombra com modelos provisórios, e a aparição aos 10:15.
7. Pontos de interesse e otimização até 300 vivos.
8. Raridade nas cartas, Protocolos, contêineres e powerups.
9. `AutoPilot`, registro em CSV e a primeira rodada de 27 partidas.

**Pronto quando:** as três builds da seção 5 chegam à Sombra; o relatório do `game-designer` cumpre os alvos da seção 11; cada evolução foi ativada numa partida; 300 vivos cumprem a meta na build; nenhum ataque forte acerta sem aviso.

### Etapa 3: base, engramas e dívida
1. Salvamento com versão e cópia.
2. Engramas na partida e extração antecipada.
3. Cena do hangar com as três estações.
4. Perfis de arma e lâmina.
5. **Peças:** linhas, raridade, atributos, peso, perks, encaixe no corpo, tela de troca e bônus na partida.
6. Calibrar, desmontar, favoritos e cofre.
7. Dívida, carteira, fatura que cobra de verdade e falas reativas.

**Pronto quando:** na primeira partida extraída o jogador consegue uma peça, equipa, vê no mecha e sente a diferença na partida seguinte; as 12 peças e as 5 armas aparecem no corpo em todas as animações, sem atravessar o modelo de forma visível; tudo continua salvo depois de fechar o jogo; morrer perde só o que a regra diz; um arquivo de salvamento estragado não impede o jogo de abrir; com a pior dívida ainda dá para jogar.

### Etapa 4: arte e som do slice
1. Cena do pátio com luz e céu da colônia.
2. Shader cel e borda de luz no mecha e nos inimigos.
3. Modelos do Bloco Terrestre, Comandante e Sombra.
4. Lista completa de VFX, SFX e músicas da seção 10, com `CREDITOS.md`.
5. Música em camadas, ícones, retratos e textos revisados.

**Pronto quando:** o `art-director` aprova uma captura de FPS e uma de TPS lado a lado com o `v2_12`; numa captura com 200 inimigos dá para achar em 2 segundos o jogador, o perigo e a saída; o desempenho não piora mais de 10%.

### Etapa 5: ajuste fino e build do protótipo
1. Rodada final de 27 partidas automáticas, com as peças em jogo.
2. Ajuste de valores e nova rodada até cumprir os alvos.
3. Tutorial da horda dentro do primeiro contrato: 4 avisos curtos, um por vez.
4. Opções: menos tremor, menos efeitos, tamanho dos números, avisos em cor alternativa.
5. Build do Windows em zip e notas curtas do que testar.

**Pronto quando:** cinco partidas de 20 minutos seguidas sem erro no Console; nenhum item grave aberto do `qa`; tudo jogável só no controle; o zip abre em pasta limpa.

**Se precisar cortar, nesta ordem:** terminal de risco, retratos, Calibrar, metade dos Protocolos e powerups, Bateria (vira segunda Vanguarda), Arco elétrico, Blindado. Não cortar: os 20 minutos, a troca visível de peças, evoluções, chefe Sombra, engramas, fatura.

O contrato curto continua no menu como `CONTRATO CURTO`, para testar rápido.

## 13. Riscos

| Risco | Sinal | Resposta |
| --- | --- | --- |
| Horda ilegível em FPS | Dano sem saber de onde veio | Reduzir vivos próximos, reforçar setas e radar. Não desligar o FPS |
| Mísseis dominam | Mais de 50% do dano total em builds que não são de míssil | Reduzir o dano em área dos vizinhos antes do dano direto |
| Voar vira esconderijo | Mais de 40% do tempo no ar sem levar dano | Mais atiradores e artilharia mirando alto; não cortar combustível |
| Cartas demais no começo | Mais de 5 pausas por minuto | Subir o custo do nível até o 8 |
| Upgrade altera o prefab | Treino diferente depois de uma partida | Só `RunStats` multiplica; `qa` compara os valores |
| O meio da partida cansa | Médio e Bom passam 2 min sem carta, chefe ou queda de vida | Adiantar o próximo evento ou subir o mínimo de vivos; não aumentar só a vida |
| 20 minutos são longos para quem morre no fim | Pessoa não quer recomeçar | Pagar mais na extração antecipada e revisar o custo de morte |
| Raridade vira sorte pura | Vitória depende de carta lendária | Baixar a força do lendário antes da chance; aumentar a proteção |
| Texto demais em peças | Jogador não compara, só equipa a cor mais alta | Mostrar uma frase por linha e só o que muda |
| Assets de fontes diferentes não combinam | Captura parece colagem | Mesmo shader, paleta e escala; trocar a peça que destoar |
| Arte toma o tempo do jogo | Etapa 4 começa sem a 3 fechada | Manter blocos até as etapas 1 a 3 passarem |

## 14. Diferenças em relação à documentação

Registradas aqui e sem mudar os originais.

| Documentação | Neste protótipo | Motivo |
| --- | --- | --- |
| `G5` / `DEC-027`: estrutura da fase em aberto | Arena de horda com 20 minutos | Pedido do Rafael |
| Missão em terceira pessoa | FPS e TPS | Mecânica já feita no teste, e o Rafael pediu para manter |
| Interface planejada em UI Toolkit | uGUI, como no teste | Trocar agora refaria o que funciona |
| Pátio de 48 × 36 m no briefing | Cerca de 160 × 160 m | Dash e horda não cabem no tamanho original |
| Contratos e dívida sem valores | Valores da seção 8 | Preciso deles para testar |
| Nave andável estilo Hades | Hangar com três estações por menu | Corte de escopo do slice |
| Conceitos novos em `05_Initial_Concepts` | Pasta própria da branch | O Rafael pediu para não alterar `Docs/` |

Todos os nomes novos são provisórios. O slice inteiro usa só o que o jogador pode saber: Sombras são uma ameaça desconhecida perto do minério, e o protagonista paga pela própria reimpressão.

## 15. Perguntas para o teste jogado

Rafael ou outra pessoa joga três partidas sem ajuda. Depois:

1. Você entendeu o que o Neferium faz sem ninguém explicar?
2. Qual foi a sua build e por quê?
3. Alguma morte pareceu injusta?
4. Você trocou de câmera? Quando?
5. Quis jogar mais uma?

6. Em que minuto você ficou entediado, se ficou?
7. Você trocou alguma peça? Percebeu a diferença?

**Bom sinal:** 2 de 3 partidas passam dos 8 minutos, a pessoa troca pelo menos uma peça e começa a quarta partida sem ninguém pedir.
