# Balanceamento do contrato curto (5 minutos)

**Veredito da rodada 2: aprovado, com um ajuste pequeno** (`healOnLevel` de 20 para 15).

- As quatro mudanças da rodada 1 ficam. O começo e os chefes chegaram aonde deviam, ou bem perto.
- O Médio venceu 7 de 9, uma partida acima da meta. Por isso o ajuste.
- **Falta investigar um problema que não é de valor:** às vezes o chefe parece ficar preso e a luta se arrasta por minutos (seção 2).

*Mediana* é o valor do meio quando se põe tudo em ordem. Ela engana menos que a média quando há um resultado muito fora do normal.

# Rodada 2

27 partidas completas, com 3 perfis, 3 builds e 3 sementes, na build do commit `6dc7e65`. Nenhum erro registrado.

**Cuidado ao comparar:** entre as rodadas mudaram duas coisas ao mesmo tempo, os meus valores e as armas da etapa 2 (módulos, raridades, protocolos). Não dá para saber quanto da melhora veio de cada uma.

## 1. Alvo, medido e ajuste

| Medida | Alvo | Rodada 1 | Rodada 2 | Ajuste |
| --- | --- | --- | --- | --- |
| Vitórias do Iniciante | 0 a 20% | 0 de 9 | 0 de 9 | nenhum |
| Vitórias do Médio | 40 a 70% | 3 de 9 (33%) | **7 de 9 (78%)** | `healOnLevel` 20 → 15 |
| Vitórias do Bom | 85 a 100% | 9 de 9 | 9 de 9 | nenhum |
| Morte do Iniciante (mediana) | 105 a 195 s | 72 s | 135 s (89 a 189) | nenhum |
| Vida do Iniciante aos 60 s | 100 ou mais | 53 | 148 | nenhum |
| Primeiro nível até 20 s | todas | 26 de 27 | 26 de 27; a pior levou 23 s | nenhum |
| Nível no fim, em partida vencida | 10 a 18 | 13 a 20 | 14 a 17 | nenhum |
| Abates por minuto (Iniciante, Médio, Bom) | 100 a 200 | 100, 145, 194 | 137, 174, 179 | nenhum |
| Queda da VANGUARDA, Bom | 15 a 30 s | 89 s | 36 s (29 a 67) | nenhum por agora |
| Queda da VANGUARDA, Médio | 15 a 30 s | 5 de 7 não derrubaram | 41,5 s (32 a 122); 1 de 9 não derrubou | nenhum por agora |
| Queda do COMANDANTE, Bom | 45 a 90 s | 140 s | 65 s (51 a 358) | nenhum |
| Queda do COMANDANTE, Médio | 45 a 90 s | 175 s | 72 s (47 a 113) | nenhum |
| Uma arma no dano total | até 50% | até 82% | até 38% no Médio e no Bom; 3 de 9 Iniciantes passaram, o pior com 70% de míssil | nenhum |

- As metas de vitória, de morte do Iniciante, de vida aos 60 s e do COMANDANTE são minhas, definidas depois da rodada 1 e antes da 2. A VANGUARDA e o limite por arma vêm do plano.
- **VANGUARDA:** passou um pouco da meta. Não mexo na vida dela agora, para mudar uma coisa por vez, e porque o tempo do piloto é exagerado: ele não foca o chefe.
- Pela meta do plano para 20 minutos (Médio 20 a 40%, Bom 60 a 80%), o contrato curto estaria fácil. Mantenho a régua mais leve porque ele é a porta de entrada.

## 2. O chefe que não cai

Na partida `p2b2s1` (Bom), o COMANDANTE levou **358 s**. Não foi falta de força:

- Ele perdeu 82% da vida nos primeiros 50 s. Era o ritmo de uma luta de cerca de 1 minuto.
- De 6:00 a 7:10 a vida dele ficou parada em 16%.
- Nesse tempo o piloto matou quase 3 drones por segundo e ficou com a vida cheia. Ou seja, **o chefe também não acertava o jogador**.

Aconteceu parecido em `p1b0s3` (Médio): a VANGUARDA ficou com 100% da vida por cerca de 70 s e depois caiu em uns 50 s. É o caso de 122 s. Na rodada 1, `p2b2s3` e `p2b1s3` também tiveram trechos longos assim.

**Causa provável:** o chefe fica preso atrás de um prédio. No código, ele anda em linha reta até o jogador (`BossEnemy.UpdateRest`). Quando bate numa parede, `TrainingDummy.Walk` só troca o lado do passo lateral, e a caminhada dele não usa esse lado. Além disso, `WaveDirector.Recycle` traz de volta os inimigos comuns distantes, mas pula os chefes. O piloto também não contorna paredes, o que piora.

**Não está provado:** o registro não guarda a posição do chefe. Para confirmar, o piloto precisa gravar a distância até ele e se há parede no meio.

**Baixar a vida do chefe não resolve isso.** É um conserto de código, para quem implementa e o `qa`.

## 3. Mudança para aplicar

| Arquivo | Campo | De | Para |
| --- | --- | --- | --- |
| `Assets/TesteFPS/Horda/Contrato_S01_5min.asset` | `healOnLevel` | 20 | **15** |

- **Por que este campo:** era o ajuste já combinado na rodada 1 para o Médio acima de 70%. Não toca em arma, movimento nem câmera.
- **Por que 15, e não os 12 que eu tinha escrito:** o excesso é de uma partida só, e 12 tiraria mais do Iniciante.
- **Efeito esperado (conta de papel):** o Iniciante sobe uns 8 níveis e perde 40 de cura no total, perto de 14 s de vida. A mediana iria de 135 para cerca de 120 s, ainda dentro da meta. O Médio perde até 75 de cura na partida e deve ficar entre 5 e 7 vitórias em 9.
- **Folga:** com 9 partidas, uma vitória muda 11 pontos. 7 de 9 ainda pode ser sorte. Se não der para repetir o lote, 20 também é jogável.

**Próximos passos, só se precisar, um por vez:**
1. Médio ainda acima de 70%: `healOnLevel` de 15 para **12**.
2. Iniciante abaixo de 105 s: voltar `healOnLevel` para **20**.
3. VANGUARDA acima de 40 s no Bom, já sem chefe preso: `bosses[0].health` de 0 (usa 1170 do prefab) para **900**.

## 4. Observações

- **Nenhuma evolução em 27 partidas.** Ela pede arma no nível 5, o sistema par e uma caixa, e o contrato curto só tem a caixa da VANGUARDA. É normal aqui, mas este lote não testa evoluções.
- Este lote aprova o contrato curto. **Não aprova o de 20 minutos**, que tem análise própria.
- Os limites do piloto (seção 4 da rodada 1) continuam valendo. FPS e TPS ainda não podem ser comparados.

---

# Rodada 1 (histórico)

**Veredito na época: não aprovado.** As quatro mudanças da seção 5 já foram aplicadas.

- **Começo:** duro demais para o Iniciante. Ele morre com 72 s na mediana e nunca vê o miniboss.
- **Miniboss e chefe:** lentos. O motivo principal não é a vida deles, é a quantidade de drones em volta.
- **Habilidade:** a distância entre os perfis é grande demais. O Bom venceu 9 de 9, o Iniciante 0 de 9.

*Mediana* é o valor do meio quando se põe tudo em ordem. Ela engana menos que a média quando há um resultado muito fora do normal.

## 1. De onde vêm os números

- 27 partidas do piloto automático, com 3 perfis, 3 builds e 3 sementes, na versão do commit `c93bd7a`.
- O código atual já tem a etapa 2 (módulos, raridades, evoluções). **Estes resultados não aprovam a etapa 2.**
- As metas do plano (seção 11) são do contrato de 20 minutos. O curto é a porta de entrada, então proponho metas próprias. Defini essas metas **depois** de ver os dados. Por isso mostro as duas.

| Vitórias | Meta do plano (20 min) | Meta proposta para o curto | Medido |
| --- | --- | --- | --- |
| Iniciante | até 5% | 0 a 20% | 0 de 9 |
| Médio | 20 a 40% | 40 a 70% | 3 de 9 (33%) |
| Bom | 60 a 80% | 85 a 100% | 9 de 9 (100%) |

Pela meta do plano, o Médio estaria certo e o jogo estaria **fácil** para o Bom. "Difícil demais" vale para o começo e para os perfis mais fracos, não para todo mundo.

## 2. Meta, medido e referência

| Medida | Meta | Iniciante | Médio | Bom | Referência | Veredito |
| --- | --- | --- | --- | --- | --- | --- |
| Primeiro nível (mediana; pior) | até 20 s | 13 s; 22 s | 10 s; 14 s | 9 s; 17 s | VS: 5 de experiência [1]. Nosso: 8 | Bom. Passou em 26 de 27 |
| Duração da partida (mediana) | Iniciante: 105 a 195 s | **72 s** (59 a 122) | 202 s | 440 s | VS: 93,5% já passaram de 10 min alguma vez [2] | **Iniciante morre cedo** |
| Vida aos 60 s | Iniciante: 100 ou mais | **53** | 190 | 200 | não encontrei | **Ruim só no Iniciante** |
| Dano levado por segundo | sem meta | 3,0 | 2,0 | 1,3 | não encontrei | Explica as mortes |
| Abates por minuto | 100 a 200 | 100 | 145 | 194 | Megabonk: 400 a 500 em partida longa [3] | Bom para 5 min |
| Nível no fim | 10 a 18 em partida completa | 5 | 10 | 16 | meta da etapa 1 | Bom em quem termina |
| Queda da VANGUARDA | 15 a 30 s | nunca chegou | 15 e 56 s; **5 de 7 não derrubaram** | **89 s** (44 a 140); 1 de 9 não derrubou antes do chefe | Megabonk: miniboss em 25 s [4] | **Lento** |
| Queda do COMANDANTE | 45 a 90 s | nunca chegou | 21, 175 e 305 s | **140 s** (93 a 236) | Megabonk: chefe em menos de 30 s [4] | **Lento** |
| Menos de 10 vivos depois de 1:00 | menos de 5% | 0 | 0 | 0 | VS: mínimo de 15 a 50 nos minutos 0 a 2 [5] | Bom |
| Maior parte do dano numa arma só | até 50% | míssil até 82% | torreta até 66% | míssil até 73% | meta do plano | Medir de novo na etapa 2 |

A meta de 45 a 90 s do COMANDANTE também é proposta minha. O plano pede 25 a 45 s quando ele é chefe do meio e 60 a 180 s para a luta final de 20 minutos. Pela régua mais larga, 140 s passaria. Num contrato de 5 minutos, é quase metade do tempo em cima de um inimigo só.

### Tamanho do golpe

| | Dano | Vida do jogador | Parte da vida |
| --- | --- | --- | --- |
| Nosso drone | 5 | 200 | 2,5% |
| Nosso pesado | 12 | 200 | 6% |
| VS, morcego comum | 5 | 100 | 5% [6] |
| VS, zumbi | 10 | 100 | 10% [7] |
| VS, frango do chão | cura 30 | 100 | 30% [8] |

Cada golpe nosso já é leve. Baixar o dano do drone seria o remédio errado: o que falta é um jeito de **recuperar** vida.

### Fontes

**Contagem oficial do Steam.** Mostra quantos jogadores conseguiram *alguma vez*, depois de quantas tentativas quiserem. **Não é** chance de vitória por partida.
- [2] [Vampire Survivors](https://steamcommunity.com/stats/1794680/achievements): 1 min 97,8%, 10 min 93,5%, 20 min 83,9%.
- [4] [Megabonk](https://steamcommunity.com/stats/3405340/achievements): miniboss em 25 s 94,1%, chefe em menos de 30 s 80,2%, Forest Tier 1 92,0%.
- [20 Minutes Till Dawn](https://steamcommunity.com/stats/1966900/achievements): sobreviver aos 20 min 73,2%.
- [Brotato](https://steamcommunity.com/stats/1942280/achievements): vencer no Danger 0 72,8%.
- [Soulstone Survivors](https://steamcommunity.com/stats/2066020/achievements): derrotar 1 Lord of the Void numa partida 93,4%.

**Números de fãs (wikis e guias):**
- VS: [1] [custo do nível](https://vampire.survivors.wiki/w/Level_up), [5] [Mad Forest](https://vampire.survivors.wiki/w/Mad_Forest), [6] [morcego](https://vampire.survivors.wiki/w/Pipeestrello), [7] [zumbi](https://vampire.survivors.wiki/w/Zombie), [8] [frango](https://vampire.survivors.wiki/w/Floor_Chicken), [vida base 100](https://vampire.survivors.wiki/w/Max_Health).
- [3] Megabonk: [guia de desafios](https://megabonk-org.pages.dev/guides/challenges). O número veio do resumo da busca; ao abrir a página não achei a frase. Confiança baixa.
- Brotato: [ondas](https://brotato.wiki.spellsandguns.com/Waves) de 20 a 60 s e 90 s na última, com chefe.
- 20 Minutes Till Dawn: [Temple](https://20minutestilldawn.wiki.gg/wiki/Temple), chefe com 10.000 de vida aos 5:00.

**Não encontrei:** tempo real até o primeiro nível, taxa de vitória por partida e tempo médio de luta contra chefe em nenhum dos cinco jogos. Essas metas são nossas.

## 3. O que está errado e por quê

**1. O Iniciante perde vida e nunca recupera.** A vida só volta depois de 5 s sem levar golpe. Levando 3 de dano por segundo em golpes de 5, ele apanha em média a cada 1,7 s, então a regeneração quase nunca começa. O Bom foge, regenera e fica com 200. A regra ajuda quem menos precisa.

**2. O começo repõe drones rápido demais.** A linha de drones manda cerca de 55 no primeiro minuto, mas o Iniciante mata 92. O resto vem do "mínimo de vivos", que repõe na hora o que ele mata.

**3. Os drones protegem os chefes sem querer.** Contra o COMANDANTE, o Bom mata cerca de 4 drones por segundo. Cada um tem 32 de vida, então uns 125 de dano por segundo vão para drones e só uns 24 para o chefe. Com a VANGUARDA acontece o mesmo. Em duas partidas (`p1b2s3` e `p2b1s3`) ela ainda estava viva quando o COMANDANTE chegou.

**Por que não baixar a vida dos chefes:** a build mais forte (`p1b0s2`) derrubou a VANGUARDA em 15 s e o COMANDANTE em 21 s. Com menos vida, eles sumiriam para quem acertou a build.

## 4. Onde o piloto pode enganar

| O que ele faz | Efeito na medida |
| --- | --- |
| Mira no mais próximo. O chefe conta como se estivesse a 40% da distância, mas o piloto foge dele | **Exagera** o tempo dos chefes. Uma pessoa foca o chefe |
| Decide só a cada 0,6 s (Iniciante). O drone anda 4,5 m nesse tempo e encosta a 2,6 m | **Exagera** o dano no começo |
| Não desvia de balas nem do leque. Pula por relógio, a cada 6 s, e não por causa da onda | **Exagera** o dano dos chefes |
| Anda em linha reta, sem contornar paredes | Pode ficar preso e apanhar mais |
| Nunca usa a mira manual | Tira dano, principalmente nos chefes |
| Enxerga tudo em volta e sabe onde está cada alma | **Facilita**, principalmente para o Bom em FPS |
| Partidas em velocidade 2x | O plano pede conferir com a mesma semente em 1x. Não achei essa conferência |
| FPS e TPS mudam junto com build e semente | **Não dá para comparar FPS com TPS** neste lote |

São 9 partidas por perfil: uma partida a mais ou a menos muda 11 pontos. Os problemas 1 e 3 são grandes demais para ser só sorte, mas os tempos exatos têm folga.

## 5. Mudanças da rodada 1 (já aplicadas)

Tudo no contrato curto. Nenhum prefab muda, então o contrato de 20 minutos não é afetado.

| # | Arquivo | Campo | De | Para | Motivo |
| --- | --- | --- | --- | --- | --- |
| 1 | `Assets/TesteFPS/Scripts/Horda/RunDefinition.cs` e `Contrato_S01_5min.asset` | `healOnLevel` (**campo novo**, `float`, padrão 0) | não existe | **20** | Cada nível cura 10% da vida. O Iniciante sobe uns 3 níveis no primeiro minuto: 60 de vida. Quem está cheio não ganha nada |
| 2 | `Assets/TesteFPS/Horda/Contrato_S01_5min.asset` | `minAliveByMinute` | reta: 10 no minuto 0, 45 no minuto 5 | minuto 0 = **10**, 1 = **12**, 2 = **20**, 3 = **30**, 5 = **45**, com linhas retas entre os pontos | Alivia os dois primeiros minutos e mantém o fim igual |
| 3 | o mesmo asset | `minAliveWithBoss` | 0 (sem limite próprio) | **14** | Menos drones na frente da VANGUARDA. A linha normal continua mandando perto de 1 por segundo |
| 4 | o mesmo asset | `finalBossDrones` | 30 | **12** | O dano volta para o COMANDANTE. Ainda sobra alvo para builds de área |

**Código da mudança 1**, em `RunProgress.AddNeferium`, logo depois de `Level++`:

```csharp
PlayerHealth.Instance.Heal(RunController.Instance.Definition.healOnLevel);
```

**Cuidados ao aplicar**
- O asset ainda guarda `minAliveStart` e `minAliveEnd`, mas o código atual não lê mais esses campos. Mudar os antigos não faz nada.
- `minAliveByMinute` e `minAliveWithBoss` ainda não aparecem no arquivo: hoje valem o padrão do código. Precisam ser gravados no asset, não no padrão, que vale para todos os contratos.

**O que não muda:** custo do nível, dano e vida dos inimigos, vida dos chefes, cercos, cartas, regeneração base e tudo o que o Rafael afinou à mão.

### O que espero na rodada 2

São contas de papel, não medidas.

| Medida | Agora | Esperado |
| --- | --- | --- |
| Morte do Iniciante | 72 s | 110 a 160 s |
| Vitórias do Médio | 3 de 9 | 4 a 6 de 9 |
| VANGUARDA, perfil Bom | 89 s | 30 a 50 s |
| COMANDANTE, perfil Bom | 140 s | 50 a 90 s |

### Se a rodada 2 não chegar lá

Mexer em um item por vez, nesta ordem:
1. VANGUARDA ainda acima de 40 s: `bosses[0].health` de 0 (usa 1170 do prefab) para **900**.
2. Iniciante ainda abaixo de 105 s: `sieges[0].count` de 24 para **16**.
3. Médio acima de 70%: `healOnLevel` de 20 para **12**.
4. COMANDANTE abaixo de 45 s: `finalBossDrones` de 12 para **18**.

**Antes de repetir:** usar o código atual, jogar cada semente em FPS **e** em TPS, conferir uma semente em 1x e fazer o piloto mirar no chefe pelo menos metade do tempo.

## 6. O que só o Rafael pode julgar

1. A cura ao subir de nível é percebida e dá alívio, ou passa em branco?
2. O primeiro minuto ficou gostoso ou vazio? O VS usa mais inimigos nessa hora.
3. Em FPS, dá para saber de onde veio o golpe? O piloto enxerga atrás de si; uma pessoa não.
4. Os avisos da investida, da chuva e da onda dão tempo de reagir?
5. Com 12 drones, a luta contra o COMANDANTE parece um duelo ou perdeu a cara de horda?
6. O chefe aceita só 2 marcas de míssil por salva (`maxLocksPerEnemy`). Isso frustra? É valor de arma, então não mexi.
7. Depois de morrer, dá vontade de apertar `NOVO CONTRATO`?
