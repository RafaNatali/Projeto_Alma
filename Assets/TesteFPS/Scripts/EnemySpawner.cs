using System;
using UnityEngine;

namespace TesteFPS
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("Treino")]
        [Tooltip("Ligado: bonecos parados que voltam depois de cair. Desligado: drones que perseguem e atiram.")]
        [SerializeField] private bool trainingMode = true;
        [SerializeField] private Enemy[] dummyPrefabs;
        [Tooltip("Onde fica cada boneco. Pode mover na cena.")]
        [SerializeField] private Transform[] spots;
        [Tooltip("Tipo do boneco em cada ponto: 0 leve, 1 comum, 2 pesado.")]
        [SerializeField] private int[] spotTypes;
        [Tooltip("Tempo até o boneco voltar (s).")]
        [SerializeField] private float respawnDelay = 3f;

        [Header("Combate")]
        [SerializeField] private Enemy[] prefabs;
        [Tooltip("Chance de cada tipo, na mesma ordem.")]
        [SerializeField] private float[] weights;
        [SerializeField] private int startCount = 6;
        [SerializeField] private int maxCount = 24;
        [Tooltip("A cada quantos segundos cabe mais um inimigo vivo.")]
        [SerializeField] private float growEvery = 6f;
        [SerializeField] private float spawnInterval = 0.7f;
        [SerializeField] private Bounds arena = new Bounds(new Vector3(-3f, 0f, 16f), new Vector3(90f, 1f, 86f));
        [SerializeField] private float minDistance = 26f;

        public int Kills { get; private set; }
        public bool InCombat { get; private set; }
        public event Action<bool> OnCombatChanged;

        private bool contract; // num contrato, quem cria inimigos é o WaveDirector
        private Enemy[] standing; // quem está em cada ponto
        private float[] waiting;
        private float timer = 1.5f;
        private float elapsed;

        private void Awake()
        {
            standing = new Enemy[spots.Length];
            waiting = new float[spots.Length];
        }

        private void OnEnable() => Enemy.OnAnyDamaged += EnemyDamaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= EnemyDamaged;
        private void EnemyDamaged(EnemyHit hit) { if (hit.died) Kills++; }

        // Ligado e desligado pelo botão da arena. Ao desligar, todos voltam inteiros para o lugar.
        public void SetCombat(bool value)
        {
            if (InCombat == value) return;
            InCombat = value;
            TesteAssets.Instance.InCombat = value;
            TesteAssets assets = TesteAssets.Instance;
            assets.Play2D(value ? assets.combatOn : assets.combatOff, 0.6f, 0f);
            OnCombatChanged?.Invoke(value);
            if (value) return;
            int kills = Kills;
            ClearAll();
            Kills = kills;
        }

        public void BeginContract()
        {
            contract = true;
            InCombat = true;
            TesteAssets.Instance.InCombat = true; // música
        }

        private void Update()
        {
            if (contract) return;
            if (trainingMode)
            {
                UpdateDummies();
                return;
            }

            elapsed += Time.deltaTime;
            timer -= Time.deltaTime;
            int limit = Mathf.Min(maxCount, startCount + (int)(elapsed / growEvery));
            if (timer > 0f || Enemy.Active.Count >= limit || PlayerHealth.IsDead) return;
            timer = spawnInterval;
            SpawnOne();
        }

        private void UpdateDummies()
        {
            for (int i = 0; i < spots.Length; i++)
            {
                // O pool reaproveita os objetos: confere se o boneco ainda é o deste ponto.
                if (standing[i] != null && standing[i].isActiveAndEnabled && standing[i].Spot == i) continue;
                waiting[i] -= Time.deltaTime;
                if (waiting[i] > 0f) continue;
                waiting[i] = respawnDelay; // vale para a próxima queda
                Enemy prefab = dummyPrefabs[spotTypes[i]];
                standing[i] = TesteAssets.Instance.Get(prefab, spots[i].position, spots[i].rotation);
                standing[i].Spawn(prefab.gameObject, i);
                if (standing[i] is TrainingDummy dummy) dummy.Spawner = this;
            }
        }

        public Enemy SpawnOne()
        {
            Vector3 player = Player.Instance.transform.position;
            Vector3 position = player;
            for (int i = 0; i < 12; i++)
            {
                position = new Vector3(UnityEngine.Random.Range(arena.min.x, arena.max.x), player.y + 9f, UnityEngine.Random.Range(arena.min.z, arena.max.z));
                if (Vector3.Distance(position, player) > minDistance) break;
            }
            return SpawnAt(position, PickIndex());
        }

        public Enemy SpawnAt(Vector3 position, int index)
        {
            Enemy enemy = TesteAssets.Instance.Get(prefabs[index], position, Quaternion.identity);
            enemy.Spawn(prefabs[index].gameObject);
            return enemy;
        }

        private int PickIndex()
        {
            float total = 0f;
            foreach (float w in weights) total += w;
            float roll = UnityEngine.Random.value * total;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) return i;
            }
            return 0;
        }

        public void ClearAll()
        {
            Enemy.RemoveAll();
            Array.Clear(waiting, 0, waiting.Length);
            Kills = 0;
            elapsed = 0f;
            timer = 2f;
        }
    }
}
