# Andamento do vertical slice

Branch `teste/FPS`. Leia este arquivo primeiro para continuar de onde parou.
Plano completo: `Plano_Vertical_Slice.md`. Valores e aprovações: `Balanceamento.md`.

## Etapa 1: contrato curto (5 minutos)

**Feito**
- Partida completa, treino, tutorial, cartas e pause testados. Build em 1080p: 300 inimigos a 236 qps (TPS) e 207 (FPS); 500 a 146 e 124.
- Game designer aprovou (27 partidas). Depois entraram contêineres, uma jazida, um coletor e `healOnLevel` 15. Num lote novo de 9: Iniciante 0 de 3, Médio 2 de 3, Bom 3 de 3.

**Falta**
- Conferir a mixagem. Ninguém ouviu os sons novos.
- Partida inteira só com controle e três partidas seguidas.

## Etapa 2: contrato de 20 minutos

**Feito**
- 6 módulos, evoluções, 12 protocolos, raridades, banir carta, 12 powerups, contêineres, jazida, coletor, terminal de risco, extração antecipada, silhueta, céu escuro aos 15 minutos e os chefes.
- Rodada 4 do game designer aplicada: Bateria, Bastião e Eco com menos vida, cerco das 9:45 menor. A Sombra foi de 58500 para 22000 por estimativa minha: ninguém chegou nela.

**Provisório**
- O Rafael pediu um décimo das partidas automáticas. Duas partidas mostram se algo quebrou, não se o contrato está equilibrado. Os valores precisam de gente jogando.

## Etapa 3: base, engramas, dívida e peças

**Feito**
- Engrama cai, vai para a mochila, é extraído, decodificado na Oficina, equipado no Hangar, aparece no mecha e no cockpit, muda a partida e continua salvo ao reabrir. Arquivo estragado cai na cópia.
- 12 peças, 5 armas, 40 vagas no cofre, favorito, desmontar, calibrar, dívida, histórico, falas da tripulação, apagar progresso.
- QA: 1 grave, 7 médios e 6 leves. Todos corrigidos; os 8 principais têm teste automático.
- Interface aprovada na revisão.

**Falta**
- Conferir no controle, só com o direcional, todos os botões do Hangar.

## Etapa 4: arte e som

**Feito**
- Pátio S01: 16 modelos, 94 peças, 65 mil triângulos, céu da colônia, 5 materiais. Aparece só nos contratos. O treino continua no campo antigo.
- Valores do diretor de arte aplicados: piso mais escuro, sombras mais claras, 15 minutos menos escuro.
- Mixagem medida em 6 trechos: menu a -24 LUFS, combate entre -15 e -13, sem estouro. A tela final ganhou música.

**Falta**
- Alguém ouvir os sons. Ninguém ouviu, só medimos.

## Etapa 5: ajuste fino

**Feito**
- Três contratos seguidos só no controle, com base, cartas e pause: 0 erros, memória estável.
- Abandonar contrato pede dois cliques. Quem pausava com o analógico para a frente caía nesse botão.
- Quatro dicas do primeiro contrato e três opções de leitura, testadas em jogo.

**Falta**
- Gente jogando o contrato de 20 minutos até o fim. Build em `E:\GameProjects\Projeto_Alma\Builds\Alma_VerticalSlice.zip`.

## Etapa 6: interface e progresso entre partidas (24/12)

**Feito**
- Interface: item escolhido com barra e crescimento, dicas de botões que trocam entre teclado e controle, Q/E e LB/RB para trocar de aba, Esc volta um nível por vez, botão bloqueado diz o motivo, avisos do que aconteceu, cartas com R (trocar) e B (banir).
- Extração: marcador com distância e tempo, coluna de luz verde, a 30 a 70 m do jogador. A janela não se perde mais: com chefe vivo, ela espera.
- Jazida: raio de 12 m (era 6) e 4 s (eram 8).
- Totais: 20 peças, 22 powerups e 17 armas em 4 famílias (rifle, metralhadora, escopeta e precisão).
- Engramas mais raros: o último chefe sempre solta um, os grandes 45%, os menores 15%, elites 1%. Enquanto a primeira peça não foi aberta, todo chefe solta.
- Itens mais fortes: 12, 17, 23 e 30 pontos por raridade (eram 10 a 16). Armas têm 8 poderes próprios; peças raras e lendárias herdam um poder de modelo.
- Vender: engrama fechado, item, ou todos os repetidos de uma vez. Fica o melhor de cada modelo; favoritos, em uso e aprimorados não entram.
- Reforçar engrama: paga para subir uma raridade. Aprimorar item: 5 níveis pagos, com poder novo no 3 e no 5. Substitui a calibragem, que gastava outro item.
- Aba PILOTO: 12 melhorias permanentes (`PilotUpgrades.cs`), cada nível 60% mais caro, com devolução de 100%.

**Provisório**
- Todos os preços, chances e forças novos. Precisam de gente jogando.
- Duas partidas automáticas do contrato de 20 minutos, a 2x, com peças raras, METRALHADORA ROLO rara e PILOTO no nível 2: Médio e Bom venceram, aos 20:33 e 20:40, com vida alta quase o tempo todo. Antes ninguém passava de 15:19. Cada vitória rende uns 14 mil. Sem equipamento ainda não foi medido.

**Pesquisa (progresso permanente)**
- Fraco demais não tem graça, forte demais tira o desafio da partida: por isso bônus de 4% a 8% por nível e o preço crescente. Fonte: bugnet.io/blog/how-to-design-a-roguelite-meta-progression
- Variedade cansa menos que força pura: por isso os poderes sorteados nos itens. Fonte: saschb2b.github.io/game-mechanics/concepts/meta-as-variety-not-power
- A mesma carteira paga dívida e melhorias. É a escolha que o documento de economia já pedia.

## Rodada de análise dos agentes (24/12)
Cinco agentes analisaram o jogo (jogabilidade, interface, arte e som, textos, bugs), com pesquisa. O que entrou:

**Jogabilidade**
- Ameaça 0 a V no contrato de 20 minutos (`Threat.cs`): cada vitória abre o próximo nível, com pagamento maior e um prêmio único. Escolha no Hangar.
- Aba ORDENS (`Orders.cs`): 12 objetivos que pagam uma vez.
- Dívida com vantagem a cada marco: 25% começa o contrato com uma carta, 50% corta o custo da morte pela metade, 75% libera duas peças lendárias, 100% dá um engrama lendário.
- Morrer paga os chefes já derrubados. Abandonar não paga nada.
- Contrato curto tem extração aos 3:20, por 40%.
- Sombra com 40.000 de vida (eram 22.000) e a Bateria dos 17:00 com 10.000 (eram 14.000).

**Interface**
- Build completa nas cartas, no pause e na tela final (`BuildStrip.cs`). O par de evolução acende.
- Arco âmbar para quem vai atirar fora da tela, arco vermelho com ícone para o chefe.
- Vida em número, escudo separado, arco de vida perto da mira. Avisos graves passam na frente.
- Tela final com dano por arma, ordens cumpridas e a próxima melhoria.
- Hangar compara dano por segundo, por bala, cadência, calor e perfuração.
- 9 dicas de primeira vez e COMECE AQUI no menu para quem nunca jogou.

**Textos, arte e som**
- Falas novas da tripulação e rádio curto no contrato, mudo na luta da Sombra.
- Menu e base dentro do pátio. Escopetas e armas de precisão com som, clarão e rastro próprios.
- Raridade mais visível nas peças, inimigo congelado fica azul, bolas de energia aparecem por cima dos avisos do chão.

**Bugs corrigidos**
- Sair do contrato com cartas abrindo congelava o menu.
- Extração atrasada por um chefe pagava a janela errada, e a última podia sumir com o jogador dentro.
- Tiro explosivo que perfura não explodia, e acertava o alvo direto duas vezes.
- No controle, aprimorar levava o cursor para outro botão. A confirmação de venda continuava armada ao trocar de aba.
- Inimigo comum podia nascer com a borda de elite.

**Ficou de fora por enquanto**
- Cláusulas de contrato, módulo inicial à escolha, tamanho do HUD, inimigo transparente perto da câmera, visual próprio para cada evolução.
- Cadência arredondada pelo quadro: a correção deixaria o rifle padrão até 2% mais rápido, e esse valor é do Rafael.

**Provisório**
- Todos os números acima. Medição com o jogador automático Médio, a 2x: sem equipamento, na ameaça 0, morreu aos 11:02, no BASTIÃO; com peças e arma raras e PILOTO no nível 2, na ameaça III, morreu aos 6:30, no COMANDANTE. Uma partida de cada. As ameaças I, II, IV e V e a luta nova da Sombra não foram medidas.
- Nomes COZINHA e ALA DOS PILOTOS, e as falas de dívida quitada.

## Arena maior, perseguição e mísseis (24/12)
- **Arena:** de 160 x 160 m para 400 x 400 m, 6,25 vezes a área. O pátio antigo virou o centro. Em volta: portais ao norte, pilhas de contêineres a leste, blocos em degraus ao sul, ruínas de muros a oeste e uma torre em cada canto, com alturas diferentes para servir de referência. O pátio do menu e o treino não mudaram.
- **Lugares:** jazidas, coletores e terminais aparecem a até 100 m do jogador. Contêineres de suprimento: 28 no contrato longo e 14 no curto.
- **Sem teletransporte:** inimigo longe corre até o jogador (de 32 m em diante acelera, até 30 m/s). Chefe também. Comum a mais de 120 m e fora da tela sai da partida sem efeito, e outro entra pela regra normal.
- **Entrada dos inimigos:** nascem fora da vista. Os que nascem à vista (cercos, reforços de chefe e grupos à frente de quem corre) caem do céu.
- **Mísseis:** recarga de 0,8 s para 6 s, energia de 10 para 20 por míssil, dano de 45 para 110 no alvo e 70% disso em quem está a até 9 m (antes, 50% a 5 m). A salva com a energia cheia tem 5 mísseis. Os segundos que faltam aparecem no lugar do número de mísseis. SALVA LIVRE também corta a recarga em 85%.
- **Medido no Editor:** atravessar metade da arena leva uns 10 s, com 72 a 77 quadros por segundo. Nenhum inimigo mudou de lugar de repente em 99 nascimentos. Um chefe a 202 m chegou em 11,5 s. Uma salva de 5 derrubou de 9 a 12 inimigos agrupados.
- **Provisório:** todos estes números. Jogador automático Médio, a 2x, sem equipamento, na ameaça 0: morreu aos 12:11, no BASTIÃO (antes, 11:02 no mesmo chefe). Os mísseis fizeram 43% do dano. Foi uma partida só.

## Seleção de contrato, oficina na nave e mapa do pause (24/12)

- **Seleção de contrato** (`ContractScreen`): mapa do Sistema Solar com os 11 lugares da lore. Só o Pátio S01 é jogável. Duração e ameaça são escolhidas aqui. O menu e o Hangar levam para esta tela.
- **Oficina** (`ShipInterior`): interior da nave em 3D, como no concept `09_Base_ShipHUB_TopDown`. A câmera vai da nave inteira para a bancada e depois para o mecha.
- **Mapa do pause** (`PauseMap`): planta da arena com jogador, inimigos, chefe, extração, jazidas e contêineres. Se a arena mudar, a planta em `UI/Mapas` precisa ser refeita.
- **Teste:** teclado, mouse e controle (alcance dos botões) com 0 erros.

## Interface "Monitor", base dentro da nave e pós-processamento (24/12)

- **Interface:** direção B dos concepts em todas as telas e no HUD. Placas escuras com canto cortado e transparência (`CutPlate`). O calor da arma é só número e cor, sem barrinha. Cores e fontes ficam em `UI/EstiloDoHud.asset`.
- **Base:** cada aba é um lugar da nave em 3D. Hangar no mecha deitado, Oficina na bancada, Piloto na ala dos armários, Ponte na ponte de comando, Ordens na sala de contratos. No Hangar, a câmera vai até a peça que está sendo trocada. As câmeras estão na cena `Menu`, em `Nave/Cameras`.
- **Modelo da nave:** scripts do Blender em `Docs_TesteFPS/Fontes3D/nave`. O principal é `hub.py`.
- **Pós-processamento:** análise, plano e custo em `Plano_PosProcessamento.md`.
- **Conferido no Editor:** todas as telas e abas abertas, partida, chefe e cockpit, com 0 erros.

## Concepts, interface e efeitos (24/12, tarde)

- Primeira pessoa removida. Com energia de propulsor, o mecha cai a cerca de 4 m/s. A animação de fim do dash só toca se o jogador parar.
- Tela inicial e menu: colônia da Lua ao fundo, mecha pairando, logo e fontes novos (Antonio e Saira).
- Arena de treino refeita como hangar (concept C20), com alvos leve, médio, pesado e voador.
- Pátio S01 refeito (C18 e C19): prédios gêmeos com pontes, laje com guindaste, pirâmide de 4 níveis, silos ligados por passarelas e passarela em volta da arena. Itens pequenos ficam em grupos, encostados nas estruturas.
- Pontos de interesse refeitos (C17).
- Fila da subida (`ClimbQueue`): quando o jogador fica no alto, um inimigo sobe a cada 0,7 s, até 30% dos vivos. Os outros cercam por baixo. Todos contornam paredes.
- Inimigos sem cel shading e sem contorno (pedido do Rafael em 24/12). O tom escuro e avermelhado foi testado e desfeito.
- Interface: placas com quinas chanfradas e sem contorno. O contorno ficou só no item escolhido, no chefe e nos alarmes.
- Aba EFEITOS nas configurações: névoa com feixes de sol, luz rebatida, reflexos, sombras de contato, bloom, halo, riscos de luz, desfoque de fundo e desfoque de movimento. Cada um desliga sozinho. Tudo ligado custa cerca de 3 ms por quadro no editor, com 85 inimigos.
- Nave com tinta gasta nas superfícies (`Editor/BoxUV.cs` cria as coordenadas de textura na importação).

## Gravidade zero, corpo a corpo e mais conteúdo (25/12)

**Feito**
- Arena Órbita O01, "Cemitério de Colônias": combate aéreo em todas as direções. A gravidade zero só liga nesse mapa. Plano e fontes em `Plano_Gravidade_Zero.md`.
- Contratos O01 de 20 e 5 minutos com 9 inimigos que só existem lá: Rêmora, Zênite, Esporão, Ouriço, Faroleiro, Guindaste, Colmeia, Aríete e Zelador.
- 33 armas (16 antes), sendo 8 corpo a corpo, 40 peças (20 antes) e 44 powerups (22 antes), no jogo todo.
- 6 habilidades de mísseis, escolhidas no Hangar. O treino usa sempre a padrão.
- Testes com piloto automático e vida sem fim: um contrato curto inteiro na Órbita até a volta para a base, e trechos na Órbita e no Pátio passando pelas armas e pelos powerups novos. Um erro nos mísseis apareceu e foi corrigido.

**Falta**
- Todos os números novos são provisórios e ninguém jogou com eles. O contrato de 20 minutos da Órbita não foi jogado inteiro.
- Conferir os sons: os golpes corpo a corpo usam sons que já existiam.

## Incursão: primeiro teste jogável (28/12)

Branch `teste/gameplay-loops`. Modo novo do Pátio S01, com 5 minutos. Para jogar: CONTRATO, PÁTIO S01, MODO até INCURSÃO, ACEITAR CONTRATO.

**Feito**
- Dois acampamentos de três ondas: SILOS (perigo I, 90 inimigos, +25%) e LAJE LESTE (perigo II, 150 inimigos, +40%). Aparecem no radar e no mapa do pause com perigo e prêmio. Limpar solta uma caixa com carta incomum ou melhor.
- Fora dos acampamentos, a horda vem a 40% do normal e sobe até 60% no fim. Durante a luta num acampamento, ela para.
- Um portal de extração abre ao limpar o primeiro acampamento e não fecha mais. Paga a soma do que foi limpo: 25%, 40% ou 65%.
- Alerta da Sombra: quatro marcas ao lado do radar. Só erros somam. Cheio, o céu escurece e as Sombras atacam até 30 abates ou a destruição da âncora. Resolver dá uma escolha de bônus e zera o medidor.
- Aos 5 minutos chega o Comandante, como no contrato curto. Vencer paga 100%. O portal continua aberto durante a luta.
- Scripts em `Scripts/Horda/Incursao`. Na cena, o objeto `Incursao` fica desligado e só o `RunController` liga, neste modo. Os números ficam no Inspector dele e em `Contrato_S01_Incursao`.

**Testado**
- 28/12, com vida reposta: dois acampamentos, alerta por abates e pela âncora, extração com 65%, abandono e morte.
- 29/12, sem repor vida, duas partidas automáticas:
  - SILOS, LAJE LESTE e Comandante vencido aos 5:30. Pagou 100%. Menor vida: 120 de 200.
  - Depois do ajuste, LAJE LESTE direto no nível 1, com o alerta cheio no meio da luta. Menor vida: 62 de 200. Saiu pelo portal com o Comandante vivo (67% de vida quando decidiu sair) e recebeu 40%. O relógio foi adiantado até 4:56.
- Contrato de 5 minutos e Órbita: abertura e chegada do primeiro chefe, com o relógio adiantado para 2:27. Treino: 10 segundos. Nada da Incursão apareceu. 0 erros no console em tudo.

**Ajustado em 29/12**
- Portal: abre no meio da arena, a uns 108 m de cada acampamento. Antes nascia perto do primeiro. O ponto é o objeto `Lugar do portal`, na cena.
- LAJE LESTE: ainda 150 inimigos, com mais atiradores, blindados e elites, e a próxima onda chega quando restam 10 (antes 4). Tinha machucado menos que o SILOS, que é o PERIGO I.
- Horda leve: começa em 40% e sobe até 60% no fim (antes 40% sempre). Esperar o chefe depois de limpar tudo era seguro demais.
- Âncora de cristal com aura violeta. Fachos e círculos usam os mesmos efeitos dos lugares da arena.

**Provisório**
- Todos os números. Duas partidas mostram se algo quebrou, não se está equilibrado. O robô atira sem parar, não desvia e conta com a mira que trava sozinha.
- A subida da horda para 60% não foi testada até o fim: na segunda partida o relógio pulou esse trecho.
- Abandonar um acampamento (mais de 65 m por 8 s) recomeça da onda 1. O alerta não soma durante o ataque nem na luta final.

**Falta**
- Gente jogando, para ver se há dúvida de verdade diante do portal. O robô limpou tudo em 2:03, então pode sobrar tempo até o chefe.
- Ver se o alerta enche rápido demais: três golpes fortes seguidos somaram 48 de 100, porque erros próximos contam em dobro.

## Decisões
| Data | Decisão | Motivo |
| --- | --- | --- |
| 23/12 | Arena de 20 minutos, chefe final aos 20:00 e sem limite de tempo | Pedido do Rafael |
| 23/12 | Contrato curto de 5 minutos continua no menu | Plano |
| 23/12 | Assets: sites de uso livre, depois Kenney, depois os da Unity Store que já estão no projeto | Pedido do Rafael |
| 23/12 | Editor travado: pode fechar e abrir sem perguntar | Autorizado pelo Rafael |
| 23/12 | Treino e tutorial usam sempre o rifle padrão e não somam bônus de peças; a aparência equipada continua | Treino serve para testar os valores do Rafael |
| 23/12 | A morte no contrato curto cobra 25% da fatura | Custava 7 vezes o pagamento |
| 23/12 | Quem perde a primeira partida ganha um engrama comum de peça | Sem isso o iniciante não conheceria a troca de peças |
| 23/12 | O pátio fica na mesma cena do treino e aparece só nos contratos | Uma cena própria duplicaria toda a ligação do jogador, HUD e contrato |
| 24/12 | Itens e engramas são vendidos por dinheiro, e a calibragem virou aprimoramento pago | Pedido do Rafael; com engramas raros, faltaria item para gastar |
| 24/12 | Cadência acima do limite de 0,06 s por tiro vira dano | Nenhuma melhoria pode ser jogada fora |
| 24/12 | "6 vezes maior" vale para a área total, não para cada lado | Leitura mais provável do pedido; 960 m de lado deixaria a arena vazia |
| 24/12 | Quem fica longe corre atrás em vez de ser removido e recriado perto | Pedido do Rafael: inimigos não podem se teletransportar |
| 24/12 | Míssil de recarga longa, caro e com explosão em área | Pedido do Rafael |
| 24/12 | Os botões CONTRATO CURTO e AMEAÇA saíram do menu e do Hangar | Os dois agora ficam na seleção de contrato, num lugar só |
| 24/12 | No mouse, só o clique troca o lugar mostrado no cartão | Passar por cima trocaria o cartão no caminho até o botão de aceitar |
| 24/12 | Fundo das placas com 80% de opacidade | Com 70%, o texto se perdia em cima do cenário claro |
| 24/12 | O contorno fino vale só para quem se move, e o efeito de filme não passa na interface | Direção de arte combinada com o Antigravity |
| 25/12 | Na Órbita, os objetos escurecem com a distância: começa a 40 m e fica preto a 600 m, sem névoa | Pedido do Rafael, aprovado depois do antes e depois. Com 240 e 450 m a colônia ao fundo sumia |
| 25/12 | Parado e sem atirar, só a câmera gira. O mecha vira quando anda, dá dash, mira, atira, marca mísseis ou golpeia | Pedido do Rafael. O giro constante tinha ficado do teste em primeira pessoa (23/12) |
| 25/12 | Medidor de FPS em Configurações, aba Gráficos, desligado por padrão | Pedido do Rafael |
| 25/12 | Com gravidade, o propulsor só liga segurando o pulo por 0,25 s (provisório, `thrusterHoldTime` no Player). A queda lenta automática saiu | Pedido do Rafael |
| 25/12 | Descida com impacto no mesmo botão de descer da Órbita (CTRL ou X), só no ar e com gravidade. Dano de 30 a 90 e raio de 5 a 9 m, conforme a altura (provisórios, no `SlamAttack`). Sem custo de energia | Pedido do Rafael; o botão estava livre nos mapas com gravidade |
| 25/12 | Velocidade do mecha no chão e no ar de 10 para 20 m/s. O voo da Órbita (24 m/s) e os inimigos não mudaram | Pedido do Rafael |
| 25/12 | A recarga dos mísseis tem mostrador próprio ao lado do DASH, com anel e segundos, e saiu da faixa de baixo. Apertar antes da hora mostra SEM MÍSSEIS | Pedido do Rafael. Antes o aviso dizia SEM ENERGIA mesmo quando o motivo era a recarga |
| 25/12 | Domo de linhas no limite da Órbita (`OrbitLimit`), verde, com malha densa, visível só a menos de 7,6 m do mecha e mais transparente quanto mais longe | Pedido do Rafael, com imagem de referência. O verde aqui é exceção pedida por ele: no resto do jogo continua só da extração |

## Dúvidas de lore para o Rafael
- A fala da primeira Sombra tem prioridade sobre a da morte, então pode esconder a primeira fala de óbito.
- "Sem bandeira" e "berço três", nas falas, não estão confirmados na documentação.

## Problemas encontrados
- **Peças e armas novas invisíveis:** o FBX saía do Blender 100 vezes menor. Exportar com `apply_scale_options='FBX_SCALE_ALL'`.
- **Editor travou às 20:24.** A mola do cockpit (`CockpitView`) disparava com frames longos e jogava a cabine para o infinito. O Console recebeu quase 900 MB de erros antes de travar. Corrigido limitando o passo da mola a 0,04 s. A ligação entre os dois é a hipótese mais provável, não uma certeza.
- **Partida automática acelerada:** usar até 2x. Em 3x, o passo de cada frame fica grande demais e o resultado muda.
- **Lote no contrato errado:** o piloto automático joga o contrato curto se faltar `-longo` na linha de comando.
- **Partidas automáticas lado a lado:** duas de quatro morreram aos 27 s. A mesma semente, sozinha, passou bem. O provável é a janela sem foco perder o teclado. Rodar uma de cada vez.
- **Recompilar pela linha de comando:** a saída do `unity recompile` não mostra o erro de compilação. Conferir no Console.
- **Primeira build com o pátio:** levou uns 13 minutos, por causa dos shaders novos. As seguintes são rápidas.
- **Partida parada nas cartas:** uma partida automática parou na tela de nível aos 10 s, sem erro no registro. Aconteceu 1 vez e a causa não foi provada. O jogador automático também lia as cartas antes de elas aparecerem; isso foi corrigido nele.
- **Mísseis que não explodiam (25/12), dois motivos.** No treino, o objeto com os efeitos da horda (`HordeVfx`) fica desligado: a explosão dava erro no meio e o míssil ficava preso para sempre, com o fogo aceso. Agora o efeito é achado mesmo desligado, e o míssil some mesmo se der erro. Nos contratos, com o alvo a uns 9 m, a curva era aberta demais e o míssil rodava em volta dele por 5 s. Agora a curva fecha perto do alvo, e quem passa raspando explode.
- **Pés dentro do chão (25/12).** Os clipes empurravam a ponta do pé até 46 cm para baixo ao andar. O `PlayerAnimator` mede os pés a cada quadro e sobe o modelo só o que falta. A colisão não mudou. Medido com a perna padrão e as 10 peças.
