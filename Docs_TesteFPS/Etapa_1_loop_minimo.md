# Etapa 1: loop mínimo completo

Branch `teste/FPS`. Pode começar por aqui; o resto do plano fica em `plano-vertical-slice.md`, na mesma pasta.

**Resultado:** da tela inicial, o jogador entra num contrato de 5 minutos, enfrenta hordas crescentes, suga Neferium, escolhe upgrades, vence um miniboss e um chefe, extrai ou morre, vê a fatura e joga de novo.

**Contrato curto de teste:** a partida final terá 20 minutos. Duração, eventos, curva de vida e custo do nível são campos da `RunDefinition`, e nada no código pode supor 5 minutos.

**Regras desta etapa**
- Nenhuma mecânica sai: FPS/TPS, mira automática e manual, rifle, calor, mísseis, energia, dash, planar, pulo duplo, treino, tutorial, menu e pause continuam iguais fora da partida.
- `Docs/` e `.agents/rules/` são só leitura. Tudo que for novo fica em `Assets/TesteFPS/` ou na pasta própria de documentos da branch.
- Os números são ponto de partida. Eles vêm de uma conta simples (seção 7), não de teste jogado.

## 1. A partida

| Tempo | O que acontece |
| --- | --- |
| 0:00 | Aviso "CONTRATO S01 / COURTYARD". Drones chegam em grupos de 3 |
| ~0:10 | Primeiro nível. A primeira escolha precisa vir cedo |
| 1:00 | Entram atiradores |
| 1:30 | Cerco: anel de 24 drones fecha em volta |
| 2:00 | Entram pesados |
| 2:30 | **Miniboss** `VANGUARDA`. Ao morrer, solta uma caixa com um upgrade grátis |
| 3:30 | Segundo cerco |
| 4:40 | O spawn para. 20 s para recolher almas |
| 5:00 | **Chefe** `COMANDANTE`, **sem limite de tempo**. O relógio para e um cronômetro da luta começa a subir. Ao derrotá-lo, extração automática |

A extração antecipada e os engramas entram na etapa 3.

**Durante o chefe:** até 30 drones de horda vivos, sem dar almas nem níveis. O prêmio do chefe é fixo, então demorar não rende nada. A vida e o dano dele não crescem com o tempo.

## 2. O que já existe e onde encaixar

| Peça | Como usar |
| --- | --- |
| `Enemy.OnAnyDamaged` com `hit.died` | Gera a alma e conta o abate. `ClearAll` não dispara esse evento, então limpar a arena não dá almas |
| `EnemySpawner.SpawnAt(posição, índice)` | O diretor de ondas chama este método |
| `TesteAssets.Get` / `Release` | Pool para almas, balas e inimigos |
| `PlayerHealth.Restart` | Hoje reinicia sozinho após 3 s. Durante a partida, quem decide é o `RunController` |
| `GameSession` | Ganha `Mode { Treino, Contrato }`. Treino é a cena de hoje, com o botão da arena |
| `MainMenu` | `INICIAR` vira `CONTRATO`. `TREINO` e `TUTORIAL` continuam no menu |
| `MenuKit`, `HudUI`, `HudStyle` | Cartas, tela final e contadores usam o mesmo kit |

## 3. Problemas do código atual que a horda revela

Resolver antes de aumentar a quantidade de inimigos:

1. **`Time.timeScale` tem dois donos.** `CameraFeel.HitStopRoutine` devolve o tempo para 1 se `PauseMenu.IsPaused` for falso. Se o jogador subir de nível durante o hit stop, o jogo volta a correr com as cartas abertas. O pause também põe 1 ao fechar. Criar `GameClock` com um contador de motivos de parada; pause, cartas e tela final pedem e liberam, e o hit stop só devolve o tempo se ninguém estiver parando.
2. **`Enemy.Separation()` compara todos com todos, todo frame.** Com 300 inimigos são cerca de 90 mil comparações. Usar uma grade de 4 m (dicionário de célula para lista) refeita uma vez por frame, olhando só as 9 células vizinhas.
3. **O drone é mais rápido que o jogador** (11 contra 10 m/s). Em horda isso impede recuar. Criar variantes de prefab para a horda; os originais ficam como estão.
4. **Dano de contato não tem intervalo do lado do jogador.** O tempo de 1,2 s é de cada inimigo, então 10 drones juntos tiram 50 de uma vez. Só durante a partida, ignorar dano de contato por 0,35 s depois de um contato. Balas continuam sempre acertando.
5. **`ClearAll` destrói em vez de devolver ao pool.** Trocar por devolução, incluindo quem está em `UpdateDying`.
6. **Muitos avisos e explosões ao mesmo tempo.** Máximo de 3 inimigos carregando tiro por vez, e o som da explosão comum toca no máximo a cada 0,06 s. O efeito visual sempre aparece.

## 4. Scripts novos (`Assets/TesteFPS/Scripts/Horda/`)

| Script | Responsabilidade |
| --- | --- |
| `GameClock` | Único dono do `Time.timeScale` |
| `RunController` | Estados `Preparando, EmCombate, Escolhendo, Extraindo, Fim`; relógio, vitória, derrota, reinício |
| `RunDefinition` (ScriptableObject) | Duração, linhas de spawn, cercos, chefes, teto de vivos |
| `WaveDirector` | Lê a `RunDefinition` e chama o `EnemySpawner` |
| `SoulOrbs` | Um gerente para todas as almas: movimento, ímã, coleta |
| `RunProgress` | Neferium, nível, custo do próximo, upgrades escolhidos |
| `UpgradeData` (ScriptableObject) | Nome, texto por nível, ícone, tipo de efeito, valores por nível, peso |
| `RunStats` | Multiplicadores da partida. As armas leem daqui |
| `UpgradePanel` | As três cartas |
| `AutoTurret` | A primeira arma automática |
| `BossBrain` | Ataques do miniboss e do chefe |
| `RunResultPanel` | Relatório de extração ou fatura de óbito |

**Regra para os upgrades:** o valor do Inspector nunca muda durante o jogo. Cada arma calcula `valor base × RunStats`. Fora da partida, `RunStats` vale 1 em tudo, então o treino se comporta igual a hoje. O `RunController` zera `RunStats` ao começar e ao terminar.

### Diretor de ondas
Cada linha tem inimigo, início, fim, taxa por minuto no começo e no fim, e tamanho do grupo. Um acumulador por linha soma `taxa / 60 × deltaTime` e cria um grupo quando chega ao tamanho dele. No teto de vivos, o acumulador zera, para não soltar tudo de uma vez depois.

| Linha | Início | Fim | Por minuto (começo → fim) | Grupo | Máx. vivos |
| --- | --- | --- | --- | --- | --- |
| Drone de horda | 0:00 | 4:40 | 45 → 200 | 3 | teto geral |
| Atirador de horda | 1:00 | 4:40 | 4 → 12 | 1 | 8 |
| Pesado de horda | 2:00 | 4:40 | 4 → 14 | 1 | 10 |

- Teto geral: **300 vivos**, num campo só (`RunDefinition.maxAlive`). A meta futura é 500. Nesta etapa a partida raramente passa de 120.
- Mínimo de vivos: 10 no começo, 45 no fim. Se cair abaixo, o diretor cria mais um grupo de drones a cada 0,5 s. Isso evita tela vazia para quem está forte.
- Vida dos inimigos: `base × (1 + 0,12 × minutos)`.
- Nascem entre 32 e 50 m, dentro da arena, fora de paredes e, quando possível, fora da tela. Com o jogador andando, 40% nascem na direção do movimento.
- Inimigo comum a mais de 80 m é reposicionado no anel de nascimento, com a mesma vida. Não vale para chefes.
- Com o miniboss vivo, as taxas caem pela metade. Com o chefe, vale o limite de 30 drones.

### Inimigos da horda (variantes dos prefabs atuais)

| | Vida | Velocidade | Contato | Tiro | Neferium |
| --- | --- | --- | --- | --- | --- |
| Drone de horda | 20 | 7,5 | 5 | não | 1 |
| Atirador de horda | 50 | 6 | 5 | igual ao atual, dano 10 | 2 |
| Pesado de horda | 140 | 5 | 12 | não | 6 |

### Miniboss e chefe
Usam o modelo do `BonecoPesado` como provisório, em escala maior. Imunes a empurrão e têm barra de vida no topo da tela.

| | `VANGUARDA` (2:30) | `COMANDANTE` (5:00) |
| --- | --- | --- |
| Vida (já com o tempo) | 1.170 | 3.700 |
| Escala / velocidade | 1,6 / 5 m/s | 2,2 / 6 m/s |
| Ataque 1 | Investida: linha no chão por 0,8 s, corre 25 m a 22 m/s, dano 25 | A mesma investida, duas seguidas |
| Ataque 2 | Leque de 5 balas, aviso de 0,6 s, dano 10 cada | Chuva: 6 círculos no chão por 1,2 s, dano 20 cada |
| Ataque 3 | não tem | Onda no chão, aviso de 0,8 s, dano 20. Pulo ou planar desvia |
| Descanso entre ataques | 2,0 s | 1,6 s; 1,1 s abaixo de 40% da vida |
| Neferium | 30 | 60 |

Os três ataques pedem o que o mecha já faz: dash contra a investida, movimento contra a chuva, pulo contra a onda.

## 5. Almas e níveis

- Cada inimigo solta **um** orbe com o valor inteiro. Pesados e chefes soltam um orbe maior.
- Visual: esfera preta `#020204` que não recebe luz, com borda clara fina. O brilho na borda precisa aparecer contra o chão escuro.
- Voo: fica parado 0,25 s e depois é puxado se estiver a menos de 8 m. Acelera até 35 m/s e é coletado a 1,5 m do centro do mecha. A distância conta só no plano, para funcionar no pulo e planando.
- Máximo de 250 orbes. Acima disso, o valor novo entra no orbe mais próximo.
- Não há coletor físico: `SoulOrbs` move todos num laço só, sem colisor nem `Update` por orbe.
- Som de coleta sobe de tom em sequência e reinicia após 0,4 s.
- O Neferium coletado faz duas coisas: enche o nível e fica no porão da nave, para a tela final. Subir de nível não gasta o saldo.
- Custo do nível atual para o próximo: `6 × nível` (6, 12, 18, 24...). A conta dá entre 14 e 16 níveis em 5 minutos.

## 6. As cartas

Ao encher a barra, o tempo para, a tela escurece 60% e aparecem 3 cartas diferentes. Escolha por mouse, `1` `2` `3`, setas com Enter ou controle. As cartas ficam travadas por 0,35 s, para o tiro em andamento não escolher sozinho. Se subir dois níveis de uma vez, as escolhas entram em fila. Uma troca de cartas grátis por partida.

| Upgrade | Níveis | Por nível | Onde aplica |
| --- | --- | --- | --- |
| Calibre | 5 | +15% de dano em tudo | rifle, mísseis, torreta |
| Cadência | 5 | −10% no intervalo de tiro (multiplica) | `PlayerWeapons.fireInterval`, torreta |
| Radiador | 3 | −20% de calor por tiro, +20% de resfriamento | `heatPerShot`, `coolPerSecond` |
| Perfuração | 3 | a bala atravessa +1 inimigo | `Projectile` do jogador |
| Marcação | 3 | +2 mísseis por salva, marca 15% mais rápido | `maxLocks`, `lockInterval` |
| Ogiva | 3 | +20% de raio de explosão | `HomingMissile.blastRadius` |
| Capacitor | 4 | +15 de energia máxima, +15% de recarga | `PlayerEnergy` |
| Propulsor | 3 | +8% de velocidade, +20% de combustível | `Player.maxSpeed`, `maxFuel` |
| Coletor | 3 | +35% de alcance das almas | `SoulOrbs` |
| Blindagem | 4 | +25 de vida máxima e cura 25 | `PlayerHealth` |
| **Torreta de ombro** | 5 | arma nova, abaixo | `AutoTurret` |

**Torreta de ombro:** atira sozinha no inimigo mais próximo a até 35 m, com linha livre. Nível 1: 8 de dano a cada 0,5 s. Cada nível: +4 de dano. Nos níveis 3 e 5, +1 projétil para outro alvo. Não gera calor nem gasta energia. Ela garante que a sensação de bullet heaven exista já na etapa 1, com o rifle ainda na mão do jogador.

**Preparar para raridades** (as chances entram na etapa 2)
- Enum `Rarity` com Comum, Incomum, Raro e Lendário, num campo da **carta oferecida**, não do `UpgradeData`. Por enquanto, tudo sai Comum.
- `RunProgress` guarda nível e força somada de cada upgrade. Cada carta soma `1 × multiplicador`, que nesta etapa é 1. As armas leem a força somada para valores numéricos e o nível para partes inteiras.
- Um lugar só para sortear: `UpgradeRoller`, com semente opcional para testes.
- A carta já reserva a borda de cor e quatro marcas.

**Sorteio**
- Só entram upgrades abaixo do nível máximo, sem repetir na mesma tela.
- Se a torreta não apareceu até a terceira escolha, a terceira escolha traz ela.
- Cada carta mostra ícone, nome, nível novo e o valor antes e depois, como `Intervalo 0,18 s → 0,16 s`.
- Tudo no máximo: oferecer reparo de 50 de vida ou 20 de Neferium.

**Perfuração:** guardar quem a bala já atingiu e limpar essa lista ao relançar do pool. O `SphereCast` continua do ponto do acerto.

## 7. A conta por trás dos números

- O rifle faz 10 de dano a cada 0,18 s, cerca de 56 por segundo. Contando a trava por calor, cai para perto de 45.
- Toda a recarga de energia em mísseis (18 por segundo, 10 cada, 45 de dano) soma até 81 por segundo, sem contar a área.
- A simulação considerou 45, 60 e 80 de dano real por segundo no nível 1, +10% por nível e 85% das almas coletadas. O resultado foi de 620 a 720 abates e nível 15 a 17. Só com 45 a horda acumula de verdade no fim, passando de 100 vivos.
- O mínimo de vivos, os cercos e o relógio não dependem dessa conta, então o ritmo se mantém mesmo que ela erre.

**Se ao jogar ficar errado, mexa nesta ordem:** taxa final dos drones, vida por minuto, custo do nível. O dano das armas fica por último.

## 8. HUD e telas

- Relógio no topo ao centro. Barra de nível fina na borda de cima, com o número. Contador `NFS-0` perto dos abates. Nada disso cobre a mira.
- Mostrar o relógio também em FPS, no vidro do cockpit.
- Os orbes não aparecem no radar. O miniboss, o chefe e a caixa aparecem, com marca na borda se estiverem fora.

**Extração concluída**

`CONTRATO S01 CUMPRIDO` · tempo · abates · nível · Neferium extraído · upgrades escolhidos. Botões `NOVO CONTRATO` e `MENU`.

**Morte: `FATURA DE ÓBITO OPERACIONAL`**

| Item | NFS-0 |
| --- | --- |
| Reimpressão corporal | 2.750 |
| Soul Frame de reposição | 6.270 |
| Reindexação de memória | 480 |
| **Somado à dívida** | **9.500** |

Abaixo: `CARGA NÃO EXTRAÍDA: PERDIDA` e o valor. Nesta etapa a fatura é só leitura. A dívida salva entra na etapa 3. Os textos usam só a camada pública da lore e são provisórios.

## 9. Ordem de trabalho

1. `GameClock` e os outros cinco ajustes da seção 3. Testar treino, tutorial e pause.
2. `RunController`, modo no `GameSession`, relógio, morte e reinício, ainda com o spawn antigo.
3. `WaveDirector` com `RunDefinition` e as variantes de inimigos.
4. Almas, nível e contador.
5. Cartas e `RunStats`, uma por vez, na ordem da tabela. A torreta por último.
6. Miniboss, chefe e caixa.
7. Telas finais, sons e build.

O jogo abre e joga ao fim de cada passo.

## 10. Pronto quando

- [ ] Da tela inicial até a tela final e de volta, três partidas seguidas, sem reiniciar o jogo.
- [ ] A segunda partida começa com vida, calor, energia, upgrades, abates e música zerados.
- [ ] Treino, tutorial, FPS/TPS, mira, mísseis, dash, planar e pulo duplo se comportam como antes, com os mesmos números.
- [ ] Subir de nível durante hit stop, salva de mísseis, dash e troca de câmera não solta o tempo nem escolhe carta.
- [ ] Pausar com as cartas abertas e voltar mantém as cartas e o tempo parado.
- [ ] Morrer no mesmo frame em que o chefe morre dá um resultado só: morte.
- [ ] Morrer com almas voando ou com mísseis no ar não gera erro no Console.
- [ ] A primeira escolha chega em até 20 s, e uma partida completa dá entre 10 e 18 níveis.
- [ ] Build de desenvolvimento a 1920x1080, no pico real da partida: até 11 ms por quadro em média, em FPS e em TPS, na RTX 3070. Medir também com 300 e registrar.
- [ ] Jogável do começo ao fim só com controle.

**Quem aprova:** `qa` confere esta lista no diff e nos registros. `game-designer` **aprova os valores** com partidas registradas (tempo, vivos, nível e vida a cada 10 s) e compara com as referências da seção 11 do plano. Sem o piloto automático pronto, bastam três partidas dirigidas pelo editor. `ui-designer` e `art-director` olham capturas das cartas, do HUD em FPS e TPS e das duas telas finais. `narrative-writer` revisa os textos. Problema grave do `qa` impede fechar a etapa; ajuste de gosto vai para a etapa seguinte.
