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

        [Tooltip("Mínimo de inimigos vivos nos trechos de alívio.")]
        [SerializeField] private float reliefMinimum = 12f;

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
        private float fillTimer, cleanTimer, eliteTimer, restTimer;
        private float healthNow = 1f;
        private bool cleared;
        public float RateScale { get; set; } = 1f; // terminal de risco
        public bool Paused { get; set; }              // durante um acampamento a horda comum não chega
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
            if (!ZeroGravity.Active) moved.y = 0f;
            if (dt > 0f) walkDirection = Vector3.Lerp(walkDirection, moved / dt, 1f - Mathf.Exp(-2f * dt));
            lastPlayer = player;

            restTimer -= dt;
            // No chefe final a vida para de crescer: demorar não piora nem melhora a luta.
            float health = run.healthByMinute.Evaluate(Mathf.Min(elapsed, run.duration) / 60f);

            health *= Threat.Now.commons;
            healthNow = health;

            if (Paused && elapsed < run.duration) { }
            else if (elapsed < run.spawnEnd)
            {
                for (int i = 0; i < run.lines.Length; i++) TickLine(i, elapsed, dt, health);
                {
                    float minimum = run.minAliveByMinute.Evaluate(elapsed / 60f);
                    if (CurrentBoss != null && run.minAliveWithBoss > 0) minimum = Mathf.Min(minimum, run.minAliveWithBoss);
                    if (InRelief(elapsed)) minimum = Mathf.Min(minimum, reliefMinimum);
                    TickMinimum(MainPrefab(elapsed), minimum, elapsed, dt, health);
                }
            }
            else if (elapsed >= run.duration)
            {
                if (!cleared && run.finalBossEscort != null) ClearCommons(); // o chefe suga o que sobrou da horda
                cleared = true;
                TickMinimum(run.finalBossEscort != null ? run.finalBossEscort : run.lines[0].prefab, run.finalBossDrones, elapsed, dt, health);
            }
            if (!Paused) TickElites(elapsed, dt, health);
            TickEvents(elapsed, health);
            CleanUp(dt, player);
        }

        private void TickLine(int index, float elapsed, float dt, float health)
        {
            RunDefinition.Line line = run.lines[index];
            if (elapsed < line.start || elapsed > line.end) return;
            float rate = Mathf.Lerp(line.rateStart, line.rateEnd, Mathf.InverseLerp(line.start, line.end, elapsed)) / 60f;
            if (CurrentBoss != null || restTimer > 0f) rate *= 0.5f;
            if (InRelief(elapsed)) rate *= 0.25f;
            rate *= RateScale;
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

        private bool InRelief(float elapsed)
        {
            foreach (RunDefinition.Relief relief in run.reliefs) if (elapsed >= relief.time && elapsed < relief.time + relief.duration) return true;
            return false;
        }

        // Quem enche a arena é a linha sem limite próprio que começou por último.
        private Enemy MainPrefab(float elapsed)
        {
            RunDefinition.Line best = run.lines[0];
            foreach (RunDefinition.Line line in run.lines)
                if (line.maxAlive == 0 && elapsed >= line.start && elapsed <= line.end && (line.start >= best.start || elapsed > best.end)) best = line;
            return best.prefab;
        }

        private void TickElites(float elapsed, float dt, float health)
        {
            if (run.eliteEvery <= 0f || elapsed < run.eliteStart || elapsed >= run.spawnEnd) return;
            eliteTimer -= dt;
            if (eliteTimer > 0f) return;
            eliteTimer = run.eliteEvery * Threat.Now.eliteEvery;
            // Uma linha que já esteja ativa, de preferência das que têm limite: são os inimigos mais fortes.
            List<Enemy> options = new List<Enemy>();
            foreach (RunDefinition.Line line in run.lines)
                if (elapsed >= line.start && elapsed <= line.end) for (int i = line.maxAlive > 0 ? 0 : 1; i < 2; i++) options.Add(line.prefab);
            Enemy prefab = options[Random.Range(0, options.Count)];
            Spawn(prefab, FindPoint(prefab), health).MakeElite();
        }

        // Reforço de um chefe, em volta dele.
        public void Summon(Enemy prefab, int count, Vector3 center, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 point = center + Quaternion.Euler(0f, i * 360f / count, 0f) * Vector3.forward * radius;
                if (ZeroGravity.Active)
                {
                    point = center + OnSphere(i, count) * radius;
                    if (ZeroGravity.EdgeOf(point) < 1.1f && !IsBlocked(point)) Spawn(prefab, point, healthNow);
                    continue;
                }
                if (arena.Contains(new Vector3(point.x, 0f, point.z)) && !Physics.CheckSphere(point + Vector3.up * 3f, 1f, worldMask, QueryTriggerInteraction.Ignore)) Spawn(prefab, point, healthNow, true);
            }
        }

        public void SummonRing(int count) =>
            Summon(run.finalBossEscort != null ? run.finalBossEscort : run.lines[0].prefab, count, Player.Instance.transform.position, 30f);

        // Uma Sombra morreu e deixou uma cópia menor.
        public void SpawnCopy(Enemy source)
        {
            Enemy copy = TesteAssets.Instance.Get(source.SourcePrefab, source.transform.position, source.transform.rotation).GetComponent<Enemy>();
            copy.Spawn(source.SourcePrefab, -1, healthNow);
            copy.MakeCopy();
            copy.Squad = source.Squad;
        }

        // Um inimigo de um grupo (acampamento ou alerta), num lugar livre em volta de um ponto. Cai do céu, como nos cercos.
        public Enemy SpawnAround(Enemy prefab, Vector3 center, float nearest, float farthest, object squad)
        {
            Vector3 point = center;
            for (int i = 0; i < 30; i++)
            {
                Vector2 side = Random.insideUnitCircle.normalized * Random.Range(nearest, farthest);
                point = new Vector3(center.x + side.x, 0f, center.z + side.y);
                if (arena.Contains(point) && !Physics.CheckSphere(point + Vector3.up * 3f, 1.5f, worldMask, QueryTriggerInteraction.Ignore)) break;
                point = center; // nenhum lugar livre: nasce no meio
            }
            Enemy enemy = Spawn(prefab, point, healthNow, true);
            enemy.Squad = squad;
            return enemy;
        }

        private static void ClearCommons()
        {
            for (int i = Enemy.Active.Count - 1; i >= 0; i--) if (!Enemy.Active[i].IsBoss && Enemy.Active[i].Squad == null) Enemy.Active[i].Dissolve();
        }

        private void TickMinimum(Enemy prefab, float minimum, float elapsed, float dt, float health)
        {
            fillTimer -= dt;
            if (fillTimer > 0f || elapsed < 3f || Enemy.Active.Count >= minimum) return;
            fillTimer = 0.5f;
            SpawnGroup(prefab, minimum - Enemy.Active.Count > 10f ? Threat.Now.group : 2, health);
        }

        private void TickEvents(float elapsed, float health)
        {
            if (nextSiege < run.sieges.Length && elapsed >= run.sieges[nextSiege].time)
            {
                RunDefinition.Siege siege = run.sieges[nextSiege++];
                RunController.Instance.Notify("CERCO", true);
                HordeSounds.Instance.siege.Play();
                Vector3 center = Player.Instance.transform.position;
                for (int i = 0; i < siege.count; i++)
                {
                    float angle = i * 360f / siege.count;
                    if (siege.sides == 2) angle = (i % 2 == 0 ? 0f : 180f) + Mathf.Lerp(-45f, 45f, i / (siege.count - 1f)) + Player.Instance.transform.eulerAngles.y + 90f;
                    Vector3 point = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * siege.radius;
                    if (ZeroGravity.Active) point = center + OnSphere(i, siege.count) * siege.radius; // cerco em volta, por cima e por baixo
                    else if (!arena.Contains(new Vector3(point.x, 0f, point.z))) continue;
                    Enemy enemy = Spawn(siege.prefab, point, health, true);
                    if (i < siege.elites) enemy.MakeElite();
                }
            }

            if (nextBoss < run.bosses.Length && elapsed >= run.TimeOf(run.bosses[nextBoss]))
            {
                RunDefinition.Boss boss = run.bosses[nextBoss++];
                bosses.Add(new ActiveBoss { enemy = Spawn(boss.prefab, FindPoint(boss.prefab), (boss.health > 0f ? boss.health / boss.prefab.BaseHealth : 1f) * Threat.Now.bosses), info = boss });
                RunController.Instance.BossArrived(CurrentBoss);
            }
        }

        // O chefe que acabou de chegar é a Sombra? A tripulação comenta na volta.
        public bool CurrentIsShadow => bosses.Count > 0 && bosses[bosses.Count - 1].info.shadow;

        // Se o morto era um chefe, tira da lista e devolve os dados dele. Senão, null.
        public RunDefinition.Boss BossKilled(Enemy enemy)
        {
            ActiveBoss boss = bosses.Find(other => other.enemy == enemy);
            if (boss == null) return null;
            bosses.Remove(boss);
            restTimer = run.restAfterBoss;
            return boss.info;
        }

        private void SpawnGroup(Enemy prefab, int count, float health)
        {
            // Jogador correndo: parte dos grupos cai do céu lá na frente. Fugir em linha reta não esvazia a horda.
            bool ahead = FindAhead(out Vector3 point);
            if (!ahead) point = FindPoint(prefab);
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * 3f;
                Vector3 place = ZeroGravity.Active ? point + (i == 0 ? Vector3.zero : Random.onUnitSphere * 3f) : point + new Vector3(offset.x, 0f, offset.y);
                Spawn(prefab, place, health, ahead);
            }
        }

        private bool FindAhead(out Vector3 point)
        {
            point = Vector3.zero;
            if (ZeroGravity.Active) return false; // sem céu de onde cair: nasce fora da vista e voa até o jogador
            if (walkDirection.sqrMagnitude < 64f || Random.value > 0.5f) return false; // menos de 8 m/s é andar lutando
            for (int i = 0; i < 8; i++)
            {
                point = Player.Instance.transform.position + Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * walkDirection.normalized * Random.Range(55f, 75f);
                point.y = 0f;
                if (arena.Contains(point) && !Physics.CheckSphere(point + Vector3.up * 3f, 2f, worldMask, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        // fromSky: quem nasce à vista cai do céu, em vez de surgir do nada.
        private const float DropHeight = 20f;
        private Enemy Spawn(Enemy prefab, Vector3 point, float health, bool fromSky = false)
        {
            if (ZeroGravity.Active) return SpawnFlying(prefab, point, health, fromSky);
            point.y = prefab.IsGrounded ? 0f : ClimbQueue.LowGround + 3f; // ninguém nasce já na altura de quem está no alto
            if (fromSky) point.y += DropHeight;
            Quaternion facing = Quaternion.LookRotation(Flat(Player.Instance.transform.position - point));
            Enemy enemy = TesteAssets.Instance.Get(prefab, point, facing);
            enemy.Spawn(prefab.gameObject, -1, health);
            return enemy;
        }

        // ---- Gravidade zero ----

        // farAway: quem chega num cerco começa longe e vem voando à vista, em vez de surgir do nada.
        private Enemy SpawnFlying(Enemy prefab, Vector3 point, float health, bool farAway)
        {
            Vector3 player = Player.Instance.transform.position;
            if (farAway) point += (point - player).normalized * 45f;
            Enemy enemy = TesteAssets.Instance.Get(prefab, point, Quaternion.LookRotation(player - point));
            enemy.Spawn(prefab.gameObject, -1, health);
            return enemy;
        }

        // Pontos espalhados por igual numa bola.
        public static Vector3 OnSphere(int index, int count)
        {
            float y = 1f - (index + 0.5f) * 2f / count, angle = index * 2.39996f;
            float ring = Mathf.Sqrt(1f - y * y);
            return new Vector3(Mathf.Cos(angle) * ring, y, Mathf.Sin(angle) * ring);
        }

        private bool IsBlocked(Vector3 point) => Physics.CheckSphere(point, 2.5f, worldMask, QueryTriggerInteraction.Ignore);

        // Em qualquer lado, inclusive em cima e embaixo, fora da vista.
        private Vector3 FindFlyingPoint()
        {
            Vector3 player = Player.Instance.transform.position;
            for (int i = 0; i < 40; i++)
            {
                Vector3 point = player + Random.onUnitSphere * Random.Range(run.spawnNear, run.spawnFar);
                if (ZeroGravity.EdgeOf(point) > 1.15f || IsBlocked(point) || InSight(point)) continue;
                return point;
            }
            return player - Camera.main.transform.forward * run.spawnFar;
        }

        // Perto do jogador, dentro da arena, fora das paredes e fora da vista.
        private Vector3 FindPoint(Enemy prefab)
        {
            if (ZeroGravity.Active) return FindFlyingPoint();
            Vector3 player = Player.Instance.transform.position;
            Vector3 fallback = player - Flat(Camera.main.transform.forward).normalized * run.spawnNear;
            fallback.x = Mathf.Clamp(fallback.x, arena.min.x, arena.max.x);
            fallback.z = Mathf.Clamp(fallback.z, arena.min.z, arena.max.z);
            fallback.y = 0f;
            for (int i = 0; i < 40; i++)
            {
                float angle = Random.value * 360f;
                Vector3 point = player + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * Random.Range(run.spawnNear, run.spawnFar);
                point.y = 0f;
                if (!arena.Contains(point) || Physics.CheckSphere(point + Vector3.up * 3f, 2f, worldMask, QueryTriggerInteraction.Ignore)) continue;
                if (!InSight(point + Vector3.up * 3f)) return point;
            }
            return fallback;
        }

        // Na tela e sem nada na frente.
        private bool InSight(Vector3 point)
        {
            Transform camera = Camera.main.transform;
            Vector3 view = Camera.main.WorldToViewportPoint(point);
            bool onScreen = view.z > 0f && view.x > -0.15f && view.x < 1.15f && (!ZeroGravity.Active || (view.y > -0.15f && view.y < 1.15f));
            return onScreen && !Physics.Linecast(camera.position, point, worldMask, QueryTriggerInteraction.Ignore);
        }

        // Ninguém muda de lugar: quem fica longe corre atrás. Só o comum que se perdeu, sem ninguém ver, sai da conta.
        private void CleanUp(float dt, Vector3 player)
        {
            cleanTimer -= dt;
            if (cleanTimer > 0f) return;
            cleanTimer = 0.5f;
            float limit = run.leaveDistance * run.leaveDistance;
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                Enemy enemy = Enemy.Active[i];
                if (enemy.IsBoss || enemy.IsElite || enemy.IsOnScreen()) continue;
                Vector3 place = enemy.transform.position;
                bool outside = Mathf.Abs(place.x) > arena.extents.x + 6f || Mathf.Abs(place.z) > arena.extents.z + 6f; // passou para trás da parede
                if (ZeroGravity.Active) outside = ZeroGravity.EdgeOf(place) > 1.6f;
                if (enemy.Squad != null && !outside) continue; // quem é de um grupo fica até morrer
                if (outside || (ZeroGravity.Active ? place - player : Flat(place - player)).sqrMagnitude > limit) enemy.Leave();
            }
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
