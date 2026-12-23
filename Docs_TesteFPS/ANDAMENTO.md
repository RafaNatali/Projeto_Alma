# Andamento do vertical slice

Branch `teste/FPS`. Leia este arquivo primeiro para continuar de onde parou.
Plano completo: `Plano_Vertical_Slice.md`. Etapa atual: `Etapa_1_loop_minimo.md`.

## Onde estamos: etapa 1

**Feito**
- Partida de 5 minutos: hordas, almas, níveis, cartas, torreta, Vanguarda, Comandante, vitória e fatura.
- Correções da seção 3 da etapa 1 (dono único do tempo, grade de vizinhos, pool, contato, limites de aviso e som).
- Raridade nas cartas: estrutura pronta, tudo sai comum. Sorteio só no `UpgradeRoller`.
- Chefe final chega quando o relógio zera, sem limite de tempo.
- 34 ícones do game-icons.net (CC BY 3.0). **Falta mostrar o crédito dentro do jogo.**

**Falta**
- Integrar modelos, sons e músicas dos agentes.
- Testar: treino e tutorial iguais, pause com cartas abertas, só controle, três partidas seguidas.
- Medir a build em 1080p com 300 e 500 inimigos, FPS e TPS.
- Revisões: `qa`, `game-designer`, `ui-designer`, `art-director`, `narrative-writer`. Depois, build.

**Próximo passo:** partidas automáticas nos dois modos de câmera e commit.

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
