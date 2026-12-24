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

        public void Launch(Enemy newTarget, Vector3 startDirection, float hitDamage, float areaScale = 1f)
        {
            target = newTarget;
            lastTargetPoint = target != null ? target.Center : transform.position + startDirection * 40f;
            direction = startDirection;
            damage = hitDamage;
            radius = blastRadius * areaScale * RunStats.BlastRadius;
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
            float turn = turnRate * Mathf.Clamp01((age - 0.12f) / 0.5f);
            direction = Vector3.RotateTowards(direction, toTarget.normalized, turn * Mathf.Deg2Rad * dt, 0f);
            speed = Mathf.Min(topSpeed, speed + accel * dt);

            Vector3 step = direction * (speed * dt);
            bool arrived = toTarget.magnitude <= step.magnitude + 0.8f;
            bool hitWorld = age > 0.3f && Physics.Raycast(transform.position, direction, step.magnitude, worldMask, QueryTriggerInteraction.Ignore);
            if (arrived || hitWorld || age > life)
            {
                Explode();
                return;
            }
            transform.SetPositionAndRotation(transform.position + step, Quaternion.LookRotation(direction));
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
                Enemy enemy = Enemy.Active[i];
                float distance = Vector3.Distance(enemy.Center, point);
                if (distance > radius + enemy.Radius) continue;
                enemy.TakeDamage(enemy == target ? damage : damage * splashDamage, point, DamageSource.Missil);
            }
            SupplyContainer.Blast(point, radius);
            assets.Release(assets.missile.gameObject, gameObject);
        }
    }
}
