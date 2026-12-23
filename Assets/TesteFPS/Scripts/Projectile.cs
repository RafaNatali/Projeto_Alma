using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Quem causou o dano. Do Torreta em diante são armas que atiram sozinhas.
    public enum DamageSource { Rifle, Missil, Inimigo, Contato, Torreta }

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
        private float trailWidth = -1f;
        private int pierce; // quantos inimigos ainda atravessa
        private readonly List<IDamageable> pierced = new List<IDamageable>();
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
            if (trail == null) return;
            if (trailWidth < 0f) trailWidth = trail.widthMultiplier;
            trail.widthMultiplier = 0.02f;
            trail.Clear();
        }

        private void Update()
        {
            Vector3 step = velocity * Time.deltaTime;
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
            if (trail != null) trail.widthMultiplier = Mathf.MoveTowards(trail.widthMultiplier, trailWidth, step.magnitude * trailWidth / 25f);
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
                target.TakeDamage(damage, hits[i].point, source);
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
            if (target != null) target.TakeDamage(damage, point, source);
            if (impactVfx) assets.Vfx(assets.impact, point, Quaternion.LookRotation(-velocity), target != null ? 0.7f : 0.45f, 0.8f);
            assets.Release(prefab.gameObject, gameObject);
        }
    }
}
