using UnityEngine;

public class PlayerAnimator : MonoBehaviour
{
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveYHash = Animator.StringToHash("MoveY");
    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int DashHash = Animator.StringToHash("Dash");
    private static readonly int ShootHash = Animator.StringToHash("Shoot");

    [Header("Componentes")]
    [SerializeField] private Player player;
    [SerializeField] private Animator animator;

    [Header("Suavização")]
    [SerializeField, Range(0.01f, 0.3f)] private float moveDampTime = 0.08f;
    [SerializeField, Range(0.01f, 0.3f)] private float verticalDampTime = 0.06f;
    [SerializeField, Range(0f, 0.1f)] private float idleThreshold = 0.02f;

    [Header("Debug")]
    [SerializeField, ReadOnly] private float moveXDebug;
    [SerializeField, ReadOnly] private float moveYDebug;
    [SerializeField, ReadOnly] private float verticalSpeedDebug;

    private void Reset()
    {
        ResolveReferences();
    }

    private void Awake()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (player == null)
        {
            player = GetComponent<Player>() ?? GetComponentInParent<Player>();
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        }
    }

    private void OnEnable()
    {
        if (player != null)
        {
            player.OnDashExecuted += HandleDashExecuted;
        }
    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.OnDashExecuted -= HandleDashExecuted;
        }
    }

    private void Update()
    {
        if (player == null || animator == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 velocity = player.Velocity;
        Vector3 horizontalVel = new Vector3(velocity.x, 0f, velocity.z);
        Vector3 localVel = player.VisualTransform.InverseTransformDirection(horizontalVel);

        float invMaxSpeed = 1f / Mathf.Max(0.01f, player.MaxSpeed);
        float targetX = Mathf.Clamp(localVel.x * invMaxSpeed, -1f, 1f);
        float targetY = Mathf.Clamp(localVel.z * invMaxSpeed, -1f, 1f);

        if (targetX * targetX + targetY * targetY < idleThreshold * idleThreshold)
        {
            targetX = 0f;
            targetY = 0f;
        }

        animator.SetFloat(MoveXHash, targetX, moveDampTime, dt);
        animator.SetFloat(MoveYHash, targetY, moveDampTime, dt);
        animator.SetFloat(VerticalSpeedHash, velocity.y, verticalDampTime, dt);
        animator.SetBool(IsGroundedHash, player.IsGrounded);

        moveXDebug = animator.GetFloat(MoveXHash);
        moveYDebug = animator.GetFloat(MoveYHash);
        verticalSpeedDebug = animator.GetFloat(VerticalSpeedHash);
    }

    private void HandleDashExecuted()
    {
        if (animator == null) return;
        animator.SetTrigger(DashHash);
    }

    public void TriggerShoot()
    {
        if (animator == null) return;
        animator.SetTrigger(ShootHash);
    }
}
