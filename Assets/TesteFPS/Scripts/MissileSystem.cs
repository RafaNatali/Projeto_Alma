using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Segure para marcar inimigos, solte para disparar.
    [DefaultExecutionOrder(115)]
    public class MissileSystem : MonoBehaviour
    {
        public event Action OnLaunched;

        [Header("Componentes")]
        [SerializeField] private GameInput gameInput;
        [SerializeField] private AimSystem aim;
        [Tooltip("De onde saem no mecha: esquerda, direita.")]
        [SerializeField] private Transform[] pods;

        [Header("Marcação")]
        [SerializeField] private int maxLocks = 8;
        [Tooltip("Tempo para completar cada marca (s).")]
        [SerializeField] private float lockInterval = 0.15f;
        [Tooltip("Área de marcação, em fração da altura da tela.")]
        [SerializeField] private float lockRadius = 0.38f;
        [SerializeField] private float lockRadiusFps = 0.285f;
        [SerializeField] private int maxLocksPerEnemy = 2;

        [Header("Disparo")]
        [SerializeField] private float launchInterval = 0.07f;
        [SerializeField] private float cooldown = 2.5f;
        [SerializeField] private float damage = 45f;

        public readonly List<Enemy> Locks = new List<Enemy>();
        public bool IsLocking { get; private set; }
        public Enemy Candidate { get; private set; } // quem está sendo marcado agora
        public float CandidateProgress => Mathf.Clamp01(lockTimer / lockInterval);
        public int MaxLocks => maxLocks;
        public float LockRadius => Mathf.Lerp(lockRadius, lockRadiusFps, aim.FirstPersonBlend);
        public float Ready => 1f - Mathf.Clamp01(cooldownTimer / cooldown);

        private float cooldownTimer;
        private float lockTimer;

        private void OnEnable()
        {
            gameInput.OnMissilePressed += MissilePressed;
            gameInput.OnMissileReleased += MissileReleased;
        }

        private void OnDisable()
        {
            gameInput.OnMissilePressed -= MissilePressed;
            gameInput.OnMissileReleased -= MissileReleased;
        }

        private void MissilePressed(object sender, EventArgs e)
        {
            if (cooldownTimer > 0f || PlayerHealth.IsDead)
            {
                TesteAssets.Instance.Play2D(TesteAssets.Instance.denied, 0.5f);
                return;
            }
            IsLocking = true;
            lockTimer = 0f;
            Candidate = null;
            Locks.Clear();
        }

        private void MissileReleased(object sender, EventArgs e)
        {
            if (!IsLocking) return;
            IsLocking = false;
            Candidate = null;
            if (Locks.Count > 0) StartCoroutine(LaunchAll(Locks.ToArray()));
            Locks.Clear();
        }

        private void LateUpdate()
        {
            cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
            if (!IsLocking) return;

            Locks.RemoveAll(enemy => enemy == null || !enemy.IsAlive);
            // Continua no mesmo inimigo enquanto ele servir. Se ele sair da área, o anel recomeça em outro.
            if (Locks.Count >= maxLocks) Candidate = null;
            else if (!IsValid(Candidate))
            {
                Candidate = FindNext();
                lockTimer = 0f;
            }
            if (Candidate == null) return;

            lockTimer += Time.deltaTime;
            if (lockTimer < lockInterval) return;
            Locks.Add(Candidate);
            Candidate = null;
            TesteAssets.Instance.Play2D(TesteAssets.Instance.lockTick, 0.7f, 0f);
        }

        private bool IsValid(Enemy enemy)
        {
            return enemy != null && enemy.IsAlive && CountLocks(enemy) < maxLocksPerEnemy
                && aim.ScreenOffset(enemy.Center).magnitude <= LockRadius && aim.CanLock(enemy);
        }

        // Primeiro quem ainda não tem marca; depois quem tem menos. Empate: o mais perto do centro.
        private Enemy FindNext()
        {
            Enemy best = null;
            float bestScore = float.MaxValue;
            foreach (Enemy enemy in Enemy.Active)
            {
                float score = CountLocks(enemy) * 10f + aim.ScreenOffset(enemy.Center).magnitude;
                if (score < bestScore && IsValid(enemy))
                {
                    bestScore = score;
                    best = enemy;
                }
            }
            return best;
        }

        public int CountLocks(Enemy enemy)
        {
            int count = 0;
            foreach (Enemy locked in Locks) if (locked == enemy) count++;
            return count;
        }

        private IEnumerator LaunchAll(Enemy[] targets)
        {
            cooldownTimer = cooldown;
            OnLaunched?.Invoke();
            TesteAssets assets = TesteAssets.Instance;
            for (int i = 0; i < targets.Length; i++)
            {
                Transform pod = pods[i % pods.Length];
                Vector3 side = Player.Instance.transform.right * (i % 2 == 0 ? -1f : 1f);
                Vector3 dir = (Vector3.up * 1.1f + side * UnityEngine.Random.Range(0.4f, 1f) + Player.Instance.transform.forward * 0.5f).normalized;
                HomingMissile missile = assets.Get(assets.missile, pod.position, Quaternion.LookRotation(dir));
                missile.Launch(targets[i], dir, damage);
                assets.Play2D(assets.missileLaunch, 0.45f);
                CameraFeel.Instance.Shake(0.22f);
                yield return new WaitForSeconds(launchInterval);
            }
        }
    }
}
