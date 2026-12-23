using System;
using UnityEngine;

namespace TesteFPS
{
    // Cockpit preso à câmera. É pequeno e fica colado nela, por isso não atravessa paredes.
    [DefaultExecutionOrder(105)]
    public class CockpitView : MonoBehaviour
    {
        private static readonly int Aim = Animator.StringToHash("Aim");
        private static readonly int FireL = Animator.StringToHash("FireL");
        private static readonly int FireR = Animator.StringToHash("FireR");
        private static readonly int Missile = Animator.StringToHash("Missile");
        private static readonly int Dash = Animator.StringToHash("Dash");

        [Header("Componentes")]
        [SerializeField] private Transform rig;    // cabine inteira
        [SerializeField] private Transform arms;   // só os braços: balançam mais
        [SerializeField] private Animator animator;
        [SerializeField] private Player player;
        [SerializeField] private ThirdPersonCameraController look;
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;

        [Header("Balanço")]
        [Tooltip("Quanto os braços atrasam ao girar a câmera.")]
        [SerializeField] private float swayAmount = 0.9f;
        [SerializeField] private float maxSway = 5f;
        [Tooltip("Quanto a velocidade empurra a cabine (unidades do cockpit).")]
        [SerializeField] private float inertia = 0.0022f;

        private Vector2 sway;
        private Vector3 offset;
        private float appear;
        private bool visible;

        private void OnEnable()
        {
            weapons.OnFired += Weapons_Fired;
            missiles.OnLaunched += Missiles_Launched;
            player.OnDashExecuted += Player_Dash;
        }

        private void OnDisable()
        {
            weapons.OnFired -= Weapons_Fired;
            missiles.OnLaunched -= Missiles_Launched;
            player.OnDashExecuted -= Player_Dash;
        }

        public void SetVisible(bool value)
        {
            visible = value;
            rig.gameObject.SetActive(value);
            appear = 0f;
        }

        private void Weapons_Fired(int side) { if (visible) animator.SetTrigger(side == 0 ? FireL : FireR); }
        private void Missiles_Launched() { if (visible) animator.SetTrigger(Missile); }
        private void Player_Dash(object sender, EventArgs e) { if (visible) animator.SetTrigger(Dash); }

        private void LateUpdate()
        {
            if (!visible) return;
            float dt = Time.deltaTime;
            appear = Mathf.MoveTowards(appear, 1f, dt / 0.3f);
            float enter = 1f - Mathf.Pow(1f - appear, 3f);

            float aim = CameraFeel.Instance.AimBlend;
            animator.SetFloat(Aim, aim);

            Vector2 wanted = Vector2.ClampMagnitude(-look.LookDelta * swayAmount, maxSway) * (1f - aim * 0.6f);
            sway = Vector2.Lerp(sway, wanted, 1f - Mathf.Exp(-10f * dt));

            Vector3 local = Camera.main.transform.InverseTransformDirection(Player.Instance.Velocity);
            Vector3 push = Vector3.ClampMagnitude(-local * inertia, 0.07f);
            offset = Vector3.Lerp(offset, push, 1f - Mathf.Exp(-7f * dt));

            // O FOV muda no dash e na mira. A cabine recua ou avança para continuar do mesmo tamanho na tela.
            float fovScale = Mathf.Tan(Camera.main.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(65f * 0.5f * Mathf.Deg2Rad);
            float keep = Mathf.Lerp(1f, fovScale, 0.8f);
            rig.localScale = new Vector3(keep, keep, 1f);
            rig.localPosition = offset * 0.4f + Vector3.down * ((1f - enter) * 0.8f);
            rig.localRotation = Quaternion.Euler(sway.y * 0.15f, sway.x * 0.15f, -local.x * 0.06f);
            arms.localPosition = offset;
            arms.localRotation = Quaternion.Euler(sway.y, sway.x, sway.x * 0.5f);
        }
    }
}
