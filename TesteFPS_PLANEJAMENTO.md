# Teste FPS: planejamento

Teste descartável. Tudo vive só na branch `teste/FPS` e não entra no Projeto Alma.
O conteúdo novo fica em `Assets/TesteFPS/`. A cena original (`Playground`) e o prefab `PlayerRoot` não mudam:
o teste usa uma cena e uma variante de prefab próprias. Fora da pasta só mudam `Player.cs`, `GameInput.cs`,
`ThirdPersonCameraController.cs`, o Input Actions e as layers.

## 1. Features pendentes do Player
- Gravidade própria (30 m/s², queda 1.5x, limite de queda), pulo por altura com jump buffer e coyote time, batida no teto.
- Propulsores com combustível, rotação pela câmera, velocidade zerada contra paredes.
- `PlayerAnimator` com blend tree 2D (parado, frente, trás, lados), subida, queda e dash.
- Layers das decisões: Ground 6, Player 7, Enemy 8, PlayerProjectile 9, EnemyProjectile 10, Pickup 11.

## 2. Câmera FPS e TPS
- Segunda câmera Cinemachine na altura da cabeça; troca por prioridade a qualquer momento (`V` / Select).
- Em FPS o corpo vira só sombra e aparece o cockpit: estrutura escura, braços com as armas, detalhes verde-água.

## 3. Combate (igual nos dois modos)
| Estado | Retícula | Mira |
| --- | --- | --- |
| Sem mirar | Círculo grande | Automática no inimigo dentro do círculo, com antecipação e dispersão (alguns tiros erram) |
| Mirando | Círculo pequeno | Manual. Só assistência: câmera desacelera perto do alvo e a bala corrige até ~1.5° |

- Recoil na câmera e na arma, armas da Kenney nas duas mãos, tiro alternado.
- Mísseis no shoulder button (`Q` / LB): segurar marca inimigos, soltar dispara.
- Animações de tiro (mecha e braços do cockpit), mira e lançamento de míssil.
- Inimigos simples em ondas para ter no que atirar, vida do jogador e radar.

## 4. Juice
- FOV: abre no dash, fecha na mira, pequeno tranco no tiro.
- Camera shake por Cinemachine Impulse: tiro leve, dash, pouso, dano, explosão. Mais fraco em FPS, por conforto.
- Hit stop curto só nas mortes por míssil, hit marker, piscada no inimigo, clarão, traçante, impacto e explosão.
- Regra: todo evento tem resposta visual e sonora em até 100 ms.

## 5. Assets
- VFX: Free Quick Effects Vol 1 (Gabriel Aguiar), já na conta da Asset Store.
- Kenney: Blaster Kit, Space Kit, Crosshair Pack, Particle Pack, Sci-fi/Impact/Interface Sounds, Music Jingles, fonte Kenney Future.

## 6. Verificação
Compilar sem erros, entrar em Play, testar movimento, os dois modos, mira automática e manual, mísseis e capturar telas.

## 7. Ajustes da análise de Luna Abyss e Armored Core VI
A análise se baseou em guias e análises escritas, não nos vídeos inteiros. Os valores são ponto de partida.
- **Antecipação igual nas duas miras.** Na manual, vale mirar no inimigo ou um pouco à frente dele (até 1.5°).
- **Círculo por modo:** 0.20 em TPS e 0.15 em FPS; mísseis 0.38 e 0.285. O FOV maior do FPS deixava a mira fácil demais.
- **Mira automática com atraso** (taxa 10/s) e dispersão de 1.2° a 2.2°: de perto acerta quase tudo, de longe erra parte.  Valores atuais na seção 13.
- **Retícula por distância:** verde-água sem alvo, branca acima de 45 m, vermelha até 45 m, com os metros embaixo.
- **Mísseis:** um anel enche em 0.15 s antes de cada marca.
- **Inimigos justos:** aviso de 0.4 s antes do tiro, ninguém atira de fora da tela em FPS, arco mostra de onde veio o dano.
- De fora: travar a câmera no inimigo, superaquecimento da arma e escudos por cor.

### Medição (alvo do tamanho do Drone, 2 s de tiro, 19 ou 20 tiros por linha)
| Situação | FPS | TPS |
| --- | --- | --- |
| Automática, parado a 30 m | 20/20 | 19/19 |
| Automática, parado a 50 m | 14/19 | 10/19 |
| Automática, parado a 67 m | 11/19 | 9/20 |
| Automática, cruzando a 11 m/s, 40 m | 10/19 | 17/20 |
| Manual, cruzando a 11 m/s, 40 m | 15/19 | 16/20 |

Amostra pequena: serve para comparar perto e longe, não para comparar FPS com TPS.

## 8. Segunda rodada: correções e juice
### Pedidos do Rafael
- **Uma arma só**, quase o dobro do tamanho, na mão direita do mecha nos dois modos. Em FPS ela fica do lado de fora das telas.
- **Cockpit de telas:** as barras viraram divisórias finas entre telas. As telas ligam em sequência ao entrar e chiam do lado do golpe.
- **Painel diegético** na parte de baixo: radar, blindagem, energia, propulsor, calor, dash e mísseis. Em TPS os mesmos dados ficam em arcos.
- **Energia única (100):** dash gasta 25, cada míssil gasta 10, recarrega 18 por segundo depois de 0.7 s. O propulsor continua com tanque próprio.
- **Superaquecimento:** cerca de 3.3 s de tiro contínuo. Trava por 2 s. Avisos: arco perto da mira, barra no painel, arma em brasa, bip e vapor.

### Juice aplicado do plano de pesquisa
| Efeito | FPS | TPS |
| --- | --- | --- |
| Tremor | na cabine e na arma | na câmera, com direção |
| Inclinação de lado | só a cabine | câmera, até cerca de 2.3° |
| Coice | arma grande na tela | braço e tronco |
| Dash | cabine desliza, telas acendem, onda à frente | corpo inclina, rastro, onda atrás |
| Dano | telas do lado atingido, arco e bordas | arco e bordas |

- Nos dois: teto para a soma dos tremores, pausa curta só nos abates grandes, destroços, morte em dois tempos do drone pesado,
  marca no chão, X em cima de quem foi atingido, cápsulas, luz do clarão, mola no pouso, poeira ao planar, vibração do controle por evento,
  vozes reservadas para sons importantes e F2 para comparar os efeitos em 100%, 50% e 0%.
- Mudança para comparar: tiro a cada 0.14 s com dano 14 (antes 0.10 s e dano 10). O dano por segundo é igual. Valores antigos em `PlayerWeapons.cs`.
- O FOV do FPS subiu de 65 para 78. A câmera do projeto é física e corta parte do ângulo, então 65 mostrava só cerca de 52° na vertical.
- De fora: música (a Kenney só tem vinhetas), balanço ao andar, motion blur, câmera lenta em abate comum e números de dano.

### Medição (2 s de tiro, 14 tiros por linha; compara perto e longe, não FPS com TPS)
| Situação | FPS | TPS |
| --- | --- | --- |
| Automática, parado a 30 m | 14/14 | 14/14 |
| Automática, parado a 50 m | 12/14 | 10/14 |
| Automática, parado a 67 m | 9/14 | 5/14 |
| Automática, cruzando a 11 m/s, 40 m | 9/14 | 9/14 |
| Manual, cruzando a 11 m/s, 40 m | 11/14 | 12/14 |

24 inimigos e uma salva, no editor: 67 fps em FPS e 75 fps em TPS.

## 9. Rodada 3: interface de cockpit menor e playground de teste

### Interface em primeira pessoa
- O painel de baixo ficou só com energia, propulsor e mísseis. O resto foi para o vidro (`CockpitHud`): blindagem no topo, radar à direita, círculo do dash à esquerda e a silhueta da arma, que enche conforme o calor.
- As molduras agora são linhas finas nas bordas, com o centro livre.
- O contador de abates só aparece em terceira pessoa.

### Bonecos de treino (`TrainingDummy`)
- Três tipos com personagens da Kenney: leve (70 de vida), comum (140) e pesado (360).
- Ficam parados em idle, inclinam ao levar tiro, caem e explodem ao morrer e voltam depois de 3 segundos.
- Tiro na cabeça causa 1,5x de dano.
- Os drones antigos continuam no projeto: desligue `trainingMode` no `EnemySpawner`.

### Leitura do combate
- `EnemyHealthBars`: ícone, nome e barra vermelha acima da cabeça, com o pedaço perdido sumindo aos poucos.
- `HitFeedback`: números de dano (branco no corpo, amarelo na cabeça, laranja no míssil), hit marker e caveira no abate.

### Arena
- 240 x 240 m em blocos de prototipação: pista de tiro (20, 40, 60 e 80 m), grupo para mísseis, altura, cobertura e corredor de dash.
- `CombatButton`: um tiro começa o combate (vermelho) e outro volta ao treino (verde). Se o jogador morrer, o treino volta sozinho. A mira automática e os mísseis ignoram o botão.

### Mira automática
- Entre inimigos alinhados na tela, ela agora prefere o que está mais perto.

## 10. Rodada 4: mecha de cápsulas, câmera do cockpit e som

### Interface
- Proporções seguindo a imagem do Rafael: blindagem no topo, radar à direita, dash e arma nos cantos de baixo.
- A vida só aparece em inimigos a até 420 px da retícula e 36 m. O alvo da mira mostra também ícone e nome.

### Câmera do cockpit
- Arma, braço e cabine ficam na camada 12, desenhada por uma câmera de overlay (`CameraDoCockpit`) com FOV fixo de 40°.
- O zoom da mira e o aumento de FOV do dash mudam só o cenário. A arma e a cabine não esticam.
- As balas são criadas no mundo principal, no ponto da tela em que o cano aparece.

### Mecha de cápsulas (`MechaCapsulas`)
- Corpo inteiro feito com cápsulas em tons de cinza, por código. Os inimigos também ficaram cinza.
- O braço da arma é posicionado por `PlayerAnimator.PoseWeaponArm`: braço para baixo, cotovelo a 90°, antebraço na horizontal e arma apoiada por cima.

### Fundamentos de animação usados
| Fundamento | Onde aparece |
| --- | --- |
| Antecipação | agachada antes do dash (0,05 s), do pulo e dos mísseis |
| Comprimir e esticar | dash e pulo |
| Ação sobreposta | tronco, cabeça e braço chegam depois do quadril |
| Continuação e acomodação | freada depois do dash, pouso que passa do ponto e volta |
| Arcos e troca de peso | deslize com um pé empurrando por vez, respiração parado |

- A 20 m/s um passo de corrida ficaria rápido demais. Por isso o mecha desliza com os propulsores, em quatro direções.

### Som
- Sem som de fundo contínuo. O propulsor só toca ao planar ou acelerar, na metade do volume antigo.
- Tiros trocados por sons reais de arma que já estavam em `Assets/StorePackages/Audio` (origem em `Assets/TesteFPS/Audio/ORIGEM.md`).
- Música calma no treino e intensa no combate, com transição de 1,2 s. F3 liga e desliga. Créditos em `Assets/TesteFPS/Musica/CREDITOS.md`.

### Mixagem
Mixer em `Assets/TesteFPS/Audio/Mixer_Teste.mixer` (dois cliques abrem a janela Audio Mixer). Para ajustar durante o Play, ligue "Edit in Play Mode" no alto da janela. Essas mudanças ficam salvas.

| Grupo | Volume | O que toca | Efeitos |
| --- | --- | --- | --- |
| Master | 0 dB | tudo | limitador (Duck Volume, -6,5 dB), para não estourar |
| Musica | +1,2 dB | treino e combate | corta abaixo de 45 Hz, abaixa nas explosões |
| Armas | -3,5 dB | tiro e míssil do jogador | corta abaixo de 30 Hz, reforço em 170 Hz, abaixa um pouco nas explosões |
| Inimigos | -2 dB | carga, tiro inimigo, bala acertando | corta abaixo de 70 Hz |
| Explosoes | +1,5 dB | explosões e dano no jogador | corta abaixo de 35 Hz, reforço em 300 Hz, envia para Musica e Armas |
| Interface | -3 dB | bipes, avisos, vinhetas | corta abaixo de 120 Hz |
| Movimento | -3 dB | dash, pulo, pouso, propulsor | corta abaixo de 60 Hz |

- O volume geral de cada tipo de som é o do grupo. No código ficou só a diferença entre sons do mesmo grupo. O campo `sfxVolume` e o `Duck()` saíram, porque o mixer faz o trabalho deles.
- Qual som vai em qual grupo: `TesteAssets.Awake`.
- Explosão comum a 25 m: estava cerca de 11 dB abaixo dos tiros, agora cerca de 3 dB. A música cai uns 4 dB nela e uns 6 dB na pesada, e volta em pouco mais de 1 s.
- Dash, pulo e míssil usavam um som de 5 s que não sumia. Agora têm até 1 s.
- Vozes: de 24 para 28 (8 reservadas para explosão, dano e abate). Uma voz livre é usada antes de cortar outra.
- F3 e a troca de música continuam iguais.

### Desempenho
Combate com 32 inimigos, 1920x1080, RTX 3070 e Ryzen 7 3700X.

| Modo | Editor | Build de desenvolvimento |
| --- | --- | --- |
| FPS | 17,8 ms | 5,5 ms |
| TPS | 14,8 ms | 4,4 ms |

- O editor custa cerca de 6 ms por quadro. Para saber o desempenho real, meça na build.
- A câmera do cockpit é o maior custo próprio do modo FPS. O `VolumeDoCockpit` (camada 13, só ela enxerga) desliga os reflexos nela sem mudar a imagem: cerca de 0,5 ms a menos ligando e desligando no editor. É pouco: no combate completo a média quase não mudou.

## 11. Rodada 5: modelo novo em TPS, sons e cadência
- **Modelo:** `Assets/TesteFPS/Modelo/Mecha_OrbitalFrame_Unity.fbx`, em escala 1,65 e com o material dele (`Mecha_Clay`). Substitui o `MechaCapsulas` da seção 10, e as animações antigas saíram do projeto. O modo FPS não muda.
- **Animações do FBX em uso:** parado, marcha, quatro direções, dash (início, loop e fim, em quatro direções), pulo, planar, queda, pouso, mísseis, dano (metade da força) e morte. `Mecha_Mira_Rifle` e `Mecha_Tiro_Rifle` ficaram de fora, porque usam os dois braços esticados.
- **Tiro:** `PlayerAnimator` posa o braço direito por cima do clipe. Braço para baixo, antebraço na horizontal, arma apontada para o alvo e coice por mola. Na morte, o braço volta a seguir o clipe.
- **Mísseis:** saem das asas.
- **Cadência:** intervalo de 0,14 para 0,09 s, dano de 14 para 10, calor de 0,045 para 0,029 e recoil de 0,8 para 0,55. Dano por segundo de 100 para 111. Superaquece com 35 tiros, em 3,3 s.
- **Sons:** origem em `Assets/TesteFPS/Audio/ORIGEM.md`. No trecho de tiro da gravação, o grave (até 150 Hz) caiu cerca de 9 dB, e o agudo, onde fica o impacto, subiu cerca de 7 dB.
- **Linhas do dash:** correm no sentido contrário à direção real do dash. Seguem a posição da câmera, mas não a rotação (`MovementFeel`).

## 12. Rodada 6: interface redesenhada para leitura
Pesquisa, comparação e medições: https://claude.ai/artifact/CUt6d5qKEFTndXQcBFMbRn

### Regra
Quanto mais urgente a informação, mais perto da mira. Branco = normal, âmbar = atenção, vermelho = inimigo ou perigo.

| Prioridade | Informação | Onde | Script |
| --- | --- | --- | --- |
| 1 | mira, alvo, acerto, direção do dano | centro | `HudController`, `HitFeedback` |
| 2 | energia e calor (arcos), aviso grave | em volta da mira, só fora do repouso | `HudController` |
| 3 | blindagem, dash, calor da arma, energia, propulsor, mísseis | bordas, mesmo lugar em FPS e TPS | `CockpitHud`, `MechaRow`, `CockpitPanel` |
| 3 | mapa e abates | FPS em cima à direita, TPS em cima à esquerda (maior) | `HudRadar` |
| 4 | nome, distância e vida do alvo; barra pequena nos feridos | em cima do inimigo | `EnemyHealthBars` |

### Onde ajustar
- **Cores, fontes, tamanho dos textos e placa:** `Assets/TesteFPS/UI/EstiloDoHud.asset`. Vale para a interface inteira.
- **Cantos em FPS e TPS:** `CockpitHud`, campos Corner Fps e Corner Tps.
- **Quantidade de barras e números de dano:** `EnemyHealthBars` e `HitFeedback`.
- **Som da trava:** `AimSystem`, campo Lock Volume (0,07; antes era 0,35, ou seja, 14 dB a menos). Só toca quando a mira estava vazia, com intervalo mínimo de 0,6 s.

### Peças reaproveitadas
`HudUI` cria textos, imagens, barras e arcos. `HudLabel` é o texto com placa. `MechaRow` é a fileira de energia, propulsor e mísseis: a mesma no painel do cockpit e na faixa de baixo em TPS.


### Ajuste depois da revisão
Voltaram os vermelhos antigos: perigo puxado para o laranja, barra dos inimigos mais escura e o brilho vermelho nas bordas com a força e o tamanho de antes. Ele fica atrás dos textos. Cores em `EstiloDoHud.asset`, campos Danger e Enemy Health.

A silhueta da arma voltou ao desenho antigo (contorno claro, sem placa), menor e igual em FPS e TPS. Tamanho em `CockpitHud`, campo Weapon Width (165; a antiga tinha 250). O número fica sempre branco com borda escura, porque em laranja sumia no chão claro.

O mapa voltou ao desenho antigo: em TPS grande, em cima à esquerda; em FPS com 70% do tamanho, em cima à direita. As linhas continuam brancas. Lugar em `CockpitHud`, campo Map Tps; tamanho no cockpit em `HudRadar`, campo Cockpit Scale.

## 13. Rodada 7: mais precisão sem mirar
| Campo (no prefab `PlayerRoot_TesteFPS`) | Antes | Agora |
| --- | --- | --- |
| `PlayerWeapons` Hip Spread (graus) | 1,2 | 0,6 |
| `PlayerWeapons` Spread Bloom (graus) | 1,0 | 0,4 |
| `PlayerWeapons` Pre Lock Spread | 1,8 | 1,4 |
| `AimSystem` Tracking Rate | 10 | 25 |

Chance de acerto no Boneco Leve, o menor (cerca de 1.500 tiros sorteados por linha, rajada de 2,4 s; em movimento = 9 m/s de lado):

| Distância | FPS antes | FPS agora | TPS antes | TPS agora | Mirando (FPS / TPS) |
| --- | --- | --- | --- | --- | --- |
| 30 m, parado | 68% | 100% | 67% | 100% | 100% / 96% |
| 30 m, em movimento | 45% | 91% | 41% | 92% | 92% / 92% |
| 45 m, parado | 36% | 93% | 37% | 94% | 100% / 100% |
| 45 m, em movimento | 34% | 78% | 31% | 77% | 100% / 96% |
| 67 m, parado | 17% | 67% | 15% | 69% | 100% / 100% |
| 67 m, em movimento | 17% | 65% | 15% | 63% | 100% / 100% |

A conta supõe que o alvo segue em linha reta. Quando ele troca de direção com a bala no ar, o acerto real cai: nos tiros reais em movimento a 67 m foram 11 de 25 (FPS) e 13 de 26 (TPS) sem mirar, e 16 e 17 de 25 mirando.

## 14. Rodada 8: movimento, câmera e arma

Tudo fica no prefab `PlayerRoot_TesteFPS`. O prefab original não mudou.

| O que | Antes | Agora | Componente e campo |
|---|---|---|---|
| Tremor | 1 | 0,2 | `CameraFeel`, Shake Intensity |
| Altura do pulo | 2,5 m | 5,3 m | `Player`, Jump Height |
| Pulo duplo | não havia | 1 extra de 5,3 m | `Player`, Air Jumps e Air Jump Height |
| Velocidade | 20 m/s | 10 m/s | `Player`, Max Speed |
| FOV do TPS (normal / mirando) | 38 / 27 | 48 / 40 | `CameraFeel` |
| FOV do FPS (normal / mirando) | 78 / 50 | 85 / 56 | `CameraFeel` |
| FOV extra do dash | 32% | 26% | `CameraFeel`, Dash Fov Kick |
| Distância da câmera mirando em TPS | 9,5 m | 12 m | `ViewModeController`, Tps Aim Distance |
| Círculo da mira automática (TPS / FPS) | 0,2 / 0,125 | 0,155 / 0,11 | `AimSystem` (mesmo ângulo no mundo de antes) |
| Sensibilidade (mouse e controle) | 1 | 0,5 | `ThirdPersonCameraController` |
| Tempo entre tiros | 0,09 s | 0,18 s | `PlayerWeapons`, Fire Interval |
| Calor por tiro | 0,029 | 0,0222 | `PlayerWeapons`, Heat Per Shot |
| Tempo até a dispersão máxima | 0,8 s | 1,6 s | `PlayerWeapons`, Bloom Time |

- Planar usa Parado e Locomocao. A camada `Asas` do controlador, com a máscara `Mascara_Asas`, abre só as asas. O leque e o tamanho ficam em `PlayerAnimator` (Wing Open, Wing Scale) e a chama em `MovementFeel` (Back Scale, Back Speed, Back Rate).
- Cada toque no ar gasta um pulo extra. Segurar o botão só plana, quando o mecha começa a cair.
- `LimitesDaArena` na cena são paredes invisíveis acima dos muros, porque o pulo duplo alcança mais alto.

## 15. Rodada 9: menu, pause, tutorial e build do playtest

- Cena `Menu` (primeira da build) e `TesteFPS`. O `Playground` não entra na build do playtest.
- Código em `Scripts/Menu`:
  - `GameSettings`: escolhas do jogador, salvas em PlayerPrefs. Sensibilidade, tremor e FOV são relativos ao prefab, então mudar o prefab muda o padrão do menu.
  - `MenuKit`: um por cena. Cria botões, barras e opções no estilo do HUD e aplica as configurações.
  - `SettingsPanel`: a tela de configurações, igual no menu e no pause. `MainMenu`, `PauseMenu` e `Tutorial` são as outras telas.
- Volumes: parâmetros `VolumeGeral`, `VolumeMusica` e um por grupo de efeitos, expostos no `Mixer_Teste`. 100% é a mixagem original.
- A qualidade gráfica só muda na build. No editor ela alteraria o arquivo do URP do projeto.
- F2 (efeitos) e F3 (música) saíram. As duas funções estão nas configurações.
- Correção: `TesteAssets.Get` cria os bonecos já no lugar. Vindo do menu, eles nasciam empilhados na origem.
