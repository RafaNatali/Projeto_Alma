using System;
using UnityEngine;

namespace TesteFPS
{
    // Lê o estado do Player e passa para o Animator. O Player não sabe que animação existe.
    [DefaultExecutionOrder(20)]
    public class PlayerAnimator : MonoBehaviour
    {
        private static readonly int MoveX = Animator.StringToHash("MoveX");
        private static readonly int MoveY = Animator.StringToHash("MoveY");
        private static readonly int VerticalSpeed = Animator.StringToHash("VerticalSpeed");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private static readonly int Hovering = Animator.StringToHash("Hovering");
        private static readonly int Dash = Animator.StringToHash("Dash");
        private static readonly int FireL = Animator.StringToHash("FireL");
        private static readonly int FireR = Animator.StringToHash("FireR");
        private static readonly int Missile = Animator.StringToHash("Missile");

        [SerializeField] private Animator animator;
        [SerializeField] private Player player;
        [SerializeField] private AimSystem aim;
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;
        [Tooltip("Braços que apontam para a mira: esquerdo, direito.")]
        [SerializeField] private Transform[] upperArms;
        [Tooltip("Depois do último tiro, os braços ficam levantados por este tempo (s).")]
        [SerializeField] private float armsHoldTime = 0.9f;

        private int armsLayer;
        private float armsWeight;

        private void Awake() => armsLayer = animator.GetLayerIndex("Bracos");

        private void OnEnable()
        {
            player.OnDashExecuted += Player_Dash;
            weapons.OnFired += Weapons_Fired;
            missiles.OnLaunched += Missiles_Launched;
        }

        private void OnDisable()
        {
            player.OnDashExecuted -= Player_Dash;
            weapons.OnFired -= Weapons_Fired;
            missiles.OnLaunched -= Missiles_Launched;
        }

        private void Player_Dash(object sender, EventArgs e) => animator.SetTrigger(Dash);
        private void Weapons_Fired(int side) => animator.SetTrigger(side == 0 ? FireL : FireR);
        private void Missiles_Launched() => animator.SetTrigger(Missile);

        private void Update()
        {
            Vector3 local = player.transform.InverseTransformDirection(player.Velocity) / player.MaxSpeed;
            animator.SetFloat(MoveX, local.x, 0.1f, Time.deltaTime);
            animator.SetFloat(MoveY, local.z, 0.1f, Time.deltaTime);
            animator.SetFloat(VerticalSpeed, player.Velocity.y);
            animator.SetBool(Grounded, player.IsGrounded);
            animator.SetBool(Hovering, player.IsHovering);

            bool raised = aim.IsAiming || Time.time - weapons.LastFireTime < armsHoldTime;
            armsWeight = Mathf.MoveTowards(armsWeight, raised ? 1f : 0f, Time.deltaTime / (raised ? 0.07f : 0.3f));
            animator.SetLayerWeight(armsLayer, Mathf.SmoothStep(0f, 1f, armsWeight));
        }

        // Depois do Animator: a pose aponta para a frente, e aqui os braços giram até o ponto de mira. O coice da animação continua.
        private void LateUpdate()
        {
            if (armsWeight <= 0f) return;
            foreach (Transform arm in upperArms)
            {
                Vector3 toAim = aim.AimPoint - arm.position;
                if (toAim.sqrMagnitude < 4f) continue;
                Quaternion turn = Quaternion.LookRotation(toAim) * Quaternion.Inverse(Quaternion.LookRotation(player.transform.forward));
                arm.rotation = Quaternion.Slerp(Quaternion.identity, turn, armsWeight) * arm.rotation;
            }
        }
    }
}
