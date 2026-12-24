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
- 6 módulos, evoluções, 12 protocolos, raridades, banir carta, 12 powerups, contêineres, jazida, coletor, terminal de risco, extração antecipada, silhueta, céu escuro aos 15 minutos, chefes Vanguarda, Comandante, Bateria, Bastião, Eco e Sombra.
- Rodada 3 do game designer aplicada (o contrato estava difícil demais).

**Falta**
- 18 partidas automáticas com os valores novos, sem e com peças, e a aprovação.
- Ninguém, nem o piloto automático, terminou os 20 minutos ainda. Os chefes depois de 8:30 só foram testados isolados.

## Etapa 3: base, engramas, dívida e peças

**Feito**
- Engrama cai, vai para a mochila, é extraído, decodificado na Oficina, equipado no Hangar, aparece no mecha e no cockpit, muda a partida e continua salvo ao reabrir. Arquivo estragado cai na cópia.
- 12 peças, 5 armas, 40 vagas no cofre, favorito, desmontar, calibrar, dívida, histórico, falas da tripulação, apagar progresso.
- QA: 1 grave, 7 médios e 6 leves. Todos corrigidos; os 8 principais têm teste automático.
- Interface aprovada na revisão.

**Falta**
- Conferir no controle, só com o direcional, todos os botões do Hangar.

## Etapas 4 e 5, adiantadas
- Pátio S01 em produção (modelos e layout).
- Quatro dicas do primeiro contrato e três opções: tamanho dos números, efeitos reduzidos, avisos em magenta. Escritas; as opções ainda não foram testadas.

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

## Dúvidas de lore para o Rafael
- A fala da primeira Sombra tem prioridade sobre a da morte, então pode esconder a primeira fala de óbito.
- "Sem bandeira" e "berço três", nas falas, não estão confirmados na documentação.

## Problemas encontrados
- **Editor travou às 20:24.** A mola do cockpit (`CockpitView`) disparava com frames longos e jogava a cabine para o infinito. O Console recebeu quase 900 MB de erros antes de travar. Corrigido limitando o passo da mola a 0,04 s. A ligação entre os dois é a hipótese mais provável, não uma certeza.
- **Partida automática acelerada:** usar até 2x. Em 3x, o passo de cada frame fica grande demais e o resultado muda.
- **Lote no contrato errado:** o piloto automático joga o contrato curto se faltar `-longo` na linha de comando.
- **Recompilar pela linha de comando:** a saída do `unity recompile` não mostra o erro de compilação. Conferir no Console.

## Onde parou (23/12, limite de uso atingido)
- **Pátio S01:** artista interrompido no meio. Há texturas em `Assets/TesteFPS/Texturas/Patio` e fontes em `Docs_TesteFPS/Fontes3D/patio`, fora do commit por estarem incompletas. Ainda não há nenhum modelo em `Modelos/Patio`.
- **Partidas de 20 minutos:** 18 na fila, rodando sozinhas. Resultados em `C:/Users/rafan/AppData/Local/Temp/claude/s/974945628514/scratchpad/longo3` (sem peças) e `longo3p` (com peças raras). Falta entregar ao game designer.
- **Som:** 6 gravações do jogo em `C:/Users/rafan/AppData/Local/Temp/claude/s/974945628514/scratchpad/f15`, sem estouro (pico máximo de -1,2 dB). Falta analisar o equilíbrio entre os sons.
- **Depois:** montar o pátio na cena, polimento de arte, três partidas seguidas, partida só no controle, build final sem `_AutoTeste`.
