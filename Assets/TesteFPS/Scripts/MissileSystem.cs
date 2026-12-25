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
        public event Action OnLaunched;      // começo da salva
        public event Action OnMissileFired;  // cada míssil
        public event Action OnNotReady;      // apertou durante a recarga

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
        [SerializeField] private int maxLocksPerEnemy = 2;

        [Header("Disparo")]
        [SerializeField] private float launchInterval = 0.07f;
        [Tooltip("Espera entre uma salva e outra (s).")]
        [SerializeField] private float cooldown = 6f;
        [Tooltip("Dano no alvo marcado. Quem está em volta leva parte dele.")]
        [SerializeField] private float damage = 110f;

        public readonly List<Enemy> Locks = new List<Enemy>();
        public bool IsLocking { get; private set; }
        public Enemy Candidate { get; private set; } // quem está sendo marcado agora
        public float LockInterval => lockInterval * RunStats.LockInterval;
        public float CandidateProgress => Mathf.Clamp01(lockTimer / LockInterval);
        public int MaxLocks => maxLocks + RunStats.ExtraLocks;
        public float LockRadius => lockRadius;
        public float Ready => cooldownTimer > 0f ? 1f - cooldownTimer / cooldownTotal : 1f; // 0 a 1
        public float CooldownLeft => cooldownTimer; // s

        private float cooldownTimer, cooldownTotal; // o total muda com a habilidade e as melhorias
        private MissileModes.Info mode;

        private void Awake() => mode = GameSession.InTraining ? MissileModes.All[0] : MissileModes.Chosen;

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
            if (cooldownTimer > 0f && !PlayerHealth.IsDead)
            {
                TesteAssets.Instance.Play2D(TesteAssets.Instance.denied, 0.5f, 0f);
                OnNotReady?.Invoke();
                return;
            }
            if (PlayerHealth.IsDead || PlayerEnergy.Instance.AffordableMissiles < 1)
            {
                PlayerEnergy.Instance.Deny();
                return;
            }
            IsLocking = true;
            lockTimer = 0f;
            Candidate = null;
            Locks.Clear();
        }

        private void MissileReleased(object sender, EventArgs e)
        {
            // Cartas e pause desligam os comandos, e isso não é soltar o botão: a marcação espera.
            if (!IsLocking || GameClock.IsStopped) return;
            IsLocking = false;
            Candidate = null;
            if (Locks.Count > 0) StartCoroutine(LaunchAll(Locks.ToArray()));
            Locks.Clear();
        }

        private void LateUpdate()
        {
            if (cooldownTimer > 0f)
            {
                cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
                if (cooldownTimer <= 0f) TesteAssets.Instance.Play2D(TesteAssets.Instance.weaponReady, 0.35f, 0f, 0.85f); // salva pronta
            }
            if (!IsLocking || GameClock.IsStopped) return;
            if (!gameInput.MissileHeld) // soltou enquanto o tempo estava parado
            {
                MissileReleased(this, EventArgs.Empty);
                return;
            }

            Locks.RemoveAll(enemy => enemy == null || !enemy.IsAlive);
            // Continua no mesmo inimigo enquanto ele servir. Se ele sair da área, o anel recomeça em outro.
            // Só marca o que a energia paga.
            if (Locks.Count >= Mathf.Min(MaxLocks, PlayerEnergy.Instance.AffordableMissiles)) Candidate = null;
            else if (!IsValid(Candidate))
            {
                Candidate = FindNext();
                lockTimer = 0f;
            }
            if (Candidate == null) return;

            lockTimer += Time.deltaTime;
            if (lockTimer < LockInterval) return;
            Locks.Add(Candidate);
            Candidate = null;
            // Sobe de tom a cada marca. A última possível tem som próprio.
            TesteAssets assets = TesteAssets.Instance;
            bool last = Locks.Count >= Mathf.Min(MaxLocks, PlayerEnergy.Instance.AffordableMissiles);
            assets.Play2D(last ? assets.locksFull : assets.lockTick, 0.7f, 0f, 1f + 0.04f * (Locks.Count - 1));
            CameraFeel.Instance.Rumble(0f, 0.2f, 0.03f);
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

        // Torpedo: todas as marcas viram um míssil só, no alvo com mais vida.
        private static Enemy[] Join(Enemy[] targets, out int count)
        {
            count = targets.Length;
            Enemy best = targets[0];
            foreach (Enemy enemy in targets) if (enemy.IsBoss && !best.IsBoss || enemy.IsBoss == best.IsBoss && enemy.HealthNormalized * enemy.BaseHealth > best.HealthNormalized * best.BaseHealth) best = enemy;
            return new[] { best };
        }

        private IEnumerator LaunchAll(Enemy[] targets)
        {
            cooldownTimer = cooldownTotal = cooldown * mode.cooldown * RunStats.MissileCooldown;
            OnLaunched?.Invoke();
            TesteAssets assets = TesteAssets.Instance;
            int joined = 1;
            if (mode.mode == MissileMode.Torpedo) targets = Join(targets, out joined);
            for (int i = 0; i < targets.Length; i++)
            {
                Transform pod = pods[i % pods.Length];
                Vector3 side = Player.Instance.transform.right * (i % 2 == 0 ? -1f : 1f);
                Vector3 dir = (Vector3.up * 1.1f + side * UnityEngine.Random.Range(0.4f, 1f) + Player.Instance.transform.forward * 0.5f).normalized;
                if (PlayerEnergy.Instance.AffordableMissiles < 1) break; // um dash no meio gastou o resto
                for (int n = 0; n < joined && PlayerEnergy.Instance.AffordableMissiles > 0; n++) PlayerEnergy.Instance.SpendMissile();
                if (mode.mode == MissileMode.Chuva) dir = (Vector3.up * 2.4f + side * UnityEngine.Random.Range(0.1f, 0.5f)).normalized;
                // Trava dupla: dois por marca. Enxame: cada um vira três mais fracos.
                int count = RunStats.MissilesPerLock * (RunStats.Swarm ? 3 : 1);
                float power = damage * RunStats.Damage * RunStats.MissileDamage * (RunStats.Swarm ? 0.45f : 1f) * joined;
                for (int n = 0; n < count; n++)
                {
                    Vector3 spread = n == 0 ? dir : (dir + UnityEngine.Random.insideUnitSphere * 0.7f).normalized;
                    HomingMissile missile = assets.Get(assets.missile, pod.position, Quaternion.LookRotation(spread));
                    missile.Launch(targets[i], spread, power, (RunStats.Swarm ? 0.65f : 1f) * Mathf.Lerp(1f, 1.35f, (joined - 1) / 7f), mode);
                }
                assets.Play2D(assets.missileLaunch, 0.7f, 0.03f, 1f + 0.03f * i);
                CameraFeel.Instance.Rumble(0.3f, 0.2f, 0.08f);
                OnMissileFired?.Invoke();
                CameraFeel.Instance.Shake(0.22f);
                yield return new WaitForSeconds(launchInterval);
            }
        }
    }
}
