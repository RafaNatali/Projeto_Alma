using System;
using System.Collections;
using UnityEngine;

namespace TesteFPS
{
    // Um acampamento da Incursão. Entrar no círculo começa as ondas; matar todos limpa o lugar.
    // Quem começa e vai embora perde o avanço. Pode mover o objeto na cena: o círculo é o "radius".
    public class Camp : MonoBehaviour
    {
        [Serializable]
        public class Group
        {
            public Enemy prefab;
            public int count = 20;
        }

        [Serializable]
        public class Wave
        {
            public Group[] groups;
            [Tooltip("Quantos do último grupo vêm como elite.")]
            public int elites;
        }

        private enum State { Livre, EmCombate, Limpo }

        public event Action<Camp> OnStarted, OnCleared, OnAbandoned;

        [SerializeField] private string title = "ACAMPAMENTO";
        [Tooltip("Só para mostrar ao jogador: 1 = PERIGO I, 2 = PERIGO II.")]
        [SerializeField, Range(1, 3)] private int danger = 1;
        [Tooltip("Parte do pagamento que ele soma ao portal.")]
        [SerializeField, Range(0f, 1f)] private float pay = 0.25f;

        [Header("Área (m)")]
        [Tooltip("Entrar neste círculo começa a luta.")]
        [SerializeField] private float radius = 28f;
        [Tooltip("Mais longe que isto conta como ir embora.")]
        [SerializeField] private float leaveDistance = 65f;
        [Tooltip("Tempo para voltar antes de o acampamento ser abandonado (s).")]
        [SerializeField] private float returnTime = 8f;

        [Header("Ondas")]
        [SerializeField] private Wave[] waves;
        [Tooltip("A próxima onda chega quando sobrarem só estes.")]
        [SerializeField] private int nextWaveAt = 4;
        [Tooltip("Distância do centro em que os inimigos caem (m): mínima e máxima.")]
        [SerializeField] private Vector2 dropDistance = new Vector2(12f, 34f);
        [Tooltip("Inimigos que caem juntos, e o tempo até os próximos (s).")]
        [SerializeField] private int dropGroup = 5;
        [SerializeField] private float dropInterval = 0.25f;

        [Header("Sinais no cenário")]
        [Tooltip("Círculo no chão (escala = radius) e facho de luz.")]
        [SerializeField] private ParticleSystem[] signs;
        [SerializeField] private Color waitingColor = new Color(1f, 0.706f, 0.361f, 0.6f);
        [SerializeField] private Color fightColor = new Color(1f, 0.38f, 0.2f, 0.9f);

        public string Title => title;
        public float Pay => pay;
        public string DangerText => "PERIGO " + new string('I', danger);
        public string PrizeText => "CAIXA +" + Mathf.RoundToInt(pay * 100f) + "%";
        public bool IsCleared => state == State.Limpo;
        public bool IsFighting => state == State.EmCombate;
        public int WaveNumber => wave + 1;
        public int WaveCount => waves.Length;
        public int EnemiesLeft => waiting + Enemy.CountSquad(this); // os que ainda vão cair e os vivos
        public float ReturnLeft => outside ? returnLeft : 0f;       // maior que zero = o jogador saiu

        private State state;
        private int wave, waiting;
        private bool outside;
        private float returnLeft;

        private void Start() => Paint(waitingColor);

        private void Update()
        {
            if (state == State.Limpo || RunController.Instance.Current != RunController.State.EmCombate || PlayerHealth.IsDead) return;
            Vector3 toPlayer = Player.Instance.transform.position - transform.position;
            float distance = new Vector2(toPlayer.x, toPlayer.z).magnitude;
            if (state == State.Livre)
            {
                if (distance < radius) Begin();
                return;
            }

            outside = distance > leaveDistance;
            returnLeft = outside ? returnLeft - Time.deltaTime : returnTime;
            if (returnLeft <= 0f)
            {
                Abandon();
                return;
            }

            if (waiting > 0) return; // a onda ainda está caindo
            bool last = wave == waves.Length - 1;
            int alive = Enemy.CountSquad(this);
            if (last && alive == 0) Clear();
            else if (!last && alive <= nextWaveAt)
            {
                wave++;
                StartCoroutine(Drop(waves[wave]));
            }
        }

        private void Begin()
        {
            state = State.EmCombate;
            wave = 0;
            returnLeft = returnTime;
            Paint(fightColor);
            StartCoroutine(Drop(waves[0]));
            OnStarted?.Invoke(this);
        }

        // A onda cai em grupos pequenos, para não pesar num quadro só.
        private IEnumerator Drop(Wave current)
        {
            foreach (Group group in current.groups) waiting += group.count;
            HordeSounds.Instance.siege.Play();
            int dropped = 0;
            for (int g = 0; g < current.groups.Length; g++)
            {
                Group group = current.groups[g];
                bool lastGroup = g == current.groups.Length - 1;
                for (int i = 0; i < group.count; i++)
                {
                    Enemy enemy = RunController.Instance.Waves.SpawnAround(group.prefab, transform.position, dropDistance.x, dropDistance.y, this);
                    if (lastGroup && i < current.elites) enemy.MakeElite();
                    waiting--;
                    dropped++;
                    if (dropped % dropGroup == 0) yield return new WaitForSeconds(dropInterval);
                }
            }
        }

        private void Clear()
        {
            state = State.Limpo;
            foreach (ParticleSystem sign in signs) sign.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            OnCleared?.Invoke(this);
        }

        // Volta ao começo: dá para tentar de novo, mas as ondas recomeçam.
        private void Abandon()
        {
            StopAllCoroutines();
            state = State.Livre;
            waiting = 0;
            outside = false;
            Paint(waitingColor);
            Enemy.DissolveSquad(this);
            OnAbandoned?.Invoke(this);
        }

        private void Paint(Color color)
        {
            foreach (ParticleSystem sign in signs)
            {
                ParticleSystem.MainModule main = sign.main;
                main.startColor = color;
                sign.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // troca já, sem esperar a partícula acabar
                sign.Play();
            }
        }

        // No editor: mostra a entrada (âmbar) e o limite para não abandonar (vermelho).
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, leaveDistance);
        }
    }
}
