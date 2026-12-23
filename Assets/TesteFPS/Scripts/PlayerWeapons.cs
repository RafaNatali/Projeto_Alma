using System;
using UnityEngine;

namespace TesteFPS
{
    [DefaultExecutionOrder(120)]
    public class PlayerWeapons : MonoBehaviour
    {
        public event Action<int> OnFired; // 0 = esquerda, 1 = direita

        [Header("Componentes")]
        [SerializeField] private GameInput gameInput;
        [SerializeField] private AimSystem aim;
        [SerializeField] private ThirdPersonCameraController look;
        [Tooltip("Ponta das armas no mecha: esquerda, direita.")]
        [SerializeField] private Transform[] tpsMuzzles;
        [Tooltip("Ponta das armas no cockpit: esquerda, direita.")]
        [SerializeField] private Transform[] fpsMuzzles;

        [Header("Arma")]
        [Tooltip("Tempo entre tiros (s).")]
        [SerializeField] private float fireInterval = 0.1f;
        [SerializeField] private float damage = 10f;
        [Tooltip("Velocidade da bala (m/s).")]
        [SerializeField] private float bulletSpeed = 150f;

        [Header("Dispersão (graus)")]
        [SerializeField] private float hipSpread = 1.2f;
        [SerializeField] private float aimSpread = 0.15f;
        [Tooltip("Quanto a dispersão cresce segurando o gatilho.")]
        [SerializeField] private float spreadBloom = 1f;

        [Header("Recoil (graus por tiro)")]
        [SerializeField] private float recoilPitch = 0.55f;
        [SerializeField] private float recoilYaw = 0.25f;

        public float BulletSpeed => bulletSpeed;
        public float Heat { get; private set; } // 0 a 1, usado pela retícula
        public float LastFireTime { get; private set; } = float.NegativeInfinity;

        private float cooldown;
        private int side;

        private void LateUpdate()
        {
            cooldown -= Time.deltaTime;
            bool firing = gameInput.FireHeld && !PlayerHealth.IsDead;
            Heat = Mathf.MoveTowards(Heat, firing ? 1f : 0f, Time.deltaTime / (firing ? 0.8f : 0.3f));
            if (!firing || cooldown > 0f) return;
            cooldown = fireInterval;
            Fire();
        }

        private void Fire()
        {
            side = 1 - side;
            bool firstPerson = ViewModeController.Instance.ShowsCockpit;
            Transform muzzle = (firstPerson ? fpsMuzzles : tpsMuzzles)[side];

            // Antecipação: mira onde o inimigo vai estar quando a bala chegar.
            Vector3 point = aim.AimPoint;
            point += aim.TargetVelocity * (Vector3.Distance(muzzle.position, point) / bulletSpeed);

            float spread = aim.IsAiming ? aimSpread : hipSpread + spreadBloom * Heat;
            Vector2 offset = UnityEngine.Random.insideUnitCircle * spread;
            Quaternion rotation = Quaternion.LookRotation(point - muzzle.position) * Quaternion.Euler(offset.y, offset.x, 0f);

            TesteAssets assets = TesteAssets.Instance;
            Projectile bullet = assets.Get(assets.playerBullet, muzzle.position, rotation);
            bullet.Launch(assets.playerBullet, rotation * Vector3.forward * bulletSpeed, damage);

            assets.Vfx(assets.muzzleFlash, muzzle.position, muzzle.rotation, firstPerson ? 0.06f : 0.5f, 0.25f, muzzle);
            assets.Play2D(assets.shot, 0.35f, 0.1f);

            float steady = aim.IsAiming ? 0.6f : 1f;
            look.AddRecoil(recoilPitch * steady, UnityEngine.Random.Range(-recoilYaw, recoilYaw) * steady);
            CameraFeel.Instance.Shake(0.09f);
            CameraFeel.Instance.FovPunch(0.015f);
            LastFireTime = Time.time;
            OnFired?.Invoke(side);
        }
    }
}
