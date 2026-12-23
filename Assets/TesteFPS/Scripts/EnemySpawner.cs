using System;
using UnityEngine;

namespace TesteFPS
{
    public class EnemySpawner : MonoBehaviour
    {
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

        private float timer = 1.5f;
        private float elapsed;

        private void OnEnable() => Enemy.OnAnyDamaged += EnemyDamaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= EnemyDamaged;
        private void EnemyDamaged(Enemy enemy, bool died) { if (died) Kills++; }

        private void Update()
        {
            elapsed += Time.deltaTime;
            timer -= Time.deltaTime;
            int limit = Mathf.Min(maxCount, startCount + (int)(elapsed / growEvery));
            if (timer > 0f || Enemy.Active.Count >= limit || PlayerHealth.IsDead) return;
            timer = spawnInterval;
            SpawnOne();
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
            for (int i = Enemy.Active.Count - 1; i >= 0; i--) Destroy(Enemy.Active[i].gameObject);
            Kills = 0;
            elapsed = 0f;
            timer = 2f;
        }
    }
}
