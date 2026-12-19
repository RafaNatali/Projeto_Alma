using System;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    public static Player Instance { get; private set; }

    [Header("Componentes")]
    [SerializeField, ReadOnly] private CharacterController controller;
    [SerializeField] private GameInput gameInput;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform playerVisual;

    [Header("Movimento")]
    [SerializeField] private float moveAccel = 60f;
    [SerializeField] private float maxSpeed = 20f;
    [SerializeField] private float dragSpeed = 80f;
    [SerializeField] private float overSpeedDecel = 30f;
    [SerializeField] private float rotateSpeed = 12f;
    [SerializeField, Range(1f, 40f)] private float turnSpeed = 6f;
    private Vector3 lastMoveDir;

    [Header("Dash")]
    [SerializeField] private float dashImpulse = 30f;
    [SerializeField] private float dashControlTime = 0.5f;
    [SerializeField] private float dashCooldown = 0.8f;
    private float lastDashTime = float.NegativeInfinity;
    private bool dashRequested;

    [Header("Jump & Gravidade")]
    [SerializeField] private float jumpSpeed = 7.15f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float groundedStickForce = -2f;
    [SerializeField] private float groundCheckDistance = 0.12f;
    [SerializeField] private LayerMask groundLayers = ~0;
    private bool jumpRequested;

    [Header("Movimento / Air Modifiers")]
    [SerializeField, Range(0f, 2f)] private float airMoveAccelModifier = 0.6f;
    [SerializeField, Range(0f, 2f)] private float airMaxSpeedModifier = 1f;
    [SerializeField, Range(0f, 2f)] private float airTurnSpeedModifier = 0.5f;
    [SerializeField, Range(0f, 2f)] private float airDragSpeedModifier = 0.2f;

    private float AirMoveAccel => airMoveAccelModifier * moveAccel;
    private float AirMaxSpeed => airMaxSpeedModifier * maxSpeed;
    private float AirTurnSpeed => airTurnSpeedModifier * turnSpeed;
    private float AirDragSpeed => airDragSpeedModifier * dragSpeed;

    [Header("Impulsos externos")]
    [SerializeField, Range(0f, 1f)] private float controlDuringExternal = 0.1f;
    [SerializeField] private float externalForceTimer;

    [Header("Estados")]
    [SerializeField, ReadOnly] private bool isJumping;
    [SerializeField, ReadOnly] private bool isGrounded;
    [SerializeField, ReadOnly] private float HorizontalSpeedDebug;
    [SerializeField, ReadOnly] private float VerticalSpeedDebug;

    private Vector3 velocity;
    private readonly RaycastHit[] groundHitBuffer = new RaycastHit[8];

    public event Action OnDashExecuted;

    public bool IsGrounded => isGrounded;
    public bool IsJumping => isJumping;
    public Vector3 Velocity => velocity;
    public float HorizontalSpeed => new Vector3(velocity.x, 0f, velocity.z).magnitude;
    public float MaxSpeed => maxSpeed;
    public Transform VisualTransform => playerVisual != null ? playerVisual : transform;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (playerVisual == null)
        {
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) playerVisual = anim.transform;
        }

        if (Instance != null && Instance != this)
        {
            Debug.LogError("There is more than one Player instance!");
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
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
        float dt = Time.deltaTime;
        if (dt <= 0f || controller == null || !controller.enabled) return;

        UpdateGroundedState();
        HandleMovement(dt);
        HandleRotation(dt);
        HandleDash();
        HandleJumpAndGravity(dt);

        CollisionFlags flags = controller.Move(velocity * dt);
        ResolveMoveCollisions(flags);

        HorizontalSpeedDebug = new Vector3(velocity.x, 0f, velocity.z).magnitude;
        VerticalSpeedDebug = velocity.y;
    }

    private void UpdateGroundedState()
    {
        bool grounded = controller.isGrounded;

        if (!grounded && velocity.y <= 0f)
        {
            grounded = CheckGroundBelow();
        }

        isGrounded = grounded;

        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = groundedStickForce;
            isJumping = false;
        }
    }

    private bool CheckGroundBelow()
    {
        float radius = Mathf.Max(0.05f, controller.radius * 0.9f);
        Vector3 worldCenter = transform.TransformPoint(controller.center);
        float bottomOffset = Mathf.Max(0f, controller.height * 0.5f - controller.radius);
        Vector3 origin = worldCenter + Vector3.down * bottomOffset;
        float castDistance = controller.skinWidth + groundCheckDistance;

        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            radius,
            Vector3.down,
            groundHitBuffer,
            castDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore);

        float maxSlopeCos = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
        for (int i = 0; i < hitCount; i++)
        {
            Transform hitTransform = groundHitBuffer[i].transform;
            if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;
            if (groundHitBuffer[i].normal.y >= maxSlopeCos) return true;
        }

        return false;
    }

    private void HandleMovement(float dt)
    {
        if (cameraPivot == null || gameInput == null) return;

        Vector3 forwardDir = new Vector3(cameraPivot.forward.x, 0f, cameraPivot.forward.z);
        if (forwardDir.sqrMagnitude > 0.0001f) forwardDir.Normalize();
        else forwardDir = transform.forward;

        Vector3 rightDir = new Vector3(cameraPivot.right.x, 0f, cameraPivot.right.z);
        if (rightDir.sqrMagnitude > 0.0001f) rightDir.Normalize();
        else rightDir = transform.right;

        Vector2 moveInput = gameInput.MoveInput;
        Vector3 moveDir = Vector3.ClampMagnitude(rightDir * moveInput.x + forwardDir * moveInput.y, 1f);

        float activeAccel = isGrounded ? moveAccel : AirMoveAccel;
        float activeMaxSpeed = isGrounded ? maxSpeed : AirMaxSpeed;
        float activeTurnSpeed = isGrounded ? turnSpeed : AirTurnSpeed;
        float activeDragSpeed = isGrounded ? dragSpeed : AirDragSpeed;

        Vector3 horizontalVel = new Vector3(velocity.x, 0f, velocity.z);
        Vector3 targetVel = moveDir * activeMaxSpeed;
        Vector3 diffVel = targetVel - horizontalVel;

        float maxAccel;
        if (moveInput.sqrMagnitude < 0.01f)
        {
            maxAccel = activeDragSpeed;
        }
        else if (horizontalVel.magnitude > activeMaxSpeed && Vector3.Dot(horizontalVel, moveDir) > 0.01f)
        {
            maxAccel = overSpeedDecel;
        }
        else if (Vector3.Dot(horizontalVel, moveDir) < 0f)
        {
            maxAccel = activeAccel * activeTurnSpeed;
        }
        else
        {
            maxAccel = activeAccel;
        }

        if (externalForceTimer > 0f)
        {
            externalForceTimer = Mathf.Max(0f, externalForceTimer - dt);
            maxAccel *= controlDuringExternal;
        }

        horizontalVel += Vector3.ClampMagnitude(diffVel, maxAccel * dt);
        velocity.x = horizontalVel.x;
        velocity.z = horizontalVel.z;

        lastMoveDir = moveDir;
    }

    private void HandleDash()
    {
        if (!dashRequested) return;
        dashRequested = false;

        if (Time.time - lastDashTime < dashCooldown) return;

        Vector3 dashDir = lastMoveDir;
        if (dashDir.sqrMagnitude < 0.01f && cameraPivot != null)
        {
            dashDir = new Vector3(cameraPivot.forward.x, 0f, cameraPivot.forward.z);
        }

        if (dashDir.sqrMagnitude < 0.0001f)
        {
            dashDir = transform.forward;
        }

        dashDir.Normalize();
        AlignVisualToCameraImmediate();
        ApplyExternalImpulse(dashDir * dashImpulse, dashControlTime);
        lastDashTime = Time.time;
        OnDashExecuted?.Invoke();
    }

    private void HandleJumpAndGravity(float dt)
    {
        if (jumpRequested)
        {
            jumpRequested = false;
            if (isGrounded)
            {
                velocity.y = jumpSpeed;
                isGrounded = false;
                isJumping = true;
            }
        }

        if (!isGrounded)
        {
            velocity.y += gravity * dt;
        }
    }

    private void ResolveMoveCollisions(CollisionFlags flags)
    {
        if ((flags & CollisionFlags.Below) != 0 && velocity.y < 0f)
        {
            isGrounded = true;
            isJumping = false;
            velocity.y = groundedStickForce;
        }

        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f)
        {
            velocity.y = 0f;
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Remove a componente horizontal da velocidade empurrando contra paredes íngremes
        // para que o dash ou movimento deslize suavemente sem acumular velocidade na parede.
        float maxSlopeCos = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
        if (hit.normal.y >= maxSlopeCos) return;

        Vector3 wallNormal = new Vector3(hit.normal.x, 0f, hit.normal.z);
        if (wallNormal.sqrMagnitude < 0.0001f) return;
        wallNormal.Normalize();

        Vector3 horizontalVel = new Vector3(velocity.x, 0f, velocity.z);
        float intoWall = Vector3.Dot(horizontalVel, wallNormal);
        if (intoWall < 0f)
        {
            horizontalVel -= wallNormal * intoWall;
            velocity.x = horizontalVel.x;
            velocity.z = horizontalVel.z;
        }
    }

    private void HandleRotation(float dt)
    {
        if (cameraPivot == null || gameInput == null) return;

        // Só rotaciona o mecha quando há input de movimento (frente, strafe lateral ou ré).
        // Andar para frente alinha com a câmera; strafe lateral e andar de ré mantêm o mecha olhando para frente (direção da câmera).
        // Quando parado, o mecha não gira para permitir orbitar a câmera livremente.
        if (gameInput.MoveInput.sqrMagnitude < 0.01f) return;

        Vector3 cameraForward = new Vector3(cameraPivot.forward.x, 0f, cameraPivot.forward.z);
        if (cameraForward.sqrMagnitude < 0.0001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(cameraForward.normalized, Vector3.up);
        Transform visual = VisualTransform;
        float t = 1f - Mathf.Exp(-rotateSpeed * dt);
        visual.rotation = Quaternion.Slerp(visual.rotation, targetRotation, t);
    }

    private void AlignVisualToCameraImmediate()
    {
        if (cameraPivot == null) return;

        Vector3 cameraForward = new Vector3(cameraPivot.forward.x, 0f, cameraPivot.forward.z);
        if (cameraForward.sqrMagnitude < 0.0001f) return;

        VisualTransform.rotation = Quaternion.LookRotation(cameraForward.normalized, Vector3.up);
    }

    private void OnJump_Action(object sender, EventArgs e)
    {
        jumpRequested = true;
    }

    public void OnDash_Action(object sender, EventArgs e)
    {
        dashRequested = true;
    }

    public void ApplyExternalImpulse(Vector3 velocityChange, float controlLossTime)
    {
        velocity += velocityChange;

        if (velocityChange.y > 0f)
        {
            isGrounded = false;
        }

        externalForceTimer = Mathf.Max(externalForceTimer, controlLossTime);
    }
}
