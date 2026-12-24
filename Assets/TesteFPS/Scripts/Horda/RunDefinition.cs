using System;
using UnityEngine;

namespace TesteFPS
{
    // A "partitura" de um contrato: o que entra na arena, quando e em que ritmo.
    [CreateAssetMenu(menuName = "TesteFPS/Contrato", fileName = "Contrato")]
    public class RunDefinition : ScriptableObject
    {
        [Serializable]
        public class Line
        {
            public Enemy prefab;
            [Tooltip("Começo e fim (s).")]
            public float start;
            public float end = 300f;
            [Tooltip("Inimigos por minuto no começo e no fim da linha.")]
            public float rateStart = 45f;
            public float rateEnd = 200f;
            [Tooltip("Quantos nascem juntos.")]
            public int group = 3;
            [Tooltip("Máximo vivo deste tipo. 0 = só vale o teto geral.")]
            public int maxAlive;
        }

        [Serializable]
        public class Siege
        {
            public float time;
            public Enemy prefab;
            public int count = 24;
            [Tooltip("Raio do anel que fecha em volta do jogador (m).")]
            public float radius = 34f;
            [Tooltip("0 = anel inteiro. 2 = dois arcos, um de cada lado.")]
            public int sides;
            [Tooltip("Quantos vêm como elite.")]
            public int elites;
        }

        [Serializable]
        public class Boss
        {
            [Tooltip("Quando chega (s). O chefe final ignora este valor: chega quando o relógio zera.")]
            public float time;
            public Enemy prefab;
            [Tooltip("O contrato só termina com este morto, sem limite de tempo.")]
            public bool final;
            [Tooltip("Solta uma caixa com um upgrade grátis.")]
            public bool dropsCrate;
            [Tooltip("Vida na luta. 0 = a do prefab.")]
            public float health;
            [Tooltip("Caixa de chefe: duas escolhas, raras ou melhores.")]
            public bool bigCrate;
            [Tooltip("Ao cair, abre mais um espaço de módulo.")]
            public bool opensModuleSlot;
            [Tooltip("É a Sombra: o engrama dela é raro ou lendário.")]
            public bool shadow;
            [Tooltip("Pago por este alvo quando o piloto morre no contrato. Quem extrai já recebe o pagamento normal.")]
            public int bounty;
        }

        [Serializable]
        public class Relief
        {
            [Tooltip("Trecho com pouca gente chegando (s).")]
            public float time;
            public float duration = 20f;
        }

        [Header("Contrato")]
        [Tooltip("Pagamento de quem cumpre até o fim (NFS-0).")]
        public int payment = 5000;
        [Tooltip("Quanto da fatura da morte é cobrado. 1 = inteira.")]
        [Range(0f, 1f)] public float deathScale = 1f;
        public string title = "CONTRATO S01 / PÁTIO";
        [Tooltip("Duração (s).")]
        public float duration = 300f;
        [Tooltip("Quando as hordas param de chegar (s): sobra um tempo para recolher as almas antes do chefe final.")]
        public float spawnEnd = 280f;

        [Tooltip("Música da luta final. Vazio = a mesma dos outros chefes.")]
        public AudioClip finalBossMusic;

        [Header("Hordas")]
        public Line[] lines;
        public Siege[] sieges;
        public Boss[] bosses;

        [Serializable]
        public class Extraction
        {
            public float time;
            [Tooltip("Parte do pagamento do contrato.")]
            [Range(0f, 1f)] public float pay = 0.25f;
        }

        [Header("Arena")]
        [Tooltip("Contêineres espalhados. 0 = nenhum.")]
        public int containers;
        [Tooltip("Quando cada lugar aparece (s).")]
        public float[] depositTimes = { };
        public float[] magnetTimes = { };
        public float[] terminalTimes = { };
        [Tooltip("Janelas para sair antes do fim.")]
        public Extraction[] extractions = { };
        [Tooltip("A Sombra observa de longe (s). 0 = não acontece.")]
        public float silhouetteTime;
        [Tooltip("O céu escurece (s). 0 = não acontece.")]
        public float darkenTime;

        [Header("Quantidade")]
        [Tooltip("Teto de inimigos vivos.")]
        public int maxAlive = 120;
        [Tooltip("Abaixo disto entra um grupo extra, para a tela nunca ficar vazia. Começo e fim da partida.")]
        public AnimationCurve minAliveByMinute = AnimationCurve.Linear(0f, 10f, 5f, 45f);
        [Tooltip("Mínimo enquanto há um chefe na arena. 0 = o mesmo de sempre.")]
        public int minAliveWithBoss;
        [Tooltip("Quem acompanha o chefe final, e quantos. Não soltam almas.")]
        public Enemy finalBossEscort;
        public int finalBossDrones = 30;
        [Tooltip("Uma elite a cada tanto (s). 0 = sem elites.")]
        public float eliteEvery;
        public float eliteStart = 120f;
        [Tooltip("Trechos de alívio.")]
        public Relief[] reliefs = { };
        [Tooltip("Depois de um chefe cair, metade da taxa por este tempo (s).")]
        public float restAfterBoss = 20f;
        [Tooltip("Máximo de inimigos carregando um tiro ao mesmo tempo.")]
        public int maxWarnings = 3;
        [Tooltip("Multiplicador da vida dos inimigos. Eixo X em minutos.")]
        public AnimationCurve healthByMinute = AnimationCurve.Linear(0f, 1f, 5f, 1.6f);
        [Tooltip("Vida que volta a cada nível. 0 = nada.")]
        public float healOnLevel;
        [Tooltip("Custo do nível = isto x nível atual.")]
        public int costPerLevel = 8;
        [Tooltip("Custo somado a cada nível acima do 12 e do 20: a build não se completa cedo demais.")]
        public int extraAbove12 = 4;
        public int extraAbove20 = 8;

        [Serializable]
        public class RarityStage
        {
            [Tooltip("A partir de quando vale (s).")]
            public float time;
            [Tooltip("Pesos de comum, incomum, raro e lendário.")]
            public float[] weights = { 70f, 24f, 5.5f, 0.5f };
        }

        [Tooltip("Chance das raridades das cartas em cada ato.")]
        public RarityStage[] rarities = { new RarityStage() };

        public int CostOf(int level) => costPerLevel * level + extraAbove12 * Mathf.Max(0, level - 12) + extraAbove20 * Mathf.Max(0, level - 20);

        public float[] RarityAt(float time)
        {
            float[] weights = rarities[0].weights;
            foreach (RarityStage stage in rarities) if (time >= stage.time) weights = stage.weights;
            return weights;
        }

        public float TimeOf(Boss boss) => boss.final ? duration : boss.time;

        [Header("Onde nascem (m do jogador)")]
        public float spawnNear = 32f;
        public float spawnFar = 50f;
        [Tooltip("Comum mais longe que isto e fora da tela sai da partida, e outro entra no lugar.")]
        public float leaveDistance = 120f;
    }
}
