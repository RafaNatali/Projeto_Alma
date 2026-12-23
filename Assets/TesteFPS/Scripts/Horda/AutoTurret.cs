using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Torreta de ombro: atira sozinha no inimigo mais próximo com linha livre. Não gasta energia nem esquenta.
    public class AutoTurret : MonoBehaviour
    {
        [SerializeField] private RunProgress progress;
        [Tooltip("Modelo da torreta. Aparece quando o upgrade é escolhido.")]
        [SerializeField] private Transform model;
        [SerializeField] private Transform muzzle;
        [Tooltip("Ponto do ombro que ela acompanha.")]
        [SerializeField] private Transform mount;
        [Tooltip("Distância do ponto do ombro, no eixo do mecha (m).")]
        [SerializeField] private Vector3 mountOffset = new Vector3(0f, 0.35f, 0f);
        [SerializeField] private float interval = 0.5f;
        [SerializeField] private float range = 35f;
        [SerializeField] private float bulletSpeed = 110f;
        [SerializeField] private LayerMask worldMask = 65; // Default + Ground

        private const int MaxSightTests = 6; // por alvo, para não gastar raios demais
        private readonly List<Enemy> tested = new List<Enemy>();
        private float timer;
        private Vector3 aimDirection;

        // "power" é a força somada das cartas: com cartas comuns, é igual ao nível.
        public static float DamageAt(float power) => power <= 0f ? 0f : 4f + 4f * power;
        public static int TargetsAt(int level) => level <= 0 ? 0 : level >= 5 ? 3 : level >= 3 ? 2 : 1;

        private void Start() => aimDirection = transform.forward;

        private void LateUpdate()
        {
            RunProgress.Owned owned = progress.Find(UpgradeKind.Torreta);
            bool show = owned != null && !PlayerHealth.IsDead;
            if (model.gameObject.activeSelf != show) model.gameObject.SetActive(show);
            if (!show) return;

            model.position = mount.position + Player.Instance.transform.rotation * mountOffset;
            model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(aimDirection), 1f - Mathf.Exp(-18f * Time.deltaTime));
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = interval * RunStats.FireInterval;

            tested.Clear();
            for (int i = 0; i < TargetsAt(owned.level); i++)
            {
                Enemy enemy = FindTarget();
                if (enemy == null)
                {
                    if (i == 0) timer = 0.1f; // sem alvo: procura de novo logo
                    break;
                }
                Shoot(enemy, DamageAt(owned.power) * RunStats.Damage, i == 0);
            }
        }

        private Enemy FindTarget()
        {
            for (int test = 0; test < MaxSightTests; test++)
            {
                Enemy best = null;
                float bestDistance = range * range;
                foreach (Enemy enemy in Enemy.Active)
                {
                    float distance = (enemy.Center - model.position).sqrMagnitude;
                    if (distance >= bestDistance || tested.Contains(enemy)) continue;
                    bestDistance = distance;
                    best = enemy;
                }
                if (best == null) return null;
                tested.Add(best);
                if (!Physics.Linecast(model.position, best.Center, worldMask, QueryTriggerInteraction.Ignore)) return best;
            }
            return null;
        }

        private void Shoot(Enemy enemy, float damage, bool first)
        {
            Vector3 origin = muzzle.position;
            Vector3 point = enemy.Center + enemy.Velocity * (Vector3.Distance(origin, enemy.Center) / bulletSpeed);
            Vector3 direction = (point - origin).normalized;
            if (first) aimDirection = direction;
            TesteAssets assets = TesteAssets.Instance;
            Projectile bullet = assets.Get(assets.playerBullet, origin, Quaternion.LookRotation(direction));
            bullet.Launch(assets.playerBullet, direction * bulletSpeed, damage, 0, DamageSource.Torreta);
            if (first) assets.Play3D(assets.enemyShot, origin, 0.16f);
        }
    }
}
