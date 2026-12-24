using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Base das armas que atiram sozinhas. Cada módulo cuida só do seu ataque:
    // aqui ficam o nível, o tempo entre ataques e as buscas de alvo que todos usam.
    public abstract class WeaponModule : MonoBehaviour
    {
        [SerializeField] protected RunProgress progress;
        [Tooltip("Tempo entre ataques (s).")]
        [SerializeField] protected float interval = 1f;
        [Tooltip("Dano no nível 1 e o que cada nível soma.")]
        [SerializeField] protected float baseDamage = 10f;
        [SerializeField] protected float damagePerLevel = 4f;
        [SerializeField] protected LayerMask worldMask = 65; // Default + Ground

        public abstract UpgradeKind Kind { get; }

        protected int Level { get; private set; }     // 0 = ainda não tem
        protected bool Evolved { get; private set; }
        protected float Damage => DamageAt(power) * RunStats.Damage;
        // Alcance maior com o Protocolo "Horizonte"; área também cresce com a Ogiva.
        protected static float Reach(float meters) => meters * RunStats.ModuleReach;
        protected static float Area(float meters) => meters * RunStats.ModuleReach * RunStats.BlastRadius;
        protected static Vector3 PlayerPoint => Player.Instance.transform.position;

        private static readonly Dictionary<UpgradeKind, WeaponModule> all = new Dictionary<UpgradeKind, WeaponModule>();
        private float power;
        private float timer;

        public static WeaponModule Of(UpgradeKind kind) => all.TryGetValue(kind, out WeaponModule module) ? module : null;

        protected virtual void Awake() => all[Kind] = this;

        protected virtual void OnDestroy()
        {
            if (Of(Kind) == this) all.Remove(Kind);
        }

        protected virtual void OnEnable()
        {
            progress.OnChanged += Refresh;
            Refresh();
        }

        protected virtual void OnDisable() => progress.OnChanged -= Refresh;

        private void Refresh()
        {
            RunProgress.Owned owned = progress.Find(Kind);
            Level = owned == null ? 0 : owned.level;
            power = owned == null ? 0f : owned.power;
            Evolved = owned != null && owned.evolved;
            OnRefreshed();
        }

        // O nível mudou: hora de criar lâminas, mostrar o modelo etc.
        protected virtual void OnRefreshed() { }

        private void LateUpdate()
        {
            if (Level == 0) return;
            if (PlayerHealth.IsDead || RunController.IsSafe)
            {
                Stop();
                return;
            }
            float dt = Time.deltaTime;
            Tick(dt);
            timer -= dt;
            if (timer > 0f) return;
            timer = Attack() ? AttackInterval : 0.1f; // sem alvo: tenta de novo logo
        }

        protected virtual float AttackInterval => interval * RunStats.FireInterval * RunStats.ModuleInterval;
        protected virtual void Tick(float dt) { }     // todo frame
        protected virtual void Stop() { }             // o mecha caiu ou está extraindo
        protected abstract bool Attack();             // false = não havia o que atacar

        // "power" é a força somada das cartas: com cartas incomuns, é igual ao nível.
        protected float DamageAt(float power) => power <= 0f ? 0f : baseDamage + damagePerLevel * (power - 1f);

        // +1 nos níveis 3 e 5: é assim que alvos, bombas e lâminas crescem.
        protected static int Steps(int level) => level >= 5 ? 2 : level >= 3 ? 1 : 0;

        public virtual string Preview(int level, float power, int nextLevel, float nextPower) =>
            RunProgress.Change("Dano", RunProgress.Number(DamageAt(power)), RunProgress.Number(DamageAt(nextPower)));

        // Acerta todos os vivos dentro do raio. Devolve quantos.
        public static int Blast(Vector3 point, float radius, float damage, DamageSource source, Enemy except = null)
        {
            SupplyContainer.Blast(point, radius);
            int count = 0;
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.Active.Count) continue; // um acerto pode derrubar outros no caminho
                Enemy enemy = Enemy.Active[i];
                if (enemy == except) continue;
                Vector3 offset = enemy.Center - point;
                float reach = radius + enemy.Radius;
                if (offset.sqrMagnitude > reach * reach) continue;
                enemy.TakeDamage(damage, enemy.Center - offset.normalized * 0.5f, source);
                count++;
            }
            return count;
        }

        protected static Enemy Nearest(Vector3 from, float range, List<Enemy> except = null)
        {
            Enemy best = null;
            float bestDistance = range * range;
            foreach (Enemy enemy in Enemy.Active)
            {
                float distance = (enemy.Center - from).sqrMagnitude;
                if (distance >= bestDistance || (except != null && except.Contains(enemy))) continue;
                bestDistance = distance;
                best = enemy;
            }
            return best;
        }
    }
}
