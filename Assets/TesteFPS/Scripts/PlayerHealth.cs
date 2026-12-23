using System;
using System.Collections;
using UnityEngine;

namespace TesteFPS
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        public static PlayerHealth Instance { get; private set; }
        public static bool IsDead => Instance != null && Instance.health <= 0f;

        public event Action<Vector3> OnDamaged; // de onde veio

        [SerializeField] private float maxHealth = 200f;
        [Tooltip("Depois deste tempo sem levar dano, a vida volta (s).")]
        [SerializeField] private float regenDelay = 5f;
        [SerializeField] private float regenPerSecond = 12f;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private PlayerWeapons weapons;

        public float Normalized => Mathf.Clamp01(health / maxHealth);

        private float health;
        private float lastHitTime = float.NegativeInfinity;

        private void Awake()
        {
            Instance = this;
            health = maxHealth;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsDead && Time.time - lastHitTime > regenDelay) health = Mathf.Min(maxHealth, health + regenPerSecond * Time.deltaTime);
        }

        public void TakeDamage(float amount, Vector3 point, bool fromMissile)
        {
            if (IsDead) return;
            health -= amount;
            lastHitTime = Time.time;
            TesteAssets.Instance.PlayImportant(TesteAssets.Instance.playerHurt, 0.8f);
            TesteAssets.Instance.Duck();
            CameraFeel.Instance.Shake(0.6f);
            CameraFeel.Instance.PunchFrom(point);
            CameraFeel.Instance.Rumble(0.6f, 0.5f, 0.18f);
            OnDamaged?.Invoke(point);
            if (IsDead) StartCoroutine(Restart());
        }

        private IEnumerator Restart()
        {
            TesteAssets assets = TesteAssets.Instance;
            assets.Play2D(assets.gameOverJingle, 0.8f, 0f);
            assets.Vfx(assets.explosionBig, transform.position + Vector3.up * 1.6f, Quaternion.identity, 1.5f, 2f);
            CameraFeel.Instance.Shake(1.2f);
            Player.Instance.enabled = false; // sem controle enquanto está destruído
            yield return new WaitForSeconds(3f);
            Player.Instance.enabled = true;
            spawner.SetCombat(false);
            spawner.ClearAll();
            health = maxHealth;
            PlayerEnergy.Instance.Refill();
            weapons.CoolDown();
        }
    }
}
