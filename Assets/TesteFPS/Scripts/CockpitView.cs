using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TesteFPS
{
    // Cockpit e arma são desenhados por uma câmera própria, por cima do cenário. O FOV dela é fixo:
    // quando o do cenário abre no dash ou fecha na mira, a cabine e a arma não esticam. Também não atravessam paredes.
    [DefaultExecutionOrder(105)]
    public class CockpitView : MonoBehaviour
    {
        private static readonly int Aim = Animator.StringToHash("Aim");
        private static readonly int Fire = Animator.StringToHash("FireR");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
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
        [Tooltip("Câmera que desenha só o cockpit e a arma.")]
        [SerializeField] private Camera overlayCamera;
        [SerializeField] private Camera worldCamera;
        [Tooltip("A cabine foi modelada para um FOV maior: este valor converte os deslocamentos dela.")]
        [SerializeField] private float glassScale = 0.583f;

        [Header("Telas")]
        [SerializeField] private Renderer[] screens;
        [SerializeField] private Color screenTint = new Color(0.45f, 0.9f, 1f, 0.05f);
        [Tooltip("Cor da interferência ao levar dano.")]
        [SerializeField] private Color damageTint = new Color(1f, 0.38f, 0.2f, 0.4f);

        [Header("Balanço")]
        [Tooltip("Quanto os braços atrasam ao girar a câmera.")]
        [SerializeField] private float swayAmount = 0.9f;
        [SerializeField] private float maxSway = 5f;
        [Tooltip("Quanto a velocidade empurra a cabine (unidades do cockpit).")]
        [SerializeField] private float inertia = 0.0022f;

        public float Appear => appear;
        // Quanto a cabine saiu do lugar, em pixels do HUD: o que está projetado no vidro acompanha.
        public Vector2 GlassOffset { get; private set; }

        private Vector2 sway;
        private Vector3 offset;
        private float appear;
        private bool visible;
        private readonly float[] glitch = new float[6]; // uma por tela: frente, cima, esquerda x2, direita x2
        private int fireLayer = -1;
        private Vector3 slide;       // cabine empurrada pelo dash e pelos mísseis
        private Vector3 slideVelocity;
        private float dashGlow;
        private float hum;
        private MaterialPropertyBlock block;

        private void OnEnable()
        {
            weapons.OnFired += Weapons_Fired;
            missiles.OnLaunched += Missiles_Launched;
            player.OnDashExecuted += Player_Dash;
        }

        private void Start()
        {
            PlayerHealth.Instance.OnDamaged += PlayerDamaged;
            missiles.OnMissileFired += () => slideVelocity += Vector3.back * 0.45f;
        }

        // Só chiam as telas do lado do golpe: mostra de onde veio.
        private void PlayerDamaged(Vector3 origin)
        {
            Vector3 dir = Camera.main.transform.InverseTransformPoint(origin).normalized;
            bool behind = dir.z < -0.5f;
            if (dir.x < -0.35f || behind) glitch[2] = glitch[3] = 1f;
            if (dir.x > 0.35f || behind) glitch[4] = glitch[5] = 1f;
            if (!behind && Mathf.Abs(dir.x) <= 0.35f) glitch[0] = glitch[1] = 0.6f;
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
            overlayCamera.enabled = value;
            // O pós-processamento é aplicado uma vez só, pela última câmera que desenha.
            overlayCamera.GetUniversalAdditionalCameraData().renderPostProcessing = value;
            worldCamera.GetUniversalAdditionalCameraData().renderPostProcessing = !value;
            appear = 0f;
        }

        private void Weapons_Fired() { if (visible) animator.SetTrigger(Fire); }
        private void Missiles_Launched() { if (visible) animator.SetTrigger(Missile); }
        private void Player_Dash(object sender, EventArgs e)
        {
            if (!visible) return;
            animator.SetTrigger(Dash);
            Vector3 dir = Camera.main.transform.InverseTransformDirection(player.Velocity);
            dir.y = 0f;
            slideVelocity -= dir.normalized * 1.3f; // a cabine escorrega para o lado contrário
            dashGlow = 1f;
        }

        // As telas ligam uma depois da outra ao entrar no cockpit e chiam quando o mecha leva dano.
        private void UpdateScreens(float dt)
        {
            if (block == null) block = new MaterialPropertyBlock();
            dashGlow = Mathf.MoveTowards(dashGlow, 0f, dt / 0.15f);
            for (int i = 0; i < screens.Length; i++)
            {
                float on = Mathf.Clamp01(appear * 2.2f - i * 0.17f);
                float noise = Mathf.PerlinNoise(Time.time * 8f, i * 7.3f);
                glitch[i] = Mathf.MoveTowards(glitch[i], 0f, dt / 0.45f);
                Color color = Color.Lerp(new Color(0.01f, 0.05f, 0.07f, 1f), screenTint, on * on);
                color = Color.Lerp(color, damageTint, glitch[i] * Mathf.Lerp(0.4f, 1f, noise));
                if (i >= 2) color.a += dashGlow * 0.12f * CameraFeel.Instance.EffectScale;
                block.SetColor(BaseColor, color);
                screens[i].SetPropertyBlock(block);
            }
        }

        private void LateUpdate()
        {
            if (!visible) return;
            float dt = Mathf.Min(Time.deltaTime, 0.04f); // frame longo demais faria a mola da cabine disparar
            appear = Mathf.MoveTowards(appear, 1f, dt / 0.3f);
            float enter = 1f - Mathf.Pow(1f - appear, 3f);

            float aim = CameraFeel.Instance.AimBlend;
            animator.SetFloat(Aim, aim);
            // O cockpit começa desligado, e o Animator só conhece as camadas depois de ligar.
            if (fireLayer < 0) fireLayer = animator.GetLayerIndex("Tiro_R");
            animator.SetLayerWeight(fireLayer, 1f - aim * 0.5f); // mirando, metade do coice

            Vector2 wanted = Vector2.ClampMagnitude(-look.LookDelta * swayAmount, maxSway) * (1f - aim * 0.6f);
            sway = Vector2.Lerp(sway, wanted, 1f - Mathf.Exp(-10f * dt));

            Vector3 local = Camera.main.transform.InverseTransformDirection(Player.Instance.Velocity);
            Vector3 push = Vector3.ClampMagnitude(-local * inertia, 0.07f);
            offset = Vector3.Lerp(offset, push, 1f - Mathf.Exp(-7f * dt));

            // Propulsores ligados fazem a cabine vibrar.
            hum = Mathf.Lerp(hum, player.IsHovering ? 1f : 0f, 1f - Mathf.Exp(-8f * dt));
            Vector3 vibration = new Vector3(Mathf.PerlinNoise(Time.time * 31f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 37f) - 0.5f, 0f) * (0.006f * hum * CameraFeel.Instance.ShakeIntensity);
            slideVelocity += (-190f * slide - 20f * slideVelocity) * dt;
            slide += slideVelocity * dt;

            // O tremor de tiro, dano e explosão sacode a cabine, não a paisagem.
            float shake = CameraFeel.Instance.ShakeAmount;
            float t = Time.time * 18f;
            Vector3 noise = new Vector3(Mathf.PerlinNoise(t, 3.1f) - 0.5f, Mathf.PerlinNoise(7.7f, t) - 0.5f, Mathf.PerlinNoise(t, t * 0.3f) - 0.5f) * 2f;
            Vector3 move = offset * 0.25f + vibration + slide + noise * (0.03f * shake) + Vector3.down * (CameraFeel.Instance.LandingDip * 0.2f);
            rig.localPosition = move * glassScale;
            rig.localRotation = Quaternion.Euler(sway.y * 0.15f, sway.x * 0.15f, -local.x * 0.06f) * Quaternion.Euler(noise * (1.6f * shake));
            GlassOffset = Vector2.ClampMagnitude((Vector2)move * 700f + new Vector2(sway.x, -sway.y) * 1.5f, 34f);
            arms.localPosition = offset * 2.5f + slide * 1.5f + Vector3.down * ((1f - enter) * 1.6f);
            UpdateScreens(dt);
            arms.localRotation = Quaternion.Euler(sway.y, sway.x, sway.x * 0.5f);
        }
    }
}
