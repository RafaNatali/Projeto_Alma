using UnityEngine;

namespace TesteFPS
{
    // Estilo Armored Core. Sem mirar: círculo grande, trava sozinho em quem está dentro.
    // Mirando: círculo pequeno, mira manual com assistência. Roda depois do Cinemachine Brain.
    [DefaultExecutionOrder(110)]
    public class AimSystem : MonoBehaviour
    {
        [Header("Componentes")]
        [SerializeField] private GameInput gameInput;
        [SerializeField] private ThirdPersonCameraController look;

        [Header("Círculo (fração da altura da tela)")]
        [Tooltip("Área da mira automática em 3ª pessoa.")]
        [SerializeField] private float hipRadius = 0.2f;
        [Tooltip("Em 1ª pessoa o FOV é maior: o mesmo círculo pegaria um ângulo quase duas vezes mais largo.")]
        [SerializeField] private float hipRadiusFps = 0.125f;
        [SerializeField] private float aimRadius = 0.045f;

        [Header("Alvo")]
        [SerializeField] private float lockRange = 110f;
        [SerializeField] private LayerMask worldMask = 1;
        [SerializeField] private LayerMask enemyMask;

        [Header("Mira automática")]
        [Tooltip("Rapidez com que a mira alcança o alvo. Menor = mais atraso e mais tiros perdidos.")]
        [SerializeField] private float trackingRate = 25f;

        [Tooltip("Tempo com o alvo no círculo até a trava fechar (s). Antes disso os tiros espalham mais.")]
        [SerializeField] private float lockTime = 0.3f;

        [Header("Som da trava")]
        [Tooltip("Volume do som quando a trava fecha. O clique de alvo novo toca um pouco mais baixo.")]
        [SerializeField, Range(0f, 0.35f)] private float lockVolume = 0.07f;
        [Tooltip("Intervalo mínimo entre dois sons de trava (s). No meio de muitos inimigos o alvo muda o tempo todo.")]
        [SerializeField] private float lockSoundInterval = 0.6f;

        [Header("Mira manual")]
        [Tooltip("Sensibilidade mirando.")]
        [SerializeField] private float aimSensitivity = 0.55f;
        [Tooltip("Sensibilidade mirando em cima de um inimigo.")]
        [SerializeField] private float stickySensitivity = 0.3f;
        [Tooltip("Correção máxima da câmera enquanto você mexe a mira (graus por segundo).")]
        [SerializeField] private float magnetSpeed = 9f;
        [Tooltip("A bala corrige até este ângulo (graus).")]
        [SerializeField] private float bulletAssistAngle = 1.5f;

        public bool IsAiming { get; private set; }
        public float RadiusFraction { get; private set; }
        public Enemy AutoTarget { get; private set; }   // só sem mirar
        public Enemy AssistTarget { get; private set; } // só mirando
        public Vector3 AimPoint { get; private set; }
        public Vector3 TargetVelocity { get; private set; } // para antecipar o tiro; zero quando não há alvo
        public float LockProgress => Mathf.Clamp01(lockTimer / lockTime);
        public bool IsLocked => AutoTarget != null && lockTimer >= lockTime;
        public Vector3 LeadPoint { get; private set; } // onde o alvo vai estar quando a bala chegar
        public float FirstPersonBlend { get; private set; } // 0 = 3ª pessoa, 1 = 1ª pessoa

        private Camera cam;
        private PlayerWeapons weapons;
        private float lockTimer;
        private float lastLockSound = float.NegativeInfinity;
        private bool lockSoundPending;

        private void Start()
        {
            cam = Camera.main;
            weapons = GetComponent<PlayerWeapons>();
            RadiusFraction = hipRadius;
        }

        private void LateUpdate()
        {
            bool aiming = gameInput.AimHeld;
            if (aiming && !IsAiming) TesteAssets.Instance.Play2D(TesteAssets.Instance.aimIn, 0.4f);
            IsAiming = aiming;
            CameraFeel.Instance.SetAiming(IsAiming);
            FirstPersonBlend = Mathf.MoveTowards(FirstPersonBlend, ViewModeController.Instance.IsFirstPerson ? 1f : 0f, Time.deltaTime / 0.35f);
            float hip = Mathf.Lerp(hipRadius, hipRadiusFps, FirstPersonBlend) * RunStats.AimCircle;
            RadiusFraction = Mathf.Lerp(hip, aimRadius, Mathf.SmoothStep(0f, 1f, CameraFeel.Instance.AimBlend));

            if (IsAiming)
            {
                AutoTarget = null;
                UpdateManualAim();
            }
            else
            {
                AssistTarget = null;
                look.LookScale = 1f;
                UpdateAutoAim();
            }

            Enemy current = AutoTarget != null ? AutoTarget : AssistTarget;
            if (current == null) return;
            Vector3 basePoint = AutoTarget != null ? AimPoint : current.Center;
            LeadPoint = basePoint + current.Velocity * (Vector3.Distance(Player.Instance.transform.position, basePoint) / weapons.BulletSpeed);
        }

        private void UpdateAutoAim()
        {
            Enemy previous = AutoTarget;
            // Quem já está travado ganha uma folga, para o alvo não ficar piscando entre dois inimigos.
            AutoTarget = FindClosest(RadiusFraction, previous);
            TesteAssets assets = TesteAssets.Instance;
            if (AutoTarget != previous)
            {
                lockTimer = 0f;
                // Só avisa quando a mira estava vazia. Pular de um inimigo para outro é silencioso.
                lockSoundPending = AutoTarget != null && previous == null && Time.time - lastLockSound > lockSoundInterval;
                if (lockSoundPending)
                {
                    lastLockSound = Time.time;
                    assets.Play2D(assets.lockTick, lockVolume * 0.7f, 0f);
                }
            }
            else if (AutoTarget != null && lockTimer < lockTime)
            {
                lockTimer += Time.deltaTime;
                if (lockTimer >= lockTime && lockSoundPending)
                {
                    lockSoundPending = false;
                    assets.Play2D(assets.targetAcquired, lockVolume, 0f);
                }
            }
            if (AutoTarget == null)
            {
                AimPoint = CrosshairPoint();
                TargetVelocity = Vector3.zero;
                return;
            }

            // A mira sai do centro da tela e desliza até o alvo, em vez de grudar nele na hora.
            if (previous == null) AimPoint = cam.transform.position + cam.transform.forward * Vector3.Distance(cam.transform.position, AutoTarget.Center);
            AimPoint = Vector3.Lerp(AimPoint, AutoTarget.Center, 1f - Mathf.Exp(-trackingRate * Time.deltaTime));
            TargetVelocity = AutoTarget.Velocity;
        }

        private void UpdateManualAim()
        {
            AssistTarget = FindClosest(0.1f, AssistTarget);
            AimPoint = CrosshairPoint();
            TargetVelocity = Vector3.zero;
            look.LookScale = aimSensitivity;
            if (AssistTarget == null || !GameSettings.Current.aimAssist) return;

            float offCenter = ScreenOffset(AssistTarget.Center).magnitude;
            float closeness = Mathf.Clamp01(1f - offCenter / 0.1f);
            look.LookScale = Mathf.Lerp(aimSensitivity, stickySensitivity, closeness);

            // Só puxa enquanto o jogador mexe a mira. Parado, a câmera não anda sozinha.
            if (look.LookDelta.sqrMagnitude > 0.0001f && Time.deltaTime > 0f)
            {
                Vector3 wanted = Quaternion.LookRotation(AssistTarget.Center - cam.transform.position).eulerAngles;
                Vector3 current = cam.transform.eulerAngles;
                float max = magnetSpeed * closeness * Time.deltaTime;
                look.Nudge(Mathf.Clamp(Mathf.DeltaAngle(current.x, wanted.x), -max, max),
                           Mathf.Clamp(Mathf.DeltaAngle(current.y, wanted.y), -max, max));
            }

            // Vale mirar no inimigo ou um pouco à frente dele. Nos dois casos a bala vai para onde ele vai estar.
            Vector3 toTarget = AssistTarget.Center - cam.transform.position;
            Vector3 toLead = toTarget + AssistTarget.Velocity * (toTarget.magnitude / weapons.BulletSpeed);
            float angle = Mathf.Min(Vector3.Angle(cam.transform.forward, toTarget), Vector3.Angle(cam.transform.forward, toLead));
            if (AssistTarget.IsCritical(AimPoint)) // mira na cabeça: a assistência não puxa para o corpo
            {
                TargetVelocity = AssistTarget.Velocity;
                return;
            }
            if (angle > bulletAssistAngle) return;
            AimPoint = AssistTarget.Center;
            TargetVelocity = AssistTarget.Velocity;
        }

        // Ponto do mundo no centro da tela. Começa depois do mecha, para a mira em 3ª pessoa ignorar o que está atrás dele.
        private Vector3 CrosshairPoint()
        {
            Transform t = cam.transform;
            float skip = Mathf.Max(0f, Vector3.Dot(Player.Instance.transform.position - t.position, t.forward)) + 1f;
            Vector3 origin = t.position + t.forward * skip;
            if (Physics.Raycast(origin, t.forward, out RaycastHit hit, 300f, worldMask | enemyMask, QueryTriggerInteraction.Collide)) return hit.point;
            return origin + t.forward * 300f;
        }

        // Distância até o centro da tela, em fração da altura.
        public Vector2 ScreenOffset(Vector3 world)
        {
            Vector3 view = cam.WorldToViewportPoint(world);
            if (view.z <= 0f) return new Vector2(99f, 99f);
            return new Vector2((view.x - 0.5f) * cam.aspect, view.y - 0.5f);
        }

        private Enemy FindClosest(float radius, Enemy current)
        {
            Enemy best = null;
            float bestScore = float.PositiveInfinity;
            foreach (Enemy enemy in Enemy.Active)
            {
                float score = ScreenOffset(enemy.Center).magnitude;
                if (score > radius * (enemy == current ? 1.33f : 1f)) continue;
                score += Vector3.Distance(cam.transform.position, enemy.Center) * 0.002f; // alinhados: escolhe o da frente
                if (enemy == current) score *= 0.75f;
                if (score < bestScore && CanLock(enemy))
                {
                    bestScore = score;
                    best = enemy;
                }
            }
            return best;
        }

        public bool CanLock(Enemy enemy)
        {
            Vector3 origin = Player.Instance.transform.position + Vector3.up * 2.4f;
            Vector3 toEnemy = enemy.Center - origin;
            if (toEnemy.sqrMagnitude > lockRange * lockRange) return false;
            if (Vector3.Dot(toEnemy, cam.transform.forward) <= 0f) return false; // em TPS: entre a câmera e o mecha não conta
            return !Physics.Linecast(origin, enemy.Center, worldMask, QueryTriggerInteraction.Ignore);
        }
    }
}
