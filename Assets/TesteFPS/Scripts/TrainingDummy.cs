using UnityEngine;

namespace TesteFPS
{
    // Boneco humanoide. No treino fica parado, respira, cambaleia ao apanhar e cai.
    // Com o combate ligado (botão da arena) ele corre, contorna o jogador e atira.
    public class TrainingDummy : Enemy
    {
        private static readonly int Idle = Animator.StringToHash("Parado");
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Shoot = Animator.StringToHash("Atirar");
        private static readonly int Fall = Animator.StringToHash("Queda");

        [Header("Boneco")]
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterController controller;
        [SerializeField] private Transform muzzle;
        [Tooltip("Só para corpo que não é humanoide: osso da cabeça, para o tiro crítico.")]
        [SerializeField] private Transform headBone;
        [Tooltip("Distância em que o boneco percebe o jogador no combate (m).")]
        [SerializeField] private float sightRange = 75f;
        [Tooltip("Tempo mínimo entre os tiros do grupo todo (s). Evita uma parede de balas.")]
        [SerializeField] private float groupShotGap = 0.45f;
        [SerializeField] private LayerMask worldMask = 1;
        [Tooltip("Altura do boneco (m).")]
        [SerializeField] private float height = 3.2f;
        [Tooltip("Quanto o corpo dobra a cada tiro (graus).")]
        [SerializeField] private float hitAngle = 9f;
        [Tooltip("Quanto o corpo dobra com míssil ou ao perder o equilíbrio (graus).")]
        [SerializeField] private float staggerAngle = 30f;
        [Tooltip("Fração da vida perdida em sequência que faz o boneco cambalear.")]
        [SerializeField] [Range(0.05f, 1f)] private float poise = 0.35f;
        [Tooltip("Tempo caído antes de explodir (s).")]
        [SerializeField] private float fallTime = 1.1f;

        public override Vector3 Center => transform.position + Vector3.up * (height * 0.55f);
        public override Vector3 HeadPoint => (head != null ? head.position : Center) + Vector3.up * (height * 0.16f);

        public override bool IsGrounded => true;
        public override bool CanClimb => false; // luta de onde está
        public override float Radius => height * 0.35f;
        public EnemySpawner Spawner { get; set; }
        protected override Vector3 Muzzle => muzzle.position;
        // A cabeça destes bonecos ocupa quase o quarto de cima do corpo.
        public override bool IsCritical(Vector3 point) => IsAlive && head != null && point.y > transform.position.y + height * 0.76f;

        private static float nextGroupShot;
        private float fall, pace, sideTimer;
        private bool sees;
        private float seeTimer;
        private Transform hips, spine, chest, head, armL, armR;
        private Vector3 lean, leanVelocity;   // eixo * graus, no mundo
        private Vector3 slideVelocity;        // empurrão no chão (m/s)
        private float poiseDamage;
        private float grow;

        private void Awake()
        {
            if (animator.avatar == null || !animator.isHuman) // plataforma sem corpo humano: só anda e atira
            {
                chest = visual;
                head = headBone;
                return;
            }
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            armL = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            armR = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }

        protected override void OnSpawned()
        {
            controller.enabled = true;
            fall = pace = 0f;
            seeTimer = Random.value * 0.3f;
            animator.SetFloat(Speed, 0f);
            lean = leanVelocity = slideVelocity = Vector3.zero;
            poiseDamage = 0f;
            grow = 0f;
            visual.localScale = Vector3.zero;
            animator.speed = Random.Range(0.85f, 1.15f); // para não respirarem todos juntos
            animator.Play(Idle, 0, Random.value);
        }

        protected override void Tick(float dt)
        {
            grow = Mathf.MoveTowards(grow, 1f, dt / 0.3f);
            visual.localScale = Vector3.one * (Mathf.Sin(grow * Mathf.PI * 0.5f) + Mathf.Sin(grow * Mathf.PI) * 0.12f);
            poiseDamage = Mathf.MoveTowards(poiseDamage, 0f, maxHealth * 0.25f * dt);
            Fight(dt);
            UpdateFlash(dt);
        }

        protected virtual void Fight(float dt)
        {
            bool combat = (RunController.IsRunning || (Spawner != null && Spawner.InCombat)) && !PlayerHealth.IsDead;
            Vector3 toPlayer = Player.Instance.transform.position + Vector3.up * 1.6f - Center;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float distance = flat.magnitude;
            Vector3 wanted = Vector3.zero;

            if (combat && (distance < sightRange || RunController.IsRunning) && distance > 0.1f)
            {
                Vector3 forward = flat / distance;
                seeTimer -= dt;
                if (seeTimer <= 0f)
                {
                    seeTimer = 0.25f;
                    sees = !Physics.Linecast(Center, Center + toPlayer, worldMask, QueryTriggerInteraction.Ignore);
                }
                sideTimer -= dt;
                if (sideTimer <= 0f)
                {
                    sideTimer = Random.Range(1.5f, 3.5f);
                    strafe = Random.value < 0.5f ? -1f : 1f;
                }

                // Longe ou sem visão: corre até o jogador. Na distância certa: anda de lado.
                if (distance > keepDistance || !sees) wanted = forward * Pace(distance);
                else if (distance < keepDistance * 0.5f) wanted = -forward * (speed * 0.5f);
                wanted += Vector3.Cross(Vector3.up, forward) * (strafe * speed * (sees ? 0.45f : 0.8f));
                wanted += Separation() * (speed * 1.5f); // não se amontoam
                wanted = Vector3.ClampMagnitude(wanted, Pace(distance));
                Turn(forward, dt);

                bool turn = Time.time >= nextGroupShot || IsCharging;
                if (sees && turn && lean.magnitude < 15f) HandleShoot(toPlayer, dt);
                else StopCharging(); // cambaleando ou sem visão, perde o tiro
            }
            else StopCharging();
            Walk(wanted, dt);
        }

        protected void Turn(Vector3 forward, float dt) =>
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), 1f - Mathf.Exp(-7f * dt));

        // response: quanto maior, mais rápido chega na velocidade pedida.
        protected void Walk(Vector3 wanted, float dt, float response = 5f)
        {
            Vector3 planar = new Vector3(Velocity.x, 0f, Velocity.z);
            planar = Vector3.Lerp(planar, wanted, 1f - Mathf.Exp(-response * dt));
            fall = controller.isGrounded ? -2f : fall - 25f * dt;
            slideVelocity = Vector3.Lerp(slideVelocity, Vector3.zero, 1f - Mathf.Exp(-6f * dt));
            Vector3 before = transform.position;
            controller.Move((planar + slideVelocity + Vector3.up * fall) * dt);
            Velocity = planar;

            // Bateu numa parede: tenta pelo outro lado.
            Vector3 moved = transform.position - before;
            moved.y = 0f;
            if (wanted.sqrMagnitude > 1f && moved.magnitude < planar.magnitude * dt * 0.3f) strafe = -strafe;

            pace = Mathf.Lerp(pace, planar.magnitude / 9f, 1f - Mathf.Exp(-8f * dt));
            animator.SetFloat(Speed, pace);
        }

        protected override void OnShoot()
        {
            nextGroupShot = Time.time + groupShotGap;
            animator.CrossFadeInFixedTime(Shoot, 0.05f, 1, 0f);
            TesteAssets assets = TesteAssets.Instance;
            assets.Vfx(assets.muzzleFlash, muzzle.position, muzzle.rotation, 0.7f, 0.12f, muzzle);
            if (HasBurst && RunController.IsRunning) HordeSounds.Instance.soldierBurst.Play(muzzle.position);
            else assets.Play3D(assets.enemyShot, muzzle.position, 0.5f);
        }

        // Depois do Animator: a mola entra por cima da animação de parado.
        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            leanVelocity += (-170f * lean - 13f * leanVelocity) * dt;
            lean = Vector3.ClampMagnitude(lean + leanVelocity * dt, 45f);

            Bend(hips, 0.2f);
            Bend(spine, 0.35f);
            Bend(chest, 0.35f);
            Bend(head, 0.6f);   // a cabeça chicoteia
            Bend(armL, -0.7f);  // os braços ficam para trás do corpo
            Bend(armR, -0.7f);
        }

        private void Bend(Transform bone, float weight)
        {
            if (bone == null || lean.sqrMagnitude < 0.01f) return;
            bone.rotation = Quaternion.AngleAxis(lean.magnitude * weight, lean) * bone.rotation;
        }

        public override void Push(Vector3 velocity)
        {
            if (!IsBoss) slideVelocity += new Vector3(velocity.x, 0f, velocity.z);
        }

        protected override void React(float amount, Vector3 point, bool fromMissile)
        {
            Vector3 push = fromMissile ? Center - point : Center - Player.Instance.transform.position;
            push.y = 0f;
            push = push.sqrMagnitude > 0.01f ? push.normalized : -transform.forward;

            poiseDamage += amount;
            bool stagger = fromMissile || poiseDamage >= maxHealth * poise;
            if (stagger) poiseDamage = 0f;

            float angle = stagger ? staggerAngle : hitAngle;
            // Tiro no ombro também torce o tronco para o lado atingido.
            Vector3 side = Vector3.Cross(Vector3.up, push);
            float twist = Mathf.Clamp(Vector3.Dot(point - Center, side) * 1.2f, -1f, 1f);
            leanVelocity += (side - Vector3.up * twist * 0.7f) * (angle * 22f);
            slideVelocity += push * (stagger ? 5f : 0.7f);

            TesteAssets assets = TesteAssets.Instance;
            assets.Debris(point, -push * 3f, stagger ? 3 : 1, 0.35f);
            if (stagger) assets.Vfx(assets.landingSmoke, transform.position + Vector3.up * 0.1f, Quaternion.identity, 0.6f);
        }

        protected override void StartDying(bool fromMissile)
        {
            if (fromMissile) // míssil não espera a queda
            {
                Explode();
                return;
            }
            dying = 0f;
            StopCharging();
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(Fall, 0.06f, 0);
        }

        protected override void UpdateDying(float dt)
        {
            float before = dying;
            dying += dt;
            UpdateFlash(dt);
            TesteAssets assets = TesteAssets.Instance;
            if (Mathf.FloorToInt(before / 0.12f) != Mathf.FloorToInt(dying / 0.12f))
                assets.Vfx(assets.impact, chest.position + Random.insideUnitSphere * 0.7f, Random.rotation, 1f, 0.8f);
            if (dying >= fallTime) Explode();
        }

        protected override Vector3 BlastPoint => chest.position;
    }
}
