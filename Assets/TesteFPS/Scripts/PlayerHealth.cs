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
        public event Action<float> OnHit;        // força do golpe, antes das reduções

        [SerializeField] private float maxHealth = 200f;
        [Tooltip("Depois deste tempo sem levar dano, a vida volta (s).")]
        [SerializeField] private float regenDelay = 5f;
        [SerializeField] private float regenPerSecond = 12f;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private PlayerWeapons weapons;

        public float HealthScale { private get; set; } = 1f; // Protocolo Margem de risco
        private float MaxHealth => (maxHealth + RunStats.ExtraHealth) * HealthScale;
        public float Normalized => Mathf.Clamp01(health / MaxHealth);
        public float Current => Mathf.Max(0f, health);

        public float Shield { get; set; }    // powerup Placa extra: absorve antes da vida
        public bool IsPhased { get; set; }   // powerup Blindagem de fase: nada acerta

        private const float ContactGap = 0.35f; // s
        private float health;
        private float protectedUntil = float.NegativeInfinity;
        private float lastContactTime = float.NegativeInfinity;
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
            if (!IsDead) health = Mathf.Min(health, MaxHealth);
            if (!IsDead) health = Mathf.Min(MaxHealth, health + RunStats.HealPerSecond * Time.deltaTime);
            if (!IsDead && Time.time - lastHitTime > regenDelay) health = Mathf.Min(MaxHealth, health + regenPerSecond * Time.deltaTime);
        }

        public void Heal(float amount)
        {
            if (!IsDead) health = Mathf.Min(MaxHealth, health + amount);
        }

        // Preço de atirar com a arma acima do limite. Não mata.
        public void Pay(float amount)
        {
            if (!IsDead) health = Mathf.Max(1f, health - amount);
        }

        // Encostada de inimigo. Num contrato, dez drones juntos não somam dez golpes no mesmo instante.
        public void TakeContact(float amount, Vector3 point)
        {
            if (RunController.IsRunning && Time.time - lastContactTime < ContactGap) return;
            if (MeleeCombat.IsGuarding) return; // no meio de um golpe corpo a corpo, encostar não machuca
            lastContactTime = Time.time;
            TakeDamage(amount, point, DamageSource.Contato);
        }

        public void TakeDamage(float amount, Vector3 point, DamageSource source)
        {
            if (IsDead || IsPhased || Time.time < protectedUntil || RunController.IsSafe) return;
            float force = amount;
            amount *= RunStats.DamageTaken * Threat.Now.damage;
            if (source != DamageSource.Rifle)
            {
                amount = LoadoutPerks.ModifyHurt(amount);
                if (amount <= 0f) return;
            }
            float absorbed = Mathf.Min(Shield, amount);
            Shield -= absorbed;
            health -= amount - absorbed;
            if (health <= 0f)
            {
                float grace = LoadoutPerks.TryReturn(); // peça lendária de Núcleo
                if (grace > 0f)
                {
                    health = 1f;
                    protectedUntil = Time.time + grace;
                }
                else if (PowerupEffects.Instance != null && PowerupEffects.Instance.UseSpareBody()) // powerup Corpo reserva
                {
                    health = MaxHealth * 0.5f;
                    protectedUntil = Time.time + 3f;
                }
            }
            lastHitTime = Time.time;
            TesteAssets.Instance.PlayImportant(TesteAssets.Instance.playerHurt, 0.6f);
            CameraFeel.Instance.Shake(0.6f);
            CameraFeel.Instance.Rumble(0.6f, 0.5f, 0.18f);
            OnDamaged?.Invoke(point);
            OnHit?.Invoke(force);
            if (IsDead) StartCoroutine(Restart());
        }

        private IEnumerator Restart()
        {
            TesteAssets assets = TesteAssets.Instance;
            assets.Play2D(assets.gameOverJingle, 0.8f, 0f);
            assets.Vfx(assets.explosionBig, transform.position + Vector3.up * 1.6f, Quaternion.identity, 1.5f, 2f);
            CameraFeel.Instance.Shake(1.2f);
            Player.Instance.enabled = false; // sem controle enquanto está destruído
            if (RunController.IsRunning) yield break; // num contrato, quem decide o que vem depois é o RunController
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
