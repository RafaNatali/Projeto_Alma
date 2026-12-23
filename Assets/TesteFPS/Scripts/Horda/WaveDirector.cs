using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Lê o RunDefinition e põe os inimigos na arena.
    public class WaveDirector : MonoBehaviour
    {
        [SerializeField] private LayerMask worldMask = 65; // Default + Ground
        [Tooltip("Área onde podem nascer.")]
        [SerializeField] private Bounds arena = new Bounds(Vector3.zero, new Vector3(220f, 1f, 220f));

        private class ActiveBoss
        {
            public Enemy enemy;
            public RunDefinition.Boss info;
        }

        // O último que chegou e ainda está vivo. O miniboss pode sobreviver até o chefe aparecer.
        public Enemy CurrentBoss => bosses.Count > 0 ? bosses[bosses.Count - 1].enemy : null;
        private readonly List<ActiveBoss> bosses = new List<ActiveBoss>();

        private RunDefinition run;
        private EnemySpawner spawner;
        private float[] pending;      // inimigos acumulados de cada linha, com fração
        private int nextSiege, nextBoss;
        private float fillTimer, recycleTimer;
        private Vector3 lastPlayer;
        private Vector3 walkDirection;

        public void Begin(RunDefinition definition, EnemySpawner enemySpawner)
        {
            run = definition;
            spawner = enemySpawner;
            pending = new float[run.lines.Length];
            // A primeira leva chega logo no começo.
            for (int i = 0; i < pending.Length; i++) pending[i] = run.lines[i].start <= 0f ? run.lines[i].group * 3 : 0f;
            lastPlayer = Player.Instance.transform.position;
        }

        public void Tick(float elapsed)
        {
            float dt = Time.deltaTime;
            Vector3 player = Player.Instance.transform.position;
            Vector3 moved = player - lastPlayer;
            moved.y = 0f;
            if (dt > 0f) walkDirection = Vector3.Lerp(walkDirection, moved / dt, 1f - Mathf.Exp(-2f * dt));
            lastPlayer = player;

            // No chefe final a vida para de crescer: demorar não piora nem melhora a luta.
            float health = run.healthByMinute.Evaluate(Mathf.Min(elapsed, run.duration) / 60f);

            if (elapsed < run.spawnEnd)
            {
                for (int i = 0; i < run.lines.Length; i++) TickLine(i, elapsed, dt, health);
                TickMinimum(Mathf.Lerp(run.minAliveStart, run.minAliveEnd, elapsed / run.spawnEnd), elapsed, dt, health);
            }
            else if (elapsed >= run.duration) TickMinimum(run.finalBossDrones, elapsed, dt, health);
            TickEvents(elapsed, health);
            Recycle(dt, player);
        }

        private void TickLine(int index, float elapsed, float dt, float health)
        {
            RunDefinition.Line line = run.lines[index];
            if (elapsed < line.start || elapsed > line.end) return;
            float rate = Mathf.Lerp(line.rateStart, line.rateEnd, Mathf.InverseLerp(line.start, line.end, elapsed)) / 60f;
            if (CurrentBoss != null) rate *= 0.5f;
            pending[index] += rate * dt;
            if (pending[index] < line.group) return;

            bool full = Enemy.Active.Count + line.group > run.maxAlive || (line.maxAlive > 0 && CountAlive(line.prefab) >= line.maxAlive);
            if (full)
            {
                pending[index] = 0f; // não guarda: senão entraria tudo de uma vez depois
                return;
            }
            pending[index] -= line.group;
            SpawnGroup(line.prefab, line.group, health);
        }

        private void TickMinimum(float minimum, float elapsed, float dt, float health)
        {
            fillTimer -= dt;
            if (fillTimer > 0f || elapsed < 3f || Enemy.Active.Count >= minimum) return;
            fillTimer = 0.5f;
            SpawnGroup(run.lines[0].prefab, run.lines[0].group, health);
        }

        private void TickEvents(float elapsed, float health)
        {
            if (nextSiege < run.sieges.Length && elapsed >= run.sieges[nextSiege].time)
            {
                RunDefinition.Siege siege = run.sieges[nextSiege++];
                RunController.Instance.Notify("CERCO");
                Vector3 center = Player.Instance.transform.position;
                for (int i = 0; i < siege.count; i++)
                {
                    Vector3 point = center + Quaternion.Euler(0f, i * 360f / siege.count, 0f) * Vector3.forward * siege.radius;
                    if (arena.Contains(new Vector3(point.x, 0f, point.z))) Spawn(siege.prefab, point, health);
                }
            }

            if (nextBoss < run.bosses.Length && elapsed >= run.TimeOf(run.bosses[nextBoss]))
            {
                RunDefinition.Boss boss = run.bosses[nextBoss++];
                bosses.Add(new ActiveBoss { enemy = Spawn(boss.prefab, FindPoint(boss.prefab), 1f), info = boss }); // a vida do chefe já é a final
                RunController.Instance.BossArrived(CurrentBoss);
            }
        }

        // Se o morto era um chefe, tira da lista e devolve os dados dele. Senão, null.
        public RunDefinition.Boss BossKilled(Enemy enemy)
        {
            ActiveBoss boss = bosses.Find(other => other.enemy == enemy);
            if (boss == null) return null;
            bosses.Remove(boss);
            return boss.info;
        }

        private void SpawnGroup(Enemy prefab, int count, float health)
        {
            Vector3 point = FindPoint(prefab);
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * 3f;
                Spawn(prefab, point + new Vector3(offset.x, 0f, offset.y), health);
            }
        }

        private Enemy Spawn(Enemy prefab, Vector3 point, float health)
        {
            point.y = prefab.IsGrounded ? 0f : Player.Instance.transform.position.y + 3f;
            Quaternion facing = Quaternion.LookRotation(Flat(Player.Instance.transform.position - point));
            Enemy enemy = TesteAssets.Instance.Get(prefab, point, facing);
            enemy.Spawn(prefab.gameObject, -1, health);
            return enemy;
        }

        // Perto do jogador, dentro da arena, fora das paredes e, se der, fora da tela.
        private Vector3 FindPoint(Enemy prefab)
        {
            Vector3 player = Player.Instance.transform.position;
            Vector3 fallback = -player.normalized * 20f;
            for (int i = 0; i < 16; i++)
            {
                float angle = Random.value * 360f;
                // Andando, parte nasce à frente: fugir em linha reta não esvazia a horda.
                if (walkDirection.sqrMagnitude > 9f && Random.value < 0.4f)
                    angle = Quaternion.LookRotation(walkDirection).eulerAngles.y + Random.Range(-40f, 40f);
                Vector3 point = player + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * Random.Range(run.spawnNear, run.spawnFar);
                point.y = 0f;
                if (!arena.Contains(point) || Physics.CheckSphere(point + Vector3.up * 3f, 2f, worldMask, QueryTriggerInteraction.Ignore)) continue;
                fallback = point;
                Vector3 view = Camera.main.WorldToViewportPoint(point + Vector3.up * 3f);
                bool onScreen = view.z > 0f && view.x > 0f && view.x < 1f;
                if (!onScreen || i >= 8) return point;
            }
            return fallback;
        }

        private void Recycle(float dt, Vector3 player)
        {
            recycleTimer -= dt;
            if (recycleTimer > 0f) return;
            recycleTimer = 0.5f;
            float limit = run.recycleDistance * run.recycleDistance;
            bool moved = false;
            foreach (Enemy enemy in Enemy.Active)
            {
                if (enemy.IsBoss || Flat(enemy.transform.position - player).sqrMagnitude < limit) continue;
                Vector3 point = FindPoint(enemy);
                point.y = enemy.transform.position.y;
                enemy.transform.position = point;
                moved = true;
            }
            if (moved) Physics.SyncTransforms(); // sem isto o CharacterController volta para o lugar antigo
        }

        private static int CountAlive(Enemy prefab)
        {
            int count = 0;
            foreach (Enemy enemy in Enemy.Active) if (enemy.SourcePrefab == prefab.gameObject) count++;
            return count;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
