# Andamento do vertical slice

Branch `teste/FPS`. Leia este arquivo primeiro para continuar de onde parou.
Plano completo: `Plano_Vertical_Slice.md`. Etapa atual: `Etapa_1_loop_minimo.md`.

## Onde estamos: etapa 1

**Feito**
- Partida de 5 minutos: hordas, almas, níveis, cartas, torreta, Vanguarda, Comandante, vitória e fatura.
- Correções da seção 3 da etapa 1 (dono único do tempo, grade de vizinhos, pool, contato, limites de aviso e som).
- Raridade nas cartas: estrutura pronta, tudo sai comum. Sorteio só no `UpgradeRoller`.
- Chefe final chega quando o relógio zera, sem limite de tempo.
- 34 ícones do game-icons.net (CC BY 3.0). Créditos na tela do menu.
- Modelos da horda, 12 peças do mecha e 5 armas (peças ainda não ligadas ao corpo).
- 37 sons, 4 músicas novas e 22 efeitos visuais ligados no jogo.
- Treino, tutorial, cartas e pause testados. Build em 1080p: 300 inimigos a 236 qps (TPS) e 207 (FPS); 500 a 146 e 124.
- QA: achados graves e médios corrigidos.
- Game designer, rodada 1 (27 partidas): não aprovado. As 4 mudanças pedidas foram aplicadas (`Balanceamento.md`).

**Falta**
- Rodada 2 de 27 partidas e aprovação do game designer.
- Mixagem dos sons novos. Ninguém ouviu os sons ainda.
- Testar só com controle e três partidas seguidas.
- Revisões: `ui-designer`, `art-director`, `narrative-writer`. Depois, build.

## Etapa 2, adiantada

**Feito:** 6 módulos, evoluções, 12 protocolos, raridades, 7 inimigos novos, chefes Bateria, Bastião, Eco e Sombra, contrato de 20 minutos (`Contrato_S01_20min.asset`). O de 5 minutos é o `CONTRATO CURTO` do menu.

**Falta:** confirmar a evolução pela caixa, botão de banir carta, nível 3 do Coletor, pontos de interesse, contêineres e powerups, evento da silhueta, extração antecipada, partidas automáticas de 20 minutos.

## Decisões
| Data | Decisão | Motivo |
| --- | --- | --- |
| 23/12 | Arena de 20 minutos, chefe final aos 20:00 e sem limite de tempo | Pedido do Rafael |
| 23/12 | Contrato curto de 5 minutos continua para testes | Plano |
| 23/12 | Assets: sites de uso livre, depois Kenney, depois os da Unity Store que já estão no projeto | Pedido do Rafael |
| 23/12 | Editor travado: pode fechar e abrir sem perguntar | Autorizado pelo Rafael |

## Problemas encontrados
- **Editor travou às 20:24.** A mola do cockpit (`CockpitView`) disparava com frames longos e jogava a cabine para o infinito. O Console recebeu quase 900 MB de erros antes de travar. Corrigido limitando o passo da mola a 0,04 s. A ligação entre os dois é a hipótese mais provável, não uma certeza.
- **Partida automática acelerada:** usar até 2x. Em 3x, o passo de cada frame fica grande demais e o resultado muda.
