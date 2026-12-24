using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Torreta de ombro: atira no inimigo mais próximo com linha livre.
    // SENTINELA: duas torretas, balas que atravessam e prioridade para quem vai atirar.
    public class AutoTurret : WeaponModule
    {
        [Header("Torreta")]
        [Tooltip("Modelos: o segundo só aparece na evolução.")]
        [SerializeField] private Transform[] models;
        [Tooltip("Ponta de cada modelo.")]
        [SerializeField] private Transform[] muzzles;
        [Tooltip("Ponto do ombro que elas acompanham.")]
        [SerializeField] private Transform mount;
        [Tooltip("Distância do ponto do ombro, no eixo do mecha (m). A segunda usa o outro lado.")]
        [SerializeField] private Vector3 mountOffset = new Vector3(0f, 0.35f, 0f);
        [SerializeField] private float range = 35f;
        [SerializeField] private float bulletSpeed = 110f;

        private const int MaxSightTests = 6; // por alvo, para não gastar raios demais
        private readonly List<Enemy> tested = new List<Enemy>();
        private Vector3 aimDirection = Vector3.forward;
        private int nextModel;

        public override UpgradeKind Kind => UpgradeKind.Torreta;
        private int ModelCount => Evolved ? models.Length : 1;

        public static int TargetsAt(int level) => level <= 0 ? 0 : 1 + Steps(level);

        protected override void OnRefreshed()
        {
            for (int i = 0; i < models.Length; i++) models[i].gameObject.SetActive(Level > 0 && i < ModelCount);
        }

        protected override void Stop()
        {
            foreach (Transform model in models) model.gameObject.SetActive(false);
        }

        protected override void Tick(float dt)
        {
            Quaternion body = Player.Instance.transform.rotation;
            Vector3 local = Quaternion.Inverse(body) * (mount.position - PlayerPoint);
            for (int i = 0; i < ModelCount; i++)
            {
                Vector3 side = i == 0 ? local : new Vector3(-local.x, local.y, local.z);
                models[i].position = PlayerPoint + body * (side + mountOffset);
                models[i].rotation = Quaternion.Slerp(models[i].rotation, Quaternion.LookRotation(aimDirection), 1f - Mathf.Exp(-18f * dt));
            }
        }

        protected override float AttackInterval => base.AttackInterval / ModelCount;

        protected override bool Attack()
        {
            tested.Clear();
            nextModel = (nextModel + 1) % ModelCount;
            for (int i = 0; i < TargetsAt(Level); i++)
            {
                Enemy enemy = FindTarget();
                if (enemy == null) return i > 0;
                Shoot(enemy, i == 0);
            }
            return true;
        }

        private Enemy FindTarget()
        {
            Vector3 eye = models[nextModel].position;
            for (int test = 0; test < MaxSightTests; test++)
            {
                Enemy best = null;
                float bestScore = Reach(range) * Reach(range);
                foreach (Enemy enemy in Enemy.Active)
                {
                    float score = (enemy.Center - eye).sqrMagnitude;
                    if (score >= Reach(range) * Reach(range)) continue;
                    if (Evolved && enemy.IsAboutToShoot) score *= 0.05f;
                    if (score >= bestScore || tested.Contains(enemy)) continue;
                    bestScore = score;
                    best = enemy;
                }
                if (best == null) return null;
                tested.Add(best);
                if (!Physics.Linecast(eye, best.Center, worldMask, QueryTriggerInteraction.Ignore)) return best;
            }
            return null;
        }

        private void Shoot(Enemy enemy, bool first)
        {
            Vector3 origin = muzzles[nextModel].position;
            Vector3 point = enemy.Center + enemy.Velocity * (Vector3.Distance(origin, enemy.Center) / bulletSpeed);
            Vector3 direction = (point - origin).normalized;
            if (first) aimDirection = direction;
            TesteAssets assets = TesteAssets.Instance;
            Projectile bullet = assets.Get(assets.playerBullet, origin, Quaternion.LookRotation(direction));
            bullet.Launch(assets.playerBullet, direction * bulletSpeed, Damage, Evolved ? 2 : 0, DamageSource.Torreta);
            if (first) HordeSounds.Instance.turret.Play(origin);
        }

        public override string Preview(int level, float power, int nextLevel, float nextPower) =>
            base.Preview(level, power, nextLevel, nextPower) + "\n" + RunProgress.Change("Alvos", TargetsAt(level).ToString(), TargetsAt(nextLevel).ToString());
    }
}
