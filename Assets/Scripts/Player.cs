    using System;
    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    public class Player : MonoBehaviour
    {
        
        public static Player Instance { get; private set; }

        public event EventHandler OnDashExecuted;
        public event EventHandler OnJumped;
        public event EventHandler OnAirJumped; // pulo duplo (o OnJumped também é chamado)
        public event EventHandler<float> OnLanded; // velocidade de queda no pouso (m/s)

        public event EventHandler OnSlamStarted;        // começou a descida com impacto
        public event EventHandler<float> OnSlamLanded;  // altura da descida (m)

        // O teste FPS usa para cobrar energia. Vazio = dash livre.
        public Func<bool> DashGate { get; set; }
        // Quem cuida das armas avisa quando está atirando ou mirando. Vazio = só o movimento vira o mecha.
        public Func<bool> AttackGate { get; set; }
        public bool IsFacingCamera { get; private set; } // virando para onde a câmera olha
        public float DashReady => Mathf.Clamp01((Time.time - lastDashTime) / dashCooldown);

        // Bônus da partida de hordas. 1 = valores do Inspector.
        public float SpeedScale { get; set; } = 1f;
        public float FuelScale { get; set; } = 1f;
        // Pulos a mais no ar, dados por uma peça.
        public int ExtraAirJumps { get; set; }

        public Vector3 Velocity => velocity;
        public float MaxSpeed => maxSpeed * SpeedScale;
        public bool IsGrounded => isGrounded;
        public bool IsHovering => isHovering;
        public bool IsSlamming { get; private set; }
        public bool IsFlying => ZeroGravity.Active; // voando em gravidade zero
        // O jogador está segurando alguma direção.
        public bool IsMoveHeld => gameInput.MoveInput.sqrMagnitude > 0.01f || (ZeroGravity.Active && (gameInput.JumpHeld || gameInput.DescendHeld));
        public void RefillFuel() => currentFuel = maxFuel * FuelScale;
        public float FuelNormalized => maxFuel > 0f ? currentFuel / (maxFuel * FuelScale) : 0f;

        [Header("Componentes")]
        [SerializeField,ReadOnly] private CharacterController controller;
        [SerializeField] private GameInput gameInput;
        [SerializeField] private Transform cameraPivot;
        
        [Header("Movimento")]
        [SerializeField] private float moveAccel = 50f;
        [SerializeField] private float maxSpeed = 20f;
        [SerializeField] private float dragSpeed = 4f;
        [SerializeField] private float overSpeedDecel = 15f;
        [SerializeField] private float rotateSpeed = 1f;
        [SerializeField] [Range(1,40f)]private float turnSpeed = 1f;
        private Vector3 lastMoveDir;
        private Vector3 velocity;
        private float dt;
        
        [Header("Dash")] 
        [SerializeField] private float dashImpulse = 15f;
        [SerializeField] private float dashControlTime = 0.25f;
        [SerializeField] private float dashCooldown = 0.8f;
        private float lastDashTime = float.NegativeInfinity;
        private bool dashRequested;
        
        [Header("Gravidade")]
        [Tooltip("Aceleração da gravidade (m/s²). Positiva: o código já puxa para baixo.")]
        [SerializeField] private float gravity = 30f;
        [Tooltip("Multiplica a gravidade enquanto cai.")]
        [SerializeField] private float fallMultiplier = 1.5f;
        [Tooltip("Velocidade máxima de queda (m/s).")]
        [SerializeField] private float maxFallSpeed = 25f;

        [Header("Pulo")]
        [Tooltip("Altura do pulo (m).")]
        [SerializeField] private float jumpHeight = 2.5f;
        [Tooltip("Apertar pouco antes de pousar ainda vale por este tempo (s).")]
        [SerializeField] private float jumpBufferTime = 0.15f;
        [Tooltip("Ainda dá para pular por este tempo depois de sair da beirada (s).")]
        [SerializeField] private float coyoteTime = 0.12f;
        [Tooltip("Pulos extras no ar. 1 = pulo duplo, 0 = desligado. Recarrega no chão.")]
        [SerializeField] private int airJumps = 0;
        [Tooltip("Altura de cada pulo extra (m).")]
        [SerializeField] private float airJumpHeight = 2.5f;
        private int airJumpsLeft;
        private float lastJumpPressedTime = float.NegativeInfinity;

        [Header("Propulsores")]
        [Tooltip("Velocidade vertical que os propulsores tentam manter (m/s). Negativa = desce devagar.")]
        [SerializeField] private float hoverTargetVelocity = -1.5f;
        [Tooltip("Aceleração máxima para cima (m/s²). Precisa vencer a gravidade da queda.")]
        [SerializeField] private float thrusterMaxAccel = 75f;
        [Tooltip("Segurar o pulo por este tempo liga os propulsores (s). Um toque curto só pula.")]
        [SerializeField] private float thrusterHoldTime = 0.25f;
        private float jumpHeldTime;
        [Tooltip("Tamanho do tanque.")]
        [SerializeField] private float maxFuel = 100f;
        [Tooltip("Gasto com os propulsores ligados (por segundo).")]
        [SerializeField] private float fuelDrainPerSecond = 35f;
        [Tooltip("Recarga no chão (por segundo).")]
        [SerializeField] private float fuelRegenPerSecond = 50f;
        
        
        [Header("Descida com impacto (só com gravidade)")]
        [Tooltip("Velocidade da descida (m/s).")]
        [SerializeField] private float slamSpeed = 55f;
        [Tooltip("Altura mínima do chão para poder descer (m).")]
        [SerializeField] private float slamMinHeight = 2f;
        [Tooltip("Quanto da velocidade para os lados continua na descida. 0 = cai reto.")]
        [SerializeField] [Range(0f, 1f)] private float slamKeepSpeed = 0.25f;
        private float slamStartHeight;

        [Header("Gravidade zero (só vale em mapas sem gravidade)")]
        [Tooltip("Velocidade de voo (m/s).")]
        [SerializeField] private float flySpeed = 24f;
        [SerializeField] private float flyAccel = 70f;
        [Tooltip("Freio ao soltar os comandos (m/s²). Maior = menos deslize.")]
        [SerializeField] private float flyBrake = 34f;
        [SerializeField] private float flyDashImpulse = 20f;
        [Tooltip("Força que traz de volta quem passa do limite da arena (m/s²).")]
        [SerializeField] private float edgePull = 90f;

        [Header("Movimento / Air Modifiers ")]
        [SerializeField] [Range(0,2f)] private float airMoveAccelModifier = 0.5f;  private float airMoveAccel => airMoveAccelModifier * moveAccel;
        [SerializeField] [Range(0,2f)] private float airMaxSpeedModifier = 1f;     private float airMaxSpeed => airMaxSpeedModifier * maxSpeed;
        [SerializeField] [Range(0,2f)] private float airTurnSpeedModifier = 0.5f;  private float airTurnSpeed => airTurnSpeedModifier * turnSpeed;
        [SerializeField] [Range(0,2f)] private float airDragSpeedModifier = 0.5f;  private float airDragSpeed => airDragSpeedModifier * dragSpeed;
        
        [Header("Impulsos externos")]
        [SerializeField] [Range(0,1f)] private float controlDuringExternal = 0.1f;
        [SerializeField] private float externalForceTimer;

        [Header("Ground")]
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField] [Range(0,1f)] private float groundCheckDistance = 0.2f;
        [SerializeField] private float groundStickSpeed = 2f;
        [SerializeField, ReadOnly] private RaycastHit[] groundHits = new RaycastHit[8];
        private float lastGroundedTime = float.NegativeInfinity;
        
        
        [Header("Estados")]
        [SerializeField,ReadOnly] private bool isJumping;
        [SerializeField,ReadOnly] private bool isGrounded;
        [SerializeField,ReadOnly] private bool isHovering;
        [SerializeField,ReadOnly] private float currentFuel;
        [SerializeField, ReadOnly] private float currentMoveAccel;
        [SerializeField, ReadOnly] private float currentMaxSpeed;
        [SerializeField, ReadOnly] private float currentTurnSpeed;
        [SerializeField, ReadOnly] private float currentDragSpeed;


        [SerializeField, ReadOnly] private float horizontalSpeedDebug;
        
        
        
        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            currentFuel = maxFuel;
            
            if (Instance != null)
            {
                Debug.LogError("There is more than one Player instance!");
                Destroy(this);
                    return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            if (gameInput != null)
            {
                gameInput.OnJumpAction += OnJump_Action;
                gameInput.OnDashAction += OnDash_Action;
                gameInput.OnDescendAction += OnDescend_Action;
            }
        }
        
        private void OnDisable()
        {
            if (gameInput != null)
            {
                gameInput.OnJumpAction -= OnJump_Action;
                gameInput.OnDashAction -= OnDash_Action;
                gameInput.OnDescendAction -= OnDescend_Action;
                
            }
        }

        
        private void Update()
        {
            CalculateDeltaTime();
            if (dt <= 0f) return;

            if (ZeroGravity.Active)
            {
                Fly();
                return;
            }

            CheckGround();
            HandleJump();
            ApplyGravity();
            HandleThrusters();
            UpdateMovementContext();
            HandleMovement();
            HandleDash();
            ApplyMove();
            HandleRotation();
        }
        

        // Gravidade zero: para a frente é para onde a câmera olha. Pular sobe, descer desce, e o mecha freia sozinho.
        private void Fly()
        {
            isGrounded = isJumping = IsSlamming = false;
            lastJumpPressedTime = float.NegativeInfinity;
            currentFuel = maxFuel * FuelScale; // voar não gasta

            Vector2 input = gameInput.MoveInput;
            float rise = (gameInput.JumpHeld ? 1f : 0f) - (gameInput.DescendHeld ? 1f : 0f);
            Vector3 wish = Vector3.ClampMagnitude(cameraPivot.forward * input.y + cameraPivot.right * input.x + Vector3.up * rise, 1f);
            isHovering = wish.sqrMagnitude > 0.01f; // abre as asas e os jatos

            float topSpeed = flySpeed * SpeedScale * (ExtraAirJumps > 0 ? 1.08f : 1f); // a peça do pulo extra vira velocidade de voo
            float accel = wish.sqrMagnitude < 0.01f ? flyBrake : velocity.magnitude > topSpeed && Vector3.Dot(velocity, wish) > 0f ? flyBrake : flyAccel;
            if (externalForceTimer > 0f)
            {
                externalForceTimer -= dt;
                accel *= controlDuringExternal;
            }
            velocity += Vector3.ClampMagnitude(wish * topSpeed - velocity, accel * dt);

            float edge = ZeroGravity.EdgeOf(transform.position);
            if (edge > 1f) velocity += (ZeroGravity.Center - transform.position).normalized * (edgePull * Mathf.Min(2f, (edge - 1f) * 12f) * dt);

            lastMoveDir = wish;
            HandleDash();
            controller.Move(velocity * dt);
            HandleRotation();
        }

        private void HandleMovement()
        {
            
            
            Vector3 forwardDir = GetCameraForward();
            Vector3 rightDir = new Vector3(cameraPivot.right.x, 0 , cameraPivot.right.z).normalized;

            Vector2 moveInput = gameInput.MoveInput;
            Vector3 moveDir = Vector3 .ClampMagnitude(rightDir * moveInput.x + forwardDir *moveInput.y , 1.0f);
            
            Vector3 horizontalVel = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 targetVel = moveDir * currentMaxSpeed;

            Vector3 diffVel = targetVel - horizontalVel;

            float maxAccel;

            if (moveInput.sqrMagnitude < 0.01f)
            {
                maxAccel = currentDragSpeed;
            }
            else if (horizontalVel.magnitude > currentMaxSpeed && Vector3.Dot(horizontalVel, moveDir) > 0.01f)
            {
                maxAccel = overSpeedDecel;
            }
            
            else if (Vector3.Dot(horizontalVel, moveDir) < 0)
            {
                maxAccel = currentMoveAccel * currentTurnSpeed;
            }
            else
            {
                maxAccel = currentMoveAccel;
            }

            if (externalForceTimer > 0f)
            {
                externalForceTimer -= dt;
                maxAccel *= controlDuringExternal;
            }
            
            
            horizontalVel += Vector3.ClampMagnitude(diffVel, maxAccel * dt); 
            velocity.x = horizontalVel.x;
            velocity.z = horizontalVel.z; 
            
            lastMoveDir = moveDir;

            horizontalSpeedDebug = horizontalVel.magnitude;

            
        }

        private void CheckGround()
        {
            bool grounded = controller.isGrounded;
            if (!grounded && velocity.y <= 0f)
            {
                grounded = CheckGroundBelow();
            }

            bool wasGrounded = isGrounded;
            float fallSpeed = -velocity.y;
            isGrounded = grounded;
            if (isGrounded && !wasGrounded && velocity.y <= 0f) OnLanded?.Invoke(this, fallSpeed);
            if (isGrounded && IsSlamming)
            {
                IsSlamming = false;
                OnSlamLanded?.Invoke(this, Mathf.Max(0f, slamStartHeight - transform.position.y));
            }

            if (isGrounded)
            {
                lastGroundedTime = Time.time;
                if (velocity.y <= 0f)
                {
                    isJumping = false;
                    airJumpsLeft = airJumps + ExtraAirJumps;
                    velocity.y = -groundStickSpeed;
                }
            }


        }

        private bool CheckGroundBelow()
        {

            float radius = controller.radius * 0.9f;
            Vector3 origin = transform.position + controller.center + Vector3.down * (controller.height * 0.5f - controller.radius);
            float distance = groundCheckDistance + controller.skinWidth;
            float minNormalY = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);

            int hitCount = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, groundHits, distance, groundLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                
                RaycastHit hit = groundHits[i];
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.normal.y >= minNormalY) return true;

            }

            return false;

        }

        private void HandleJump()
        {
            bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
            bool canJump = !isJumping && (isGrounded || Time.time - lastGroundedTime <= coyoteTime);
            // No ar, cada toque vale um pulo extra. Continuar segurando o botão não gasta: só liga os propulsores.
            bool airJump = !canJump && !isGrounded && airJumpsLeft > 0;
            if (!jumpBuffered || (!canJump && !airJump)) return;

            if (airJump) airJumpsLeft--;
            velocity.y = Mathf.Sqrt(2f * gravity * (airJump ? airJumpHeight : jumpHeight));
            isJumping = true;
            isGrounded = false;
            IsSlamming = false; // o pulo extra cancela a descida
            lastJumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            OnJumped?.Invoke(this, EventArgs.Empty);
            if (airJump) OnAirJumped?.Invoke(this, EventArgs.Empty);
        }

        private void ApplyGravity()
        {
            if (isGrounded) return;
            if (IsSlamming)
            {
                velocity.y = -slamSpeed;
                return;
            }

            float currentGravity = gravity;
            if (velocity.y < 0f) currentGravity *= fallMultiplier;

            velocity.y -= currentGravity * dt;
            velocity.y = Mathf.Max(velocity.y, -maxFallSpeed);
        }

        private void HandleThrusters()
        {
            // Só ligam segurando o pulo por um tempo. Soltar desliga na hora, e a contagem recomeça.
            jumpHeldTime = gameInput.JumpHeld ? jumpHeldTime + dt : 0f;
            isHovering = !isGrounded && velocity.y <= 0f && currentFuel > 0f && jumpHeldTime >= thrusterHoldTime && !IsSlamming;

            if (isHovering)
            {
                // A gravidade deste frame já está em velocity.y.
                float neededAccel = (hoverTargetVelocity - velocity.y) / dt;
                velocity.y += Mathf.Clamp(neededAccel, 0f, thrusterMaxAccel) * dt;
                currentFuel -= fuelDrainPerSecond * dt;
            }
            else if (isGrounded)
            {
                currentFuel += fuelRegenPerSecond * dt;
            }

            currentFuel = Mathf.Clamp(currentFuel, 0f, maxFuel * FuelScale);
        }

        private Vector3 GetCameraForward()
        {
            return new Vector3(cameraPivot.forward.x, 0f, cameraPivot.forward.z).normalized;
        }

        private void UpdateMovementContext()
        {
            
            currentMoveAccel = isGrounded ? moveAccel : airMoveAccel;
            currentMaxSpeed  = (isGrounded ? maxSpeed : airMaxSpeed) * SpeedScale;
            currentTurnSpeed = isGrounded ? turnSpeed : airTurnSpeed;
            currentDragSpeed = isGrounded ? dragSpeed : airDragSpeed;
            
        }

        private void HandleDash()
        {

            if (!dashRequested) return;
            
            dashRequested = false;
            
            if (Time.time - lastDashTime < dashCooldown) return;
            if (DashGate != null && !DashGate()) return;
            
            Vector3 dashDir = lastMoveDir;
            if (dashDir.sqrMagnitude < 0.01f)
            {
                dashDir = GetCameraForward(); // parado, o mecha pode estar virado para outro lado
            }
            dashDir.Normalize();

            ApplyExternalImpulse(dashDir * (ZeroGravity.Active ? flyDashImpulse : dashImpulse), dashControlTime );
            lastDashTime = Time.time;
            OnDashExecuted?.Invoke(this, EventArgs.Empty);

        }

        private const float AttackTurnScale = 2.5f; // atirando de costas para a câmera, o mecha vira mais rápido

        private void HandleRotation()
        {
            // Parado e sem atirar, só a câmera gira. Andando, no dash ou atirando, o mecha vira para onde ela olha.
            bool attacking = AttackGate != null && AttackGate();
            IsFacingCamera = attacking || IsMoveHeld || externalForceTimer > 0f;
            if (!IsFacingCamera) return;

            Quaternion targetRotation = Quaternion.LookRotation(GetCameraForward(), Vector3.up);
            float t = 1f - Mathf.Exp(-rotateSpeed * (attacking ? AttackTurnScale : 1f) * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
        }
        
        
        private void OnJump_Action(object sender, EventArgs e)
        {
            lastJumpPressedTime = Time.time;
        }

        // No ar, o botão de descer joga o mecha no chão. Na Órbita ele só desce, e quem cuida disso é o Fly.
        private void OnDescend_Action(object sender, EventArgs e)
        {
            if (ZeroGravity.Active || isGrounded || IsSlamming) return;
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, slamMinHeight + 0.5f, groundLayers, QueryTriggerInteraction.Ignore)) return;
            IsSlamming = true;
            slamStartHeight = transform.position.y;
            velocity = new Vector3(velocity.x * slamKeepSpeed, -slamSpeed, velocity.z * slamKeepSpeed);
            OnSlamStarted?.Invoke(this, EventArgs.Empty);
        }

        public void OnDash_Action(object sender, EventArgs e)
        {
            
            dashRequested = true;
            
        }

        public void ApplyMove()
        {
            
            CollisionFlags flags = controller.Move(velocity * dt);

            bool hitCeiling = (flags & CollisionFlags.Above) != 0;
            if (hitCeiling && velocity.y > 0f) velocity.y = 0f;

        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (ZeroGravity.Active)
            {
                // Sem chão, qualquer superfície é parede.
                float into = Vector3.Dot(velocity, hit.normal);
                if (into < 0f) velocity -= hit.normal * into;
                return;
            }

            // Encostado na parede, some só com a parte da velocidade que vai contra ela.
            float minNormalY = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
            if (hit.normal.y >= minNormalY || Mathf.Abs(hit.normal.y) > 0.9f) return;

            Vector3 wallNormal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
            float intoWall = Vector3.Dot(velocity, wallNormal);
            if (intoWall < 0f) velocity -= wallNormal * intoWall;
        }
        
        
        

        public void ApplyExternalImpulse(Vector3 velocityChange, float controlLossTime)
        {
            velocity += velocityChange;            
            externalForceTimer = Mathf.Max(externalForceTimer, controlLossTime);
            
        }

        public void CalculateDeltaTime()
        {
            dt = Time.deltaTime; 
            if (dt <= 0f) return; 
        }
        
        
        private void OnDestroy()
             {
                 if (Instance == this) Instance = null;
             }
        
    }
