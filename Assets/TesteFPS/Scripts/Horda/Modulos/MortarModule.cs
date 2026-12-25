using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Morteiro: cai no grupo mais cheio. BARRAGEM: oito bombas em linha à frente do mecha.
    public class MortarModule : WeaponModule
    {
        [Header("Morteiro")]
        [SerializeField] private float range = 40f;
        [SerializeField] private float radius = 4f;
        [Tooltip("Tempo da bomba no ar (s).")]
        [SerializeField] private float flightTime = 0.9f;
        [Tooltip("Altura do arco (m).")]
        [SerializeField] private float arc = 14f;
        [Tooltip("Modelo da bomba.")]
        [SerializeField] private GameObject shellPrefab;
        [SerializeField] private int barrageShells = 8;
        [Tooltip("Distância entre as bombas da Barragem (m).")]
        [SerializeField] private float barrageStep = 4.5f;

        private class Shell
        {
            public GameObject view;
            public Vector3 from, to;
            public float time;
            public float damage;
        }

        private readonly List<Shell> shells = new List<Shell>();
        private readonly List<Vector3> chosen = new List<Vector3>();

        public override UpgradeKind Kind => UpgradeKind.Morteiro;
        private static int ShellsAt(int level) => level <= 0 ? 0 : 1 + Steps(level);

        protected override bool Attack()
        {
            if (Evolved) return Barrage();
            chosen.Clear();
            for (int i = 0; i < ShellsAt(Level); i++)
            {
                if (!FindCrowd(out Vector3 point)) return i > 0;
                chosen.Add(point);
                Launch(point, i * 0.12f);
            }
            return true;
        }

        private bool Barrage()
        {
            if (Nearest(PlayerPoint, Reach(range)) == null) return false;
            Vector3 forward = Camera.main.transform.forward;
            if (!ZeroGravity.Active) forward.y = 0f;
            forward.Normalize();
            for (int i = 0; i < barrageShells; i++) Launch(PlayerPoint + forward * (7f + i * barrageStep), i * 0.08f);
            return true;
        }

        // Testa até 24 inimigos espalhados pela lista e fica com o que tem mais vizinhos.
        private bool FindCrowd(out Vector3 point)
        {
            point = Vector3.zero;
            int best = 0, count = Enemy.Active.Count;
            int step = Mathf.Max(1, count / 24);
            for (int i = Random.Range(0, step); i < count; i += step)
            {
                Vector3 center = Enemy.Active[i].Center;
                if ((center - PlayerPoint).sqrMagnitude > Reach(range) * Reach(range) || IsTaken(center)) continue;
                int near = Enemy.Active[i].IsBoss ? 6 : 1;
                foreach (Enemy other in Enemy.Active) if ((other.Center - center).sqrMagnitude < Area(radius) * Area(radius)) near++;
                if (near <= best) continue;
                best = near;
                point = center + Enemy.Active[i].Velocity * flightTime;
            }
            return best > 0;
        }

        private bool IsTaken(Vector3 point)
        {
            foreach (Vector3 other in chosen) if ((other - point).sqrMagnitude < Area(radius) * Area(radius)) return true;
            return false;
        }

        private void Launch(Vector3 target, float delay)
        {
            if (!ZeroGravity.Active && Physics.Raycast(target + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 30f, worldMask, QueryTriggerInteraction.Ignore)) target = hit.point;
            Vector3 from = PlayerPoint + Vector3.up * 3f;
            TesteAssets assets = TesteAssets.Instance;
            shells.Add(new Shell { view = assets.Get(shellPrefab, from, Quaternion.identity), from = from, to = target, time = -delay, damage = Damage });
            if (delay <= 0f) HordeSounds.Instance.mortarShot.Play(from);
        }

        protected override void Tick(float dt)
        {
            for (int i = shells.Count - 1; i >= 0; i--)
            {
                Shell shell = shells[i];
                shell.time += dt;
                float t = Mathf.Clamp01(shell.time / flightTime);
                Vector3 position = Vector3.Lerp(shell.from, shell.to, t) + Vector3.up * ((ZeroGravity.Active ? 1f : 4f) * arc * t * (1f - t)); // sem gravidade quase não faz curva
                Vector3 direction = position - shell.view.transform.position;
                shell.view.transform.position = position;
                if (direction.sqrMagnitude > 0.0001f) shell.view.transform.rotation = Quaternion.LookRotation(direction);
                if (t < 1f) continue;
                shells.RemoveAt(i);
                TesteAssets assets = TesteAssets.Instance;
                assets.Release(shellPrefab, shell.view);
                HordeVfx.Play(HordeVfx.Instance.blast, shell.to + Vector3.up * 0.8f, Area(radius), 1f);
                HordeSounds.Instance.mortarBlast.Play(shell.to);
                assets.Scorch(shell.to, worldMask);
                CameraFeel.Instance.ShakeAt(shell.to, 0.25f, 45f);
                Blast(shell.to + Vector3.up, Area(radius), shell.damage, DamageSource.Morteiro);
            }
        }

        protected override void Stop()
        {
            foreach (Shell shell in shells) TesteAssets.Instance.Release(shellPrefab, shell.view);
            shells.Clear();
        }

        public override string Preview(int level, float power, int nextLevel, float nextPower) =>
            base.Preview(level, power, nextLevel, nextPower) + "\n" + RunProgress.Change("Bombas", ShellsAt(level).ToString(), ShellsAt(nextLevel).ToString());
    }
}
