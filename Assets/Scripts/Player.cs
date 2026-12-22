    using System;
    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    public class Player : MonoBehaviour
    {
        
        public static Player Instance { get; private set; }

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
        
        [Header("Jump")]
        [SerializeField] private float jumpForce = 300f;
        
        
        [Header("Movimento / Air Modifiers ")]
        [SerializeField] [Range(0,2f)] private float airMoveAccelModifier = 0.5f;  private float airMoveAccel => airMoveAccelModifier * moveAccel;
        [SerializeField] [Range(0,2f)] private float airMaxSpeedModifier = 1f;     private float airMaxSpeed => airMaxSpeedModifier * maxSpeed;
        [SerializeField] [Range(0,2f)] private float airTurnSpeedModifier = 0.5f;  private float airTurnSpeed => airTurnSpeedModifier * turnSpeed;
        [SerializeField] [Range(0,2f)] private float airDragSpeedModifier = 0.5f;  private float airDragSpeed => airDragSpeedModifier * dragSpeed;
        
        [Header("Impulsos externos")]
        [SerializeField] [Range(0,1f)] private float controlDuringExternal = 0.1f;
        [SerializeField] private float externalForceTimer;

        [Header("Ground")]
        [SerializeField] private LayerMask groundLayers =0;
        [SerializeField] [Range(0,1f)] private float groundCheckDistance = 0.2f;
        [SerializeField] private float groundStickSpeed = 2f;
        [SerializeField, ReadOnly] private RaycastHit[] groundHits = new RaycastHit[8];
        private float lastGroundedTime = float.NegativeInfinity;
        
        
        [Header("Estados")]
        [SerializeField,ReadOnly] private bool isJumping;
        [SerializeField,ReadOnly] private bool isGrounded;
        [SerializeField, ReadOnly] private float currentMoveAccel;
        [SerializeField, ReadOnly] private float currentMaxSpeed;
        [SerializeField, ReadOnly] private float currentTurnSpeed;
        [SerializeField, ReadOnly] private float currentDragSpeed;


        [SerializeField, ReadOnly] private float horizontalSpeedDebug;
        
        
        
        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            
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
            }
        }
        
        private void OnDisable()
        {
            if (gameInput != null)
            {
                gameInput.OnJumpAction -= OnJump_Action;
                gameInput.OnDashAction -= OnDash_Action;
                
            }
        }

        
        private void Update()
        {
            CalculateDeltaTime();
            CheckGround();
            UpdateMovementContext();
            HandleMovement();
            HandleDash();
            ApplyMove();
        }
        

        private void HandleMovement()
        {
            
            
            Vector3 forwardDir = new Vector3(cameraPivot.forward.x, 0 , cameraPivot.forward.z).normalized;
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

            isGrounded = grounded;

            if (isGrounded)
            {
                lastGroundedTime = Time.time;
                if (velocity.y <= 0f)
                {
                    isJumping = false;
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

        private void UpdateMovementContext()
        {
            
            currentMoveAccel = isGrounded ? moveAccel : airMoveAccel;
            currentMaxSpeed  = isGrounded ? maxSpeed  : airMaxSpeed;
            currentTurnSpeed = isGrounded ? turnSpeed : airTurnSpeed;
            currentDragSpeed = isGrounded ? dragSpeed : airDragSpeed;
            
        }

        private void HandleDash()
        {

            if (!dashRequested) return;
            
            dashRequested = false;
            
            if (Time.time - lastDashTime < dashCooldown) return;
            
            Vector3 dashDir = lastMoveDir;
            if (dashDir.sqrMagnitude < 0.01f)
            {
                dashDir = new Vector3(cameraPivot.forward.x, 0, cameraPivot.forward.z);
            }
            dashDir.Normalize();

            ApplyExternalImpulse(dashDir * dashImpulse, dashControlTime );
            lastDashTime = Time.time;

        }

        void HandleRotation()
        {
            
            
        }
        
        
        private void OnJump_Action(object sender, EventArgs e)
        {
            
        }

        public void OnDash_Action(object sender, EventArgs e)
        {
            
            dashRequested = true;
            
        }

        public void ApplyMove()
        {
            
            controller.Move(velocity * dt);

        }
        
        
        

        public void ApplyExternalImpulse(Vector3 velocityChange, float controlLossTime)
        {
            velocity += velocityChange;            
            externalForceTimer = Mathf.Max(externalForceTimer, controlLossTime);
            
        }

        public void CalculateDeltaTime()
        {
            float dt = Time.deltaTime; 
            if (dt <= 0f) return; 
        }
        
        
        private void OnDestroy()
             {
                 if (Instance == this) Instance = null;
             }
        
    }
