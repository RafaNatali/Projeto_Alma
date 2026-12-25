using System;
using UnityEngine;

namespace TesteFPS
{
    // Protocolos que reagem a alguma coisa: um abate, um pouso, um dash.
    // Os que só mudam um número estão no RunProgress; os que mudam o dano de um golpe, em ModifyDamage.
    public class Protocols : MonoBehaviour
    {
        [SerializeField] private RunProgress progress;
        [SerializeField] private SoulOrbs souls;
        [SerializeField] private PlayerWeapons weapons;

        [Header("Pouso pesado")]
        [SerializeField] private float landingDamage = 30f;
        [SerializeField] private float landingRadius = 5f;
        [Header("Corrente: abates em sequência aceleram as armas")]
        [SerializeField] private int chainKills = 15;
        [SerializeField] private float chainWindow = 3f;
        [SerializeField] private float chainTime = 5f;
        [SerializeField] private float chainBonus = 0.2f;
        [Header("Dash de choque")]
        [SerializeField] private float dashDamage = 60f;
        [SerializeField] private float dashRadius = 4f;
        [Header("Colheita: pulso a cada tantas almas")]
        [SerializeField] private int harvestSouls = 100;
        [SerializeField] private float harvestDamage = 150f;
        [SerializeField] private float harvestRadius = 15f;
        [Tooltip("Na luta final não há almas: o pulso vem por tempo (s).")]
        [SerializeField] private float harvestFinalInterval = 20f;

        private static Protocols instance;
        private readonly float[] killTimes = new float[64];
        private int killIndex;
        private float chainUntil;
        private int harvested;
        private float finalTimer;

        // Multiplica o intervalo dos tiros enquanto a Corrente está ativa.
        public static float IntervalScale => instance != null && Time.time < instance.chainUntil ? 1f / (1f + instance.chainBonus) : 1f;

        private void Awake() => instance = this;

        // No Start, porque o Player só existe depois do Awake dele.
        private void Start()
        {
            Enemy.OnAnyDamaged += Enemy_Damaged;
            souls.OnCollected += Souls_Collected;
            Player.Instance.OnLanded += Player_Landed;
            Player.Instance.OnDashExecuted += Player_Dash;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            Enemy.OnAnyDamaged -= Enemy_Damaged;
            souls.OnCollected -= Souls_Collected;
            if (Player.Instance == null) return;
            Player.Instance.OnLanded -= Player_Landed;
            Player.Instance.OnDashExecuted -= Player_Dash;
        }

        // Todo golpe do jogador passa por aqui durante um contrato.
        public static float ModifyDamage(Enemy enemy, float amount, DamageSource source, ref bool critical)
        {
            if (instance == null || source == DamageSource.Inimigo) return amount;
            RunProgress build = instance.progress;
            // Óptica: rifle e módulos. O tiro na cabeça já é crítico e não dobra.
            if (!critical && source != DamageSource.Missil && UnityEngine.Random.value < RunStats.CritChance)
            {
                critical = true;
                amount *= 1.5f;
            }
            if (enemy.HealthNormalized >= 0.999f && build.Has(UpgradeKind.PrimeiroGolpe)) amount *= 1.4f;
            if (PlayerEnergy.Instance.Normalized > 0.8f && build.Has(UpgradeKind.Reserva)) amount *= 1.1f;
            if (PowerupEffects.Instance != null) amount *= PowerupEffects.Instance.Adrenaline;
            return LoadoutPerks.ModifyDamage(enemy, amount);
        }

        private void Enemy_Damaged(EnemyHit hit)
        {
            if (!hit.died) return;
            if (progress.Has(UpgradeKind.Sangria)) weapons.ReduceHeat(0.01f);
            if (RunStats.Swarm && hit.fromMissile) PlayerEnergy.Instance.Add(3f);
            if (!progress.Has(UpgradeKind.Corrente)) return;
            // O abate de "chainKills" atrás foi há pouco tempo? Então houve uma sequência.
            killTimes[killIndex % killTimes.Length] = Time.time;
            int first = killIndex - (chainKills - 1);
            killIndex++;
            if (first >= 0 && Time.time - killTimes[first % killTimes.Length] <= chainWindow) chainUntil = Time.time + chainTime;
        }

        private void Souls_Collected(int value)
        {
            if (!progress.Has(UpgradeKind.Colheita)) return;
            harvested += value;
            if (harvested < harvestSouls) return;
            harvested -= harvestSouls;
            Pulse();
        }

        private void Update()
        {
            if (!RunController.Instance.IsFinalBoss || RunController.IsSafe || PlayerHealth.IsDead || !progress.Has(UpgradeKind.Colheita)) return;
            finalTimer += Time.deltaTime;
            if (finalTimer < harvestFinalInterval) return;
            finalTimer = 0f;
            Pulse();
        }

        private void Pulse() => Burst(harvestRadius, harvestDamage, 2.4f);

        private void Player_Landed(object sender, float fallSpeed)
        {
            if (fallSpeed > 6f && progress.Has(UpgradeKind.PousoPesado)) Burst(landingRadius, landingDamage, 1f);
        }

        private void Player_Dash(object sender, EventArgs e)
        {
            if (ZeroGravity.Active && progress.Has(UpgradeKind.PousoPesado)) Burst(landingRadius, landingDamage, 1f); // sem chão, vale no dash
            if (!progress.Has(UpgradeKind.DashDeChoque)) return;
            Vector3 center = Player.Instance.transform.position + Vector3.up * 1.6f;
            foreach (Enemy enemy in Enemy.Active)
                if ((enemy.Center - center).sqrMagnitude < dashRadius * dashRadius * 2f) enemy.Push((enemy.Center - center).normalized * 14f);
            Burst(dashRadius, dashDamage, 0.9f);
        }

        public static void Burst(float radius, float damage, float size)
        {
            Vector3 center = Player.Instance.transform.position + Vector3.up;
            HordeVfx.Play(HordeVfx.Instance.pulse, center + Vector3.down * 0.7f, radius, 0.6f);
            TesteAssets.Instance.PlayExplosion(center, 0.35f + size * 0.15f);
            CameraFeel.Instance.Shake(0.15f * size);
            WeaponModule.Blast(center, radius, damage * RunStats.Damage, DamageSource.Protocolo);
        }
    }
}
