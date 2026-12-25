using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Quem causou o dano. Do Torreta em diante são armas que atiram sozinhas.
    public enum DamageSource { Rifle, Missil, Inimigo, Contato, Torreta, Morteiro, Arco, Anel, Rastro, Campo, Protocolo, Corte } // novos sempre no fim

    public interface IDamageable
    {
        void TakeDamage(float amount, Vector3 point, DamageSource source);
    }

    // Anda por SphereCast, então não atravessa nada mesmo rápido. Serve para o jogador e para os inimigos.
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private LayerMask hitMask;
        [SerializeField] private float radius = 0.2f;
        [SerializeField] private float life = 2f;
        [SerializeField] private TrailRenderer trail;
        [SerializeField] private bool impactVfx = true;

        private Projectile prefab;
        private Vector3 velocity;
        private float damage;
        private DamageSource source;
        private float timer;
        private float trailWidth = -1f, trailScale = 1f;
        private float rangeTime; // > 0 = arma de alcance curto (s de voo)
        private int pierce; // quantos inimigos ainda atravessa
        private readonly List<IDamageable> pierced = new List<IDamageable>();
        private int bounces;           // ricochetes que ainda tem
        private float homingTurn, homingTime; // curva atrás do jogador
        private float blastRadius;     // > 0 = explode no que acertar
        private int chain;             // para quantos inimigos o tiro salta
        private float seekTurn;        // bala do jogador que persegue (graus por segundo)
        private float streak;          // dano a mais por acerto seguido no mesmo alvo
        private static readonly List<Projectile> enemyBullets = new List<Projectile>();
        private static readonly RaycastHit[] hits = new RaycastHit[16];

        public void Launch(Projectile sourcePrefab, Vector3 startVelocity, float hitDamage, int pierceCount = 0, DamageSource damageSource = DamageSource.Rifle)
        {
            prefab = sourcePrefab;
            velocity = startVelocity;
            damage = hitDamage;
            source = damageSource;
            timer = life;
            pierce = pierceCount;
            pierced.Clear();
            bounces = 0;
            blastRadius = homingTime = rangeTime = seekTurn = streak = 0f;
            chain = 0;
            trailScale = 1f;
            if (source == DamageSource.Inimigo) enemyBullets.Add(this);
            if (trail == null) return;
            if (trailWidth < 0f) trailWidth = trail.widthMultiplier;
            trail.widthMultiplier = 0.02f;
            trail.Clear();
        }

        public void SetHoming(float degreesPerSecond, float time)
        {
            homingTurn = degreesPerSecond;
            homingTime = time;
        }

        // Ricochete e explosão são só dos tiros do rifle, com o Protocolo Rebote e a evolução Fornalha.
        public void SetSpecial(int bounceCount, float explosionRadius)
        {
            bounces = bounceCount;
            blastRadius = explosionRadius;
        }

        // Regras próprias de algumas armas principais.
        public void SetRules(int jumps, float seekDegrees, float streakBonus)
        {
            chain = jumps;
            seekTurn = seekDegrees;
            streak = streakBonus;
        }

        // Escopeta: some antes do alcance normal.
        public void SetRange(float meters) => timer = rangeTime = meters / velocity.magnitude;

        // Rastro mais grosso ou mais fino que o normal, conforme a arma.
        public void SetTrail(float scale) => trailScale = scale;

        private void OnDisable() => enemyBullets.Remove(this);

        // Lâminas da Égide e golpes corpo a corpo. Devolve quantas balas destruiu.
        public static int DestroyEnemyBullets(Vector3 point, float radius)
        {
            int count = 0;
            for (int i = enemyBullets.Count - 1; i >= 0; i--)
            {
                Projectile bullet = enemyBullets[i];
                if ((bullet.transform.position - point).sqrMagnitude > radius * radius) continue;
                TesteAssets.Instance.Vfx(TesteAssets.Instance.impact, bullet.transform.position, Quaternion.identity, 0.6f, 0.8f);
                TesteAssets.Instance.Release(bullet.prefab.gameObject, bullet.gameObject);
                count++;
            }
            return count;
        }

        private void Update()
        {
            if (homingTime > 0f)
            {
                homingTime -= Time.deltaTime;
                Vector3 toPlayer = Player.Instance.transform.position + Vector3.up * 1.6f - transform.position;
                velocity = Vector3.RotateTowards(velocity, toPlayer.normalized * velocity.magnitude, homingTurn * Mathf.Deg2Rad * Time.deltaTime, 0f);
                transform.rotation = Quaternion.LookRotation(velocity);
            }
            if (seekTurn > 0f) Seek();
            Vector3 step = velocity * Time.deltaTime;
            if (source == DamageSource.Inimigo && Enemy.IsSlowed) step *= 0.35f; // powerup Tempo morto
            if (pierce > 0 || pierced.Count > 0)
            {
                if (PierceStep(step)) return;
            }
            else if (step.sqrMagnitude > 0f && Physics.SphereCast(transform.position, radius, velocity, out RaycastHit hit, step.magnitude, hitMask, QueryTriggerInteraction.Collide))
            {
                Hit(hit.collider, hit.point);
                return;
            }

            transform.position += step;
            // O rastro nasce fino e engorda nos primeiros metros. Senão, em 1ª pessoa, ele tampa a tela.
            if (trail != null) trail.widthMultiplier = Mathf.MoveTowards(trail.widthMultiplier, trailWidth * trailScale, step.magnitude * trailWidth * trailScale / 25f);
            timer -= Time.deltaTime;
            if (timer <= 0f) TesteAssets.Instance.Release(prefab.gameObject, gameObject);
        }

        // Bala perfurante: acerta em ordem todos os do caminho e só para quando acabam os furos ou bate na parede.
        private bool PierceStep(Vector3 step)
        {
            if (step.sqrMagnitude <= 0f) return false; // tempo parado
            int count = Physics.SphereCastNonAlloc(transform.position, radius, velocity.normalized, hits, step.magnitude, hitMask, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, 0, count, ByDistance.Instance);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance <= 0f) continue; // já estava dentro dele: o SphereCast comum também ignora
                IDamageable target = hits[i].collider.GetComponentInParent<IDamageable>();
                if (target != null && pierced.Contains(target)) continue;
                if (target == null || pierce <= 0)
                {
                    Hit(hits[i].collider, hits[i].point);
                    return true;
                }
                pierce--;
                pierced.Add(target);
                Damage(target, hits[i].point);
                Explode(hits[i].point, target); // uma explosão por bala, no primeiro que ela acertar
                TesteAssets.Instance.Vfx(TesteAssets.Instance.impact, hits[i].point, Quaternion.LookRotation(-velocity), 0.7f, 0.8f);
            }
            return false;
        }

        private class ByDistance : IComparer<RaycastHit>
        {
            public static readonly ByDistance Instance = new ByDistance();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        private void Hit(Collider other, Vector3 point)
        {
            TesteAssets assets = TesteAssets.Instance;
            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target != null) Damage(target, point);
            else if (bounces > 0 && Bounce(point)) return;
            Explode(point, target);
            if (impactVfx) assets.Vfx(assets.impact, point, Quaternion.LookRotation(-velocity), target != null ? 0.7f : 0.45f, 0.8f);
            assets.Release(prefab.gameObject, gameObject);
        }

        private void Damage(IDamageable target, Vector3 point)
        {
            Enemy enemy = target as Enemy;
            target.TakeDamage(streak > 0f && enemy != null ? damage * PlayerWeapons.Streak(enemy, streak) : damage, point, source);
            if (chain <= 0 || enemy == null) return;
            ChainArc.Strike(enemy.Center, enemy, chain, damage * 0.5f, source, 11f);
            chain = 0; // só o primeiro que a bala acertar solta o raio
        }

        // Vira aos poucos para o inimigo mais perto da linha do tiro.
        private void Seek()
        {
            Enemy best = null;
            float bestAngle = 35f;
            foreach (Enemy enemy in Enemy.Active)
            {
                Vector3 to = enemy.Center - transform.position;
                float angle = Vector3.Angle(velocity, to);
                if (angle >= bestAngle || to.sqrMagnitude > 55f * 55f) continue;
                bestAngle = angle;
                best = enemy;
            }
            if (best == null) return;
            velocity = Vector3.RotateTowards(velocity, (best.Center - transform.position).normalized * velocity.magnitude, seekTurn * Mathf.Deg2Rad * Time.deltaTime, 0f);
            transform.rotation = Quaternion.LookRotation(velocity);
        }

        // Quem levou a bala não leva a explosão também.
        private void Explode(Vector3 point, IDamageable target)
        {
            if (blastRadius <= 0f) return;
            HordeVfx.Play(HordeVfx.Instance.blast, point, blastRadius, 1f);
            TesteAssets.Instance.PlayExplosion(point, 0.4f);
            WeaponModule.Blast(point, blastRadius, damage, source, target as Enemy);
            blastRadius = 0f;
        }

        // Bateu na parede: volta na direção do inimigo mais próximo.
        private bool Bounce(Vector3 point)
        {
            Enemy nearest = null;
            float best = 25f * 25f;
            foreach (Enemy enemy in Enemy.Active)
            {
                float distance = (enemy.Center - point).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = enemy;
            }
            if (nearest == null) return false;
            bounces--;
            timer = rangeTime > 0f ? rangeTime : life;
            transform.position = point - velocity.normalized * 0.4f;
            velocity = (nearest.Center - transform.position).normalized * velocity.magnitude;
            transform.rotation = Quaternion.LookRotation(velocity);
            return true;
        }
    }
}
