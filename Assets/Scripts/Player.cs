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
        [SerializeField] private float moveSpeed = 50f;
        [SerializeField] private float maxSpeed = 20f;
        [SerializeField] private float dragSpeed = 4f;
        [SerializeField] private float rotateSpeed = 1f;
        [SerializeField] [Range(1,10f)]private float turnSpeed = 1f;
        
        [Header("Movimento / Air Modifiers ")]
        [SerializeField] [Range(0,10f)] private float airMoveSpeedModifier= 50f;  private float airMoveSpeed => airMoveSpeedModifier * moveSpeed;
        [SerializeField] [Range(0,10f)] private float airMaxSpeedModifier = 100f; private float airMaxSpeed => airMaxSpeedModifier * maxSpeed;
        [SerializeField] [Range(0,10f)] private float airTurnSpeedModifier = 3f;  private float airTurnSpeed => airTurnSpeedModifier * turnSpeed;
        [SerializeField] [Range(0,10f)] private float airDragSpeedModifier = 3f;  private float airDragSpeed => airDragSpeedModifier * dragSpeed;
        
        
        [Header("Jump")]
        [SerializeField] private float jumpForce = 300f;
        
       
        [Header("Estados")]
        [SerializeField,ReadOnly] private bool isJumping;
        [SerializeField,ReadOnly] private bool isGrounded;

        
        
        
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
            }
        }
        
        private void OnDisable()
        {
            if (gameInput != null)
            {
                gameInput.OnJumpAction -= OnJump_Action;
            }
        }

        
        private void FixedUpdate()
        {
            HandleMovement();
        }
        

        private void HandleMovement()
        {
            Vector3 forwardDir = new Vector3(cameraPivot.forward.x, 0 , cameraPivot.forward.z).normalized;
            Vector3 rightDir = new Vector3(cameraPivot.right.x, 0 , cameraPivot.right.z).normalized;
            
            
            Vector2 moveInput = gameInput.MoveInput;
            Vector3 moveDir = (rightDir * moveInput.x + forwardDir *moveInput.y).normalized;
            
            
            Vector3 actualVelocity = rb.linearVelocity;
            Vector3 horizontalSpeed = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            Vector3 stopVelocity = new Vector3( 0 , actualVelocity.y,  0);
            float inDirVelocity = Vector3.Dot(horizontalSpeed, moveDir);
            float accelRoom = (maxSpeed - inDirVelocity) / Time.fixedDeltaTime;
            
            if (moveInput.sqrMagnitude == 0)
            {
                rb.linearVelocity = Vector3.Lerp(actualVelocity,  stopVelocity, dragSpeed *Time.fixedDeltaTime );
            }
            
            else
            {
                if (accelRoom <= 0f) return;
               
                    if (Vector3.Dot(horizontalSpeed, moveDir) < 0)
                    {
                        float clampedAccel = Mathf.Min( moveSpeed * turnSpeed, accelRoom);
                        rb.AddForce(moveDir * clampedAccel, ForceMode.Acceleration);
                    }

                    else
                    {
                        float clampedAccel = Mathf.Min( moveSpeed, accelRoom);
                        rb.AddForce(moveDir * clampedAccel, ForceMode.Acceleration);;
                    }
                    
            }
            
        }
        
        
        private void OnJump_Action(object sender, EventArgs e)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            
        }
        
        
        
        
    }
