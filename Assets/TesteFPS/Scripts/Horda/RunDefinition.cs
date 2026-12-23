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
        }

        [Header("Contrato")]
        public string title = "CONTRATO S01 / COURTYARD";
        [Tooltip("Duração (s).")]
        public float duration = 300f;
        [Tooltip("Quando as hordas param de chegar (s): sobra um tempo para recolher as almas antes do chefe final.")]
        public float spawnEnd = 280f;

        [Header("Hordas")]
        public Line[] lines;
        public Siege[] sieges;
        public Boss[] bosses;

        [Header("Quantidade")]
        [Tooltip("Teto de inimigos vivos.")]
        public int maxAlive = 120;
        [Tooltip("Abaixo disto entra um grupo extra, para a tela nunca ficar vazia. Começo e fim da partida.")]
        public int minAliveStart = 10;
        public int minAliveEnd = 45;
        [Tooltip("Drones que acompanham o chefe final. Não soltam almas.")]
        public int finalBossDrones = 30;
        [Tooltip("Multiplicador da vida dos inimigos. Eixo X em minutos.")]
        public AnimationCurve healthByMinute = AnimationCurve.Linear(0f, 1f, 5f, 1.6f);
        [Tooltip("Custo do nível = isto x nível atual.")]
        public int costPerLevel = 6;

        public float TimeOf(Boss boss) => boss.final ? duration : boss.time;

        [Header("Onde nascem (m do jogador)")]
        public float spawnNear = 32f;
        public float spawnFar = 50f;
        [Tooltip("Quem fica mais longe que isto volta para perto.")]
        public float recycleDistance = 80f;
    }
}
