using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Anel orbital: lâminas giram em volta do mecha. ÉGIDE: seis lâminas que também destroem balas.
    public class RingModule : WeaponModule
    {
        [Header("Anel")]
        [SerializeField] private GameObject bladePrefab;
        [Tooltip("Distância do mecha (m).")]
        [SerializeField] private float orbit = 5f;
        [SerializeField] private float bladeRadius = 1.3f;
        [Tooltip("Voltas por segundo.")]
        [SerializeField] private float turns = 0.55f;
        [SerializeField] private float height = 1.6f;
        [Tooltip("Tempo até a mesma vítima apanhar de novo (s).")]
        [SerializeField] private float hitGap = 0.5f;

        private readonly List<Transform> blades = new List<Transform>();
        private readonly Dictionary<Enemy, float> lastHits = new Dictionary<Enemy, float>();
        private float angle, lastSound;

        public override UpgradeKind Kind => UpgradeKind.Anel;
        private int BladeCount => Level <= 0 ? 0 : Evolved ? 6 : BladesAt(Level);
        private static int BladesAt(int level) => level <= 0 ? 0 : 2 + Steps(level);

        protected override void OnRefreshed()
        {
            while (blades.Count < BladeCount) blades.Add(Instantiate(bladePrefab, transform).transform);
            for (int i = 0; i < blades.Count; i++) blades[i].gameObject.SetActive(i < BladeCount);
        }

        protected override void Stop()
        {
            foreach (Transform blade in blades) blade.gameObject.SetActive(false);
        }

        protected override void Tick(float dt)
        {
            angle += 360f * turns / RunStats.FireInterval * dt;
            for (int i = 0; i < BladeCount; i++)
            {
                Vector3 side = Quaternion.Euler(0f, angle + i * 360f / BladeCount, 0f) * Vector3.forward;
                if (ZeroGravity.Active) side = Quaternion.Euler(angle * 0.21f, 0f, angle * 0.13f) * side; // o plano do anel gira: cobre em cima e embaixo
                blades[i].position = PlayerPoint + Vector3.up * height + side * Reach(orbit);
                blades[i].rotation = Quaternion.Euler(0f, angle * 5f, 0f);
                blades[i].localScale = Vector3.one * Area(1f);
            }
        }

        // A cada 0,05 s confere quem encostou em alguma lâmina.
        protected override float AttackInterval => 0.05f;

        protected override bool Attack()
        {
            float now = Time.time;
            float outer = Reach(orbit) + Area(bladeRadius) + 2.5f;
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.Active.Count) continue;
                Enemy enemy = Enemy.Active[i];
                Vector3 offset = enemy.Center - PlayerPoint;
                if (offset.x * offset.x + offset.z * offset.z > outer * outer || Mathf.Abs(offset.y - height) > (ZeroGravity.Active ? outer : 3.5f + enemy.Radius)) continue;
                if (lastHits.TryGetValue(enemy, out float last) && now - last < hitGap) continue;
                for (int blade = 0; blade < BladeCount; blade++)
                {
                    Vector3 distance = enemy.Center - blades[blade].position;
                    if (!ZeroGravity.Active) distance.y = 0f;
                    float reach = Area(bladeRadius) + enemy.Radius + (ZeroGravity.Active ? 1f : 0f);
                    if (distance.sqrMagnitude > reach * reach) continue;
                    lastHits[enemy] = now;
                    enemy.TakeDamage(Damage, blades[blade].position, DamageSource.Anel);
                    if (now - lastSound > 0.12f)
                    {
                        lastSound = now;
                        HordeSounds.Instance.ring.Play(blades[blade].position);
                    }
                    break;
                }
            }
            if (Evolved) foreach (Transform blade in BladesInUse()) Projectile.DestroyEnemyBullets(blade.position, Area(bladeRadius) + 0.8f);
            if (lastHits.Count > 600) lastHits.Clear(); // inimigos voltam do estoque: a lista não cresce para sempre
            return true;
        }

        private IEnumerable<Transform> BladesInUse()
        {
            for (int i = 0; i < BladeCount; i++) yield return blades[i];
        }

        public override string Preview(int level, float power, int nextLevel, float nextPower) =>
            base.Preview(level, power, nextLevel, nextPower) + "\n" + RunProgress.Change("Lâminas", BladesAt(level).ToString(), BladesAt(nextLevel).ToString());
    }
}
