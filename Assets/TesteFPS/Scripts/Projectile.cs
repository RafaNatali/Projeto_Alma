using UnityEngine;

namespace TesteFPS
{
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector3 point, bool fromMissile);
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
        private float timer;
        private float trailWidth = -1f;

        public void Launch(Projectile sourcePrefab, Vector3 startVelocity, float hitDamage)
        {
            prefab = sourcePrefab;
            velocity = startVelocity;
            damage = hitDamage;
            timer = life;
            if (trail == null) return;
            if (trailWidth < 0f) trailWidth = trail.widthMultiplier;
            trail.widthMultiplier = 0.02f;
            trail.Clear();
        }

        private void Update()
        {
            Vector3 step = velocity * Time.deltaTime;
            if (step.sqrMagnitude > 0f && Physics.SphereCast(transform.position, radius, velocity, out RaycastHit hit, step.magnitude, hitMask, QueryTriggerInteraction.Collide))
            {
                Hit(hit.collider, hit.point);
                return;
            }

            transform.position += step;
            // O rastro nasce fino e engorda nos primeiros metros. Senão, em 1ª pessoa, ele tampa a tela.
            if (trail != null) trail.widthMultiplier = Mathf.MoveTowards(trail.widthMultiplier, trailWidth, step.magnitude * trailWidth / 25f);
            timer -= Time.deltaTime;
            if (timer <= 0f) TesteAssets.Instance.Release(prefab.gameObject, gameObject);
        }

        private void Hit(Collider other, Vector3 point)
        {
            TesteAssets assets = TesteAssets.Instance;
            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target != null) target.TakeDamage(damage, point, false);
            if (impactVfx) assets.Vfx(assets.impact, point, Quaternion.LookRotation(-velocity), target != null ? 0.7f : 0.45f, 0.8f);
            assets.Release(prefab.gameObject, gameObject);
        }
    }
}
