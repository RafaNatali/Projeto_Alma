using System;
using UnityEngine;

namespace TesteFPS
{
    // Lê o estado do Player e passa para o Animator. O Player não sabe que animação existe.
    // Os clipes fazem as poses. Aqui ficam as partes que dependem do momento: inclinação, braço da arma, coice e cabeça.
    [DefaultExecutionOrder(20)]
    public class PlayerAnimator : MonoBehaviour
    {
        private static readonly int MoveX = Animator.StringToHash("MoveX");
        private static readonly int MoveY = Animator.StringToHash("MoveY");
        private static readonly int Moving = Animator.StringToHash("Moving");
        private static readonly int MoveHeld = Animator.StringToHash("MoveHeld"); // com ele ligado, o dash emenda direto no movimento, sem a freada
        private static readonly int DashX = Animator.StringToHash("DashX");
        private static readonly int DashY = Animator.StringToHash("DashY");
        private static readonly int VerticalSpeed = Animator.StringToHash("VerticalSpeed");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private static readonly int Hovering = Animator.StringToHash("Hovering");
        private static readonly int Dash = Animator.StringToHash("Dash");
        private static readonly int AirJump = Animator.StringToHash("AirJump");
        private static readonly int Land = Animator.StringToHash("Land");
        private static readonly int Missile = Animator.StringToHash("Missile");
        private static readonly int Hurt = Animator.StringToHash("Hurt");
        private static readonly int Dead = Animator.StringToHash("Dead");

        [Header("Componentes")]
        [SerializeField] private Animator animator;
        [SerializeField] private Player player;
        [SerializeField] private AimSystem aim;
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;
        [SerializeField] private PlayerHealth health;
        [Tooltip("Gira a partir dos pés: inclina o corpo inteiro.")]
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform head;

        [Header("Inclinação ao acelerar e frear")]
        [Tooltip("Graus para cada m/s² de aceleração.")]
        [SerializeField] private float leanPerAcceleration = 0.16f;
        [SerializeField] private float maxLean = 9f;
        [Tooltip("Graus para cada grau/s de giro.")]
        [SerializeField] private float leanPerTurn = 0.025f;

        [Header("Braço da arma")]
        [SerializeField] private Transform weaponUpperArm;
        [SerializeField] private Transform weaponForearm;
        [SerializeField] private Transform weaponHand;
        [Tooltip("Braço caído, um pouco à frente do ombro (graus).")]
        [SerializeField] private float upperArmForward = 17f;
        [Tooltip("Cotovelo aberto para fora do corpo (graus).")]
        [SerializeField] private float upperArmOut = 12f;
        [Tooltip("Sem atirar, a arma aponta para a frente e um pouco para baixo (graus).")]
        [SerializeField] private float restPitch = 7f;
        [Tooltip("Depois do último tiro, a arma continua apontada por este tempo (s).")]
        [SerializeField] private float aimHoldTime = 0.9f;
        [Tooltip("Limite do giro da arma em relação ao corpo (graus).")]
        [SerializeField] private float maxAimAngle = 75f;

        [Header("Coice")]
        [Tooltip("Quanto o cotovelo recua por tiro (graus).")]
        [SerializeField] private float kickBack = 13f;
        [Tooltip("Quanto a ponta da arma sobe por tiro (graus).")]
        [SerializeField] private float kickUp = 6f;

        [Header("Asas dos propulsores ao planar")]
        [SerializeField] private Transform[] wingFins;
        [Tooltip("Quanto as asas saem de trás do corpo e abrem em leque. 0 = só a pose do clipe, 1 = todas para os lados.")]
        [SerializeField] [Range(0f, 1f)] private float wingOpen = 0.9f;
        [Tooltip("Tamanho das asas abertas, em relação ao normal.")]
        [SerializeField] private float wingScale = 1.45f;

        private Vector2 lean, leanVelocity; // x = frente, y = lado (graus)
        private Vector2 drag, dragVelocity; // atraso da arma: x = vertical, y = horizontal (graus)
        private float kick, kickVelocity;   // 0 a 1
        private float flyPitch, flyRoll;    // inclinação do voo em gravidade zero (graus)
        private Vector3 lastVelocity;
        private float lastYaw;
        private float aimWeight;
        private float armWeight = 1f; // 0 = o braço segue o clipe (morte)
        private MeleeCombat melee;
        private Quaternion upperArmRest, forearmRest, handRest; // rotação do osso quando ele aponta para baixo
        private int landLayer;
        private int wingLayer;
        private float wingWeight;

        // Pontos mais baixos do pé, medidos no modelo a partir do osso: a ponta e os dois lados do calcanhar.
        private static readonly Vector3[] Sole = { new Vector3(0f, 0.193f, -0.295f), new Vector3(0.05f, 0.175f, 0.068f), new Vector3(-0.05f, 0.175f, 0.068f) };
        private const float FlightLeanSpeed = 10f; // velocidade de voo que dá a inclinação base (m/s); não depende da velocidade no chão
        private const float FootClearance = 0.03f; // folga entre o pé e o chão (m)
        private readonly Transform[] feet = new Transform[2];
        private Vector3 modelRest;
        private float groundOffset; // altura do chão em relação à raiz do mecha (m)
        private float footLift, footLiftVelocity;
        private float faceWeight = 1f; // 1 = cabeça e golpe seguem a câmera; parado, vai a 0

        private void Awake()
        {
            landLayer = animator.GetLayerIndex("Pouso");
            wingLayer = animator.GetLayerIndex("Asas");
            lastYaw = player.transform.eulerAngles.y;
            upperArmRest = PointingDown(weaponUpperArm);
            forearmRest = PointingDown(weaponForearm);
            handRest = weaponHand.localRotation;
            melee = weapons.GetComponent<MeleeCombat>();
            foreach (Transform bone in bodyRoot.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "Foot_R") feet[0] = bone;
                else if (bone.name == "Foot_L") feet[1] = bone;
            }
            modelRest = animator.transform.localPosition;
            CharacterController body = player.GetComponent<CharacterController>();
            groundOffset = body.center.y - body.height * 0.5f - body.skinWidth;
        }

        // Cada modelo tem os ossos virados de um jeito. No FBX, o eixo Y corre ao longo do osso.
        private Quaternion PointingDown(Transform bone)
        {
            Quaternion toBody = Quaternion.Inverse(player.transform.rotation);
            Quaternion rotation = toBody * bone.rotation;
            return Quaternion.FromToRotation(rotation * Vector3.up, Vector3.down) * rotation;
        }

        private void OnEnable()
        {
            player.OnDashExecuted += Player_Dash;
            player.OnLanded += Player_Landed;
            player.OnAirJumped += Player_AirJumped;
            weapons.OnFired += Weapons_Fired;
            missiles.OnLaunched += Missiles_Launched;
            missiles.OnMissileFired += Missile_Fired;
            health.OnDamaged += Health_Damaged;
        }

        private void OnDisable()
        {
            player.OnDashExecuted -= Player_Dash;
            player.OnLanded -= Player_Landed;
            player.OnAirJumped -= Player_AirJumped;
            weapons.OnFired -= Weapons_Fired;
            missiles.OnLaunched -= Missiles_Launched;
            missiles.OnMissileFired -= Missile_Fired;
            health.OnDamaged -= Health_Damaged;
        }

        private void Player_Dash(object sender, EventArgs e)
        {
            Vector3 dir = player.transform.InverseTransformDirection(player.Velocity);
            Vector2 flat = new Vector2(dir.x, dir.z).normalized;
            animator.SetFloat(DashX, flat.x);
            animator.SetFloat(DashY, flat.y);
            animator.SetTrigger(Dash);
        }

        private void Player_Landed(object sender, float fallSpeed)
        {
            if (fallSpeed < 5f) return;
            animator.SetLayerWeight(landLayer, Mathf.Lerp(0.4f, 1f, Mathf.InverseLerp(5f, 25f, fallSpeed)));
            animator.SetTrigger(Land);
        }

        private void Player_AirJumped(object sender, EventArgs e) => animator.SetTrigger(AirJump);
        private void Weapons_Fired() => kickVelocity = 34f;
        private void Missile_Fired() => leanVelocity.x -= 45f;
        private void Missiles_Launched() => animator.SetTrigger(Missile);
        private void Health_Damaged(Vector3 from) => animator.SetTrigger(Hurt);

        private void Update()
        {
            Vector3 local = player.transform.InverseTransformDirection(player.Velocity) / player.MaxSpeed;
            local = Vector3.ClampMagnitude(new Vector3(local.x, 0f, local.z), 1f);
            animator.SetFloat(MoveX, local.x, 0.08f, Time.deltaTime);
            animator.SetFloat(MoveY, local.z, 0.08f, Time.deltaTime);
            animator.SetFloat(Moving, local.magnitude);
            animator.SetBool(MoveHeld, player.IsMoveHeld);
            animator.SetFloat(VerticalSpeed, player.Velocity.y);
            animator.SetBool(Grounded, player.IsGrounded);
            animator.SetBool(Hovering, player.IsHovering);
            animator.SetBool(Dead, PlayerHealth.IsDead);

            // Planando, o corpo usa as animações normais. Só as asas abrem, com a pose do clipe de planar.
            wingWeight = Mathf.MoveTowards(wingWeight, player.IsHovering ? 1f : 0f, Time.deltaTime / 0.2f);
            animator.SetLayerWeight(wingLayer, Mathf.SmoothStep(0f, 1f, wingWeight));
        }

        // Depois do Animator: soma por cima da pose do clipe.
        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.04f);
            if (dt <= 0f) return;
            UpdateSprings(dt);

            bodyRoot.localRotation = Quaternion.Euler(lean.x + flyPitch, 0f, lean.y + flyRoll); // nenhum clipe gira este osso, por isso "=" e não "*="
            KeepFeetAboveGround(dt);
            faceWeight = Mathf.MoveTowards(faceWeight, player.IsFacingCamera ? 1f : 0f, dt / 0.25f);
            armWeight = Mathf.MoveTowards(armWeight, PlayerHealth.IsDead ? 0f : 1f, dt / 0.2f);
            chest.localRotation *= Quaternion.Euler(-2.5f * kick, 4f * kick, 0f);
            if (!PlayerHealth.IsDead) PoseHead();
            PoseWings();
            if (melee != null && melee.IsEquipped) PoseMeleeArm();
            else PoseWeaponArm(dt);
        }

        // Os clipes e a inclinação empurram os pés para dentro do chão. Aqui o modelo sobe só o que falta; a colisão não muda.
        private void KeepFeetAboveGround(float dt)
        {
            float wanted = 0f;
            if (player.IsGrounded && !player.IsFlying)
            {
                float lowest = float.MaxValue;
                foreach (Transform foot in feet)
                    foreach (Vector3 point in Sole) lowest = Mathf.Min(lowest, foot.TransformPoint(point).y);
                lowest -= animator.transform.position.y - player.transform.position.y - modelRest.y; // sem contar o que já subiu
                wanted = Mathf.Max(0f, player.transform.position.y + groundOffset + FootClearance - lowest);
            }
            footLift = Mathf.SmoothDamp(footLift, wanted, ref footLiftVelocity, wanted > footLift ? 0.03f : 0.12f, Mathf.Infinity, dt);
            animator.transform.localPosition = modelRest + Vector3.up * footLift;
        }

        // Corpo a corpo: o braço inteiro faz o golpe e o tronco gira junto.
        private void PoseMeleeArm()
        {
            chest.localRotation *= Quaternion.Euler(0f, melee.SwingYaw * 0.22f, 0f);
            Quaternion body = Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(lean.x * 0.5f, 0f, lean.y * 0.5f);
            Quaternion upperArm = body * Quaternion.Euler(-upperArmForward - melee.SwingRaise, melee.SwingYaw * 0.4f, upperArmOut);
            Quaternion clipForearm = weaponForearm.localRotation;
            weaponUpperArm.rotation = Quaternion.Slerp(weaponUpperArm.rotation, upperArm * upperArmRest, armWeight);
            weaponHand.localRotation = handRest;
            float tilt = Mathf.DeltaAngle(0f, Camera.main.transform.eulerAngles.x) * 0.7f * faceWeight; // o golpe acompanha a mira para cima e para baixo
            Quaternion direction = body * Quaternion.Euler(tilt, 0f, 0f) * Quaternion.Euler(0f, melee.SwingYaw, 0f) * Quaternion.Euler(melee.SwingPitch, 0f, 0f);
            weaponForearm.localRotation = clipForearm;
            weaponForearm.rotation = Quaternion.Slerp(weaponForearm.rotation, direction * Quaternion.Euler(-90f, 0f, 0f) * forearmRest, armWeight);
        }

        // Molas: passam do ponto e voltam. É o que dá peso e continuação ao movimento.
        private void UpdateSprings(float dt)
        {
            Vector3 acceleration = player.transform.InverseTransformDirection(player.Velocity - lastVelocity) / dt;
            lastVelocity = player.Velocity;
            float yaw = player.transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(lastYaw, yaw) / dt;
            lastYaw = yaw;

            // Voando em gravidade zero, o corpo se deita na direção do voo.
            Vector3 flight = player.IsFlying ? player.transform.InverseTransformDirection(player.Velocity) / (FlightLeanSpeed * player.SpeedScale) : Vector3.zero;
            float follow = 1f - Mathf.Exp(-6f * dt);
            flyPitch = Mathf.Lerp(flyPitch, Mathf.Clamp(flight.z * 26f - flight.y * 14f, -30f, 34f), follow);
            flyRoll = Mathf.Lerp(flyRoll, Mathf.Clamp(-flight.x * 16f, -18f, 18f), follow);

            Vector2 wanted = new Vector2(acceleration.z, -acceleration.x) * leanPerAcceleration;
            wanted.y -= turn * leanPerTurn * Mathf.Clamp01(player.Velocity.magnitude / player.MaxSpeed);
            wanted = Vector2.ClampMagnitude(wanted, maxLean);
            leanVelocity += (150f * (wanted - lean) - 14f * leanVelocity) * dt;
            lean += leanVelocity * dt;

            // A arma é pesada: atrasa quando o corpo acelera, sobe, cai ou gira.
            Vector2 pull = new Vector2(Mathf.Clamp(acceleration.y * 0.06f, -14f, 14f), Mathf.Clamp(-turn * 0.035f - acceleration.x * 0.06f, -12f, 12f));
            dragVelocity += (120f * (pull - drag) - 13f * dragVelocity) * dt;
            drag += dragVelocity * dt;

            kickVelocity += (-520f * kick - 30f * kickVelocity) * dt;
            kick += kickVelocity * dt;
        }

        // As asas ficam dobradas para trás. Planando, cada uma gira para o lado do corpo e cresce um pouco.
        private void PoseWings()
        {
            float weight = Mathf.SmoothStep(0f, 1f, wingWeight);
            foreach (Transform fin in wingFins)
            {
                Vector3 direction = player.transform.InverseTransformDirection(fin.up);
                direction.z *= 1f - wingOpen;
                Quaternion open = Quaternion.FromToRotation(fin.up, player.transform.TransformDirection(direction));
                fin.rotation = Quaternion.Slerp(Quaternion.identity, open, weight) * fin.rotation;
                fin.localScale = Vector3.one * Mathf.Lerp(1f, wingScale, weight);
            }
        }

        private void PoseHead()
        {
            Vector3 toAim = Camera.main.transform.forward;
            Quaternion look = Quaternion.LookRotation(toAim) * Quaternion.Inverse(Quaternion.LookRotation(player.transform.forward));
            head.rotation = Quaternion.RotateTowards(Quaternion.identity, look, 45f * Mathf.SmoothStep(0f, 1f, faceWeight)) * head.rotation;
        }

        // Pose do sketch: braço para baixo, cotovelo dobrado, antebraço na horizontal e a arma por cima dele.
        // Para mirar, só o antebraço gira. A arma acompanha porque está presa nele.
        private void PoseWeaponArm(float dt)
        {
            bool aimed = aim.IsAiming || Time.time - weapons.LastFireTime < aimHoldTime;
            aimWeight = Mathf.MoveTowards(aimWeight, aimed ? 1f : 0f, dt / (aimed ? 0.08f : 0.35f));
            float blend = Mathf.SmoothStep(0f, 1f, aimWeight);
            float loose = 1f - blend * 0.8f; // apontando, a arma quase não balança

            Quaternion body = Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(lean.x * 0.5f, 0f, lean.y * 0.5f);
            Quaternion upperArm = body * Quaternion.Euler(-upperArmForward + kickBack * kick + drag.x * 0.4f * loose, 0f, upperArmOut);
            Quaternion clipForearm = weaponForearm.localRotation;
            weaponUpperArm.rotation = Quaternion.Slerp(weaponUpperArm.rotation, upperArm * upperArmRest, armWeight);
            weaponHand.localRotation = handRest;

            Quaternion direction = body * Quaternion.Euler(restPitch, 0f, 0f);
            Vector3 toAim = aim.AimPoint - weaponForearm.position;
            if (toAim.sqrMagnitude > 4f)
            {
                Quaternion wanted = Quaternion.RotateTowards(body, Quaternion.LookRotation(toAim), maxAimAngle);
                direction = Quaternion.Slerp(direction, wanted, blend);
            }
            direction *= Quaternion.Euler(-kickUp * kick + drag.x * loose, drag.y * loose, 0f);
            weaponForearm.localRotation = clipForearm;
            weaponForearm.rotation = Quaternion.Slerp(weaponForearm.rotation, direction * Quaternion.Euler(-90f, 0f, 0f) * forearmRest, armWeight);
        }
    }
}
