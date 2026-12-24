using UnityEngine;

namespace TesteFPS
{
    // Fica longe e bombardeia: um círculo aparece no chão e a bomba cai nele.
    public class ArtilleryEnemy : GroundEnemy
    {
        [Header("Bombardeio")]
        [SerializeField] private float reload = 6f;
        [SerializeField] private float warning = 1.3f;
        [SerializeField] private float strikeRadius = 4f;
        [SerializeField] private float strikeDamage = 20f;
        [SerializeField] private float range = 70f;
        private float timer;

        protected override void OnSpawned()
        {
            base.OnSpawned();
            timer = reload * Random.Range(0.5f, 1f);
        }

        protected override Vector3 Wanted(Vector3 forward, float distance)
        {
            if (distance < keepDistance * 0.6f) return forward * -speed;
            return base.Wanted(forward, distance);
        }

        protected override void Attack(float distance, float dt)
        {
            timer -= dt;
            if (timer > 0f || distance > range || PlayerHealth.IsDead) return;
            timer = reload;
            // Mira um pouco à frente do movimento: ficar parado ou correr reto são os dois piores planos.
            Vector3 lead = new Vector3(Player.Instance.Velocity.x, 0f, Player.Instance.Velocity.z) * (warning * 0.5f);
            DangerMark.Strike(Player.Instance.transform.position + lead, strikeRadius, warning, strikeDamage);
            HordeSounds.Instance.artilleryShot.Play(Center);
            TesteAssets assets = TesteAssets.Instance;
            assets.Vfx(assets.muzzleFlash, Center + Vector3.up * 1.2f, Quaternion.LookRotation(Vector3.up), 1.6f, 0.15f);
        }
    }
}
