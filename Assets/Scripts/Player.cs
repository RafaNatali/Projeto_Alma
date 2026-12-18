    using System;
    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    public class Player : MonoBehaviour
    {
        
        public static Player Instance { get; private set; }

        
        [Header("Componentes")]
        [SerializeField,ReadOnly] private Rigidbody rb;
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
        
        [Header("Dash")] 
        [SerializeField] private float dashImpulse = 15f;
        [SerializeField] private float dashControlTime = 0.25f;
        [SerializeField] private float dashCooldown = 0.8f;
        private float lastDashTime = float.NegativeInfinity;
        private bool dashResquested;
        
        [Header("Jump")]
        [SerializeField] private float jumpForce = 300f;
        
        
        [Header("Movimento / Air Modifiers ")]
        [SerializeField] [Range(0,10f)] private float airMoveAccelModifier= 50f;  private float airMoveAccel => airMoveAccelModifier * moveAccel;
        [SerializeField] [Range(0,10f)] private float airMaxSpeedModifier = 100f; private float airMaxSpeed => airMaxSpeedModifier * maxSpeed;
        [SerializeField] [Range(0,10f)] private float airTurnSpeedModifier = 3f;  private float airTurnSpeed => airTurnSpeedModifier * turnSpeed;
        [SerializeField] [Range(0,10f)] private float airDragSpeedModifier = 3f;  private float airDragSpeed => airDragSpeedModifier * dragSpeed;
        
        [Header("Impulsos externos")]
        [SerializeField] [Range(0,1f)] private float controlDuringExternal = 0.1f;
        [SerializeField] private float externalForceTimer;
       
        
        [Header("Estados")]
        [SerializeField,ReadOnly] private bool isJumping;
        [SerializeField,ReadOnly] private bool isGrounded;


        [SerializeField, ReadOnly] private float HorizontalSpeedDebug;
        
        
        
        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            
            if (Instance != null)
            {
                Debug.LogError("There is more than one Player instance!");
                Destroy(this);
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

        
        private void FixedUpdate()
        {
            HandleMovement();
            HandleDash();
        }
        

        private void HandleMovement()
        {
            
            
            Vector3 forwardDir = new Vector3(cameraPivot.forward.x, 0 , cameraPivot.forward.z).normalized;
            Vector3 rightDir = new Vector3(cameraPivot.right.x, 0 , cameraPivot.right.z).normalized;

            Vector2 moveInput = gameInput.MoveInput;
            Vector3 moveDir = Vector3 .ClampMagnitude(rightDir * moveInput.x + forwardDir *moveInput.y , 1.0f);
            
            Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            Vector3 targetVel = moveDir * maxSpeed;

            Vector3 diffVel = targetVel - horizontalVel;

            float maxAcel;

            if (moveInput.sqrMagnitude < 0.01f)
            {
                maxAcel = dragSpeed;
            }
            else if (horizontalVel.magnitude > maxSpeed && Vector3.Dot(horizontalVel, moveDir) > 0.01f)
            {
                maxAcel = overSpeedDecel;
            }
            
            else if (Vector3.Dot(horizontalVel, moveDir) < 0)
            {
                maxAcel = moveAccel * turnSpeed;
            }
            else
            {
                maxAcel = moveAccel;
            }

            if (externalForceTimer > 0f)
            {
                externalForceTimer -= Time.fixedDeltaTime;
                maxAcel *= controlDuringExternal;
            }
            
            
            Vector3 accel = diffVel / Time.fixedDeltaTime;
            accel = Vector3.ClampMagnitude(accel, maxAcel);
            rb.AddForce(accel, ForceMode.Acceleration);

            lastMoveDir = moveDir;

            HorizontalSpeedDebug = horizontalVel.magnitude;

            
        }

        private void HandleDash()
        {

            if (!dashResquested) return;
            
            dashResquested = false;
            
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
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            
        }

        public void OnDash_Action(object sender, EventArgs e)
        {
            
            dashResquested = true;
            
        }
        
        
        

        public void ApplyExternalImpulse(Vector3 velocityChange, float controlLossTime)
        {
            rb.AddForce(velocityChange, ForceMode.VelocityChange);
            
            externalForceTimer = Math.Max(externalForceTimer, controlLossTime);
            
        }
        
        
        
    }
