using UnityEngine;

namespace TesteFPS
{
    public class HomingMissile : MonoBehaviour
    {
        [SerializeField] private TrailRenderer trail;
        [SerializeField] private float startSpeed = 18f;
        [SerializeField] private float topSpeed = 75f;
        [SerializeField] private float accel = 70f;
        [Tooltip("Curva máxima no fim do voo (graus por segundo).")]
        [SerializeField] private float turnRate = 420f;
        [Tooltip("Área da explosão (m).")]
        [SerializeField] private float blastRadius = 9f;
        [Tooltip("Parte do dano que chega em quem está em volta do alvo.")]
        [SerializeField, Range(0f, 1f)] private float splashDamage = 0.7f;
        [SerializeField] private float life = 5f;
        [SerializeField] private LayerMask worldMask = 1;

        private Enemy target;
        private Vector3 lastTargetPoint;
        private Vector3 direction;
        private float damage;
        private float radius; // área desta explosão, já com os bônus
        private float speed;
        private float age;
        private MissileModes.Info mode;
        private bool fragment;  // pedaço de um míssil de fragmentação
        private float climbTime; // chuva vertical: tempo subindo antes de mirar (s)
        private const int Fragments = 5;

        public void Launch(Enemy newTarget, Vector3 startDirection, float hitDamage, float areaScale = 1f, MissileModes.Info info = null, bool isFragment = false)
        {
            target = newTarget;
            lastTargetPoint = target != null ? target.Center : transform.position + startDirection * 40f;
            direction = startDirection;
            mode = info ?? MissileModes.All[0];
            fragment = isFragment;
            climbTime = mode.mode == MissileMode.Chuva ? 0.75f : 0f;
            damage = hitDamage * mode.damage;
            radius = blastRadius * areaScale * mode.area * RunStats.BlastRadius;
            transform.localScale = Vector3.one * (mode.mode == MissileMode.Torpedo ? 2.4f : fragment ? 0.6f : 1f);
            speed = startSpeed;
            age = 0f;
            trail.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (target != null && target.IsAlive) lastTargetPoint = target.Center;

            // Sobe primeiro e depois curva cada vez mais forte: é isso que desenha o arco.
            Vector3 toTarget = lastTargetPoint - transform.position;
            float turn = turnRate * Mathf.Clamp01((age - 0.12f - climbTime) / (mode.mode == MissileMode.Chuva ? 0.25f : 0.5f)) * (mode.mode == MissileMode.Chuva ? 2f : 1f);
            direction = Vector3.RotateTowards(direction, toTarget.normalized, turn * Mathf.Deg2Rad * dt, 0f);
            speed = Mathf.Min(topSpeed, speed + accel * dt);

            Vector3 step = direction * (speed * dt);
            bool arrived = toTarget.magnitude <= step.magnitude + 0.8f;
            if (mode.mode == MissileMode.Fragmentacao && !fragment && age > 0.35f && toTarget.magnitude < 16f)
            {
                Split();
                return;
            }
            bool hitWorld = age > 0.3f + climbTime && Physics.Raycast(transform.position, direction, step.magnitude, worldMask, QueryTriggerInteraction.Ignore);
            if (arrived || hitWorld || age > life)
            {
                Explode();
                return;
            }
            transform.SetPositionAndRotation(transform.position + step, Quaternion.LookRotation(direction));
        }

        // Abre em cinco, um para cada inimigo perto do alvo.
        private void Split()
        {
            TesteAssets assets = TesteAssets.Instance;
            Vector3 point = transform.position;
            assets.Vfx(assets.impact, point, Quaternion.identity, 2f, 0.8f);
            System.Collections.Generic.List<Enemy> near = Enemy.Active.FindAll(enemy => (enemy.Center - lastTargetPoint).sqrMagnitude < 22f * 22f);
            near.Sort((a, b) => (a.Center - lastTargetPoint).sqrMagnitude.CompareTo((b.Center - lastTargetPoint).sqrMagnitude));
            for (int i = 0; i < Fragments; i++)
            {
                Enemy prey = near.Count > 0 ? near[i % near.Count] : null;
                Vector3 way = (direction + Random.insideUnitSphere * 1.1f).normalized;
                HomingMissile piece = assets.Get(assets.missile, point, Quaternion.LookRotation(way));
                piece.Launch(prey, way, damage / mode.damage / Fragments, radius / (blastRadius * mode.area * RunStats.BlastRadius), mode, true);
                if (prey == null) piece.lastTargetPoint = lastTargetPoint + Random.insideUnitSphere * 8f;
            }
            assets.Release(assets.missile.gameObject, gameObject);
        }

        private void Explode()
        {
            TesteAssets assets = TesteAssets.Instance;
            Vector3 point = transform.position;
            assets.Vfx(assets.explosionBig, point, Quaternion.identity, radius / 7f, 2f);
            HordeVfx.Play(HordeVfx.Instance.blast, point, radius, 1f); // mostra o tamanho da área
            assets.PlayExplosion(point, 0.6f);
            assets.Scorch(point, worldMask);
            CameraFeel.Instance.ShakeAt(point, 0.45f, 60f);

            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.Active.Count) continue; // uma morte pode levar outras junto
                Enemy enemy = Enemy.Active[i];
                float distance = Vector3.Distance(enemy.Center, point);
                if (distance > radius + enemy.Radius) continue;
                // Plasma: um quarto do dano na explosão e o resto na esfera.
                float amount = (enemy == target ? damage : damage * splashDamage) * (mode.mode == MissileMode.Plasma ? 0.25f : 1f);
                enemy.TakeDamage(amount, point, DamageSource.Missil);
                if (mode.mode == MissileMode.Supressao && enemy.IsAlive) enemy.Stun(2.5f);
            }
            SupplyContainer.Blast(point, radius);
            if (mode.mode == MissileMode.Plasma) PlasmaCloud.Create(point, radius * 0.8f, damage * 0.75f);
            if (mode.mode == MissileMode.Supressao) HordeVfx.Play(HordeVfx.Instance.arcHit, point, 4f, 0.4f);
            assets.Release(assets.missile.gameObject, gameObject);
        }
    }
}
