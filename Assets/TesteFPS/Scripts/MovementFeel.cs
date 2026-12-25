using System;
using UnityEngine;

namespace TesteFPS
{
    // Resposta visual e sonora do movimento: dash, pouso, pulo e propulsores.
    public class MovementFeel : MonoBehaviour
    {
        [SerializeField] private Player player;
        [Tooltip("Chamas nos pés, nas costas etc.")]
        [SerializeField] private ParticleSystem[] thrusters;
        [Header("Propulsores das costas ao planar")]
        [Tooltip("Os que abrem ao planar. Também fazem parte da lista de cima.")]
        [SerializeField] private ParticleSystem[] backThrusters;
        [Tooltip("Abertura do jato: normal e planando (graus).")]
        [SerializeField] private Vector2 backAngle = new Vector2(6f, 11f);
        [Tooltip("Tamanho da chama planando, em relação ao normal.")]
        [SerializeField] private float backScale = 2.2f;
        [Tooltip("Velocidade da chama planando (m/s).")]
        [SerializeField] private float backSpeed = 5f;
        [Tooltip("Partículas por segundo planando.")]
        [SerializeField] private float backRate = 320f;

        [Header("Dash e poeira")]
        [Tooltip("Riscos de velocidade em volta da câmera. Correm no sentido contrário ao dash.")]
        [SerializeField] private ParticleSystem speedLines;
        [Tooltip("Distância à frente da câmera onde os riscos aparecem (m).")]
        [SerializeField] private float linesAhead = 12f;
        [SerializeField] private AudioSource thrusterLoop;

        [Tooltip("Rastros dos propulsores, só no dash.")]
        [SerializeField] private TrailRenderer[] dashTrails;
        [Tooltip("Poeira levantada ao planar perto do chão.")]
        [SerializeField] private ParticleSystem hoverDust;
        [SerializeField] private LayerMask groundMask = 1;

        private float boost;
        private float hoverBlend; // 0 = normal, 1 = planando
        private Vector3[] backBaseScale;
        private float trailTimer;

        private void Awake()
        {
            backBaseScale = new Vector3[backThrusters.Length];
            for (int i = 0; i < backThrusters.Length; i++) backBaseScale[i] = backThrusters[i].transform.localScale;
        }

        private void OnEnable()
        {
            player.OnAirJumped += Player_AirJumped;
            player.OnDashExecuted += Player_Dash;
            player.OnLanded += Player_Landed;
            player.OnSlamStarted += Player_SlamStarted;
            player.OnJumped += Player_Jumped;
        }

        private void OnDisable()
        {
            player.OnAirJumped -= Player_AirJumped;
            player.OnDashExecuted -= Player_Dash;
            player.OnLanded -= Player_Landed;
            player.OnSlamStarted -= Player_SlamStarted;
            player.OnJumped -= Player_Jumped;
        }

        private void Player_Dash(object sender, EventArgs e)
        {
            TesteAssets assets = TesteAssets.Instance;
            boost = 1f;
            CameraFeel.Instance.DashKick();
            CameraFeel.Instance.Shake(0.45f);
            CameraFeel.Instance.Rumble(0.45f, 0.25f, 0.15f);
            trailTimer = 0.25f;
            assets.Play2D(assets.dash, 0.8f);
            Vector3 dir = new Vector3(player.Velocity.x, player.IsFlying ? player.Velocity.y : 0f, player.Velocity.z);
            if (dir.sqrMagnitude <= 1f) return;
            speedLines.transform.rotation = Quaternion.LookRotation(dir); // só muda no próximo dash, mesmo se a câmera girar
            assets.Vfx(assets.dashBurst, player.transform.position + Vector3.up * 1.7f, Quaternion.LookRotation(-dir), 1f, 1f);
        }

        private void Player_Landed(object sender, float fallSpeed)
        {
            if (fallSpeed < 5f) return;
            float force = Mathf.InverseLerp(5f, 25f, fallSpeed);
            TesteAssets assets = TesteAssets.Instance;
            CameraFeel.Instance.Land(force);
            assets.Play2D(assets.landing, Mathf.Lerp(0.35f, 0.9f, force));
            assets.Vfx(assets.landingSmoke, player.transform.position + Vector3.up * 0.1f, Quaternion.identity, Mathf.Lerp(0.6f, 1.2f, force), 1.5f);
        }

        private void Player_Jumped(object sender, EventArgs e)
        {
            boost = Mathf.Max(boost, 0.7f);
            TesteAssets.Instance.Play2D(TesteAssets.Instance.dash, 0.35f);
        }

        // Descida com impacto: um jato para cima empurra o mecha para o chão. O impacto fica no SlamAttack.
        private void Player_SlamStarted(object sender, EventArgs e)
        {
            boost = 1f;
            trailTimer = 0.3f;
            TesteAssets assets = TesteAssets.Instance;
            assets.Play2D(assets.dash, 0.7f);
            CameraFeel.Instance.Rumble(0.3f, 0.3f, 0.1f);
            assets.Vfx(assets.dashBurst, player.transform.position + Vector3.up * 3f, Quaternion.LookRotation(Vector3.up), 1f, 1f);
        }

        // Pulo duplo: jato forte para baixo.
        private void Player_AirJumped(object sender, EventArgs e)
        {
            boost = 1f;
            CameraFeel.Instance.Rumble(0.3f, 0.2f, 0.1f);
            TesteAssets assets = TesteAssets.Instance;
            assets.Vfx(assets.dashBurst, player.transform.position + Vector3.up * 0.3f, Quaternion.LookRotation(Vector3.down), 0.8f, 1f);
        }

        // Planando, os jatos das costas abrem em leque e crescem. Os dos pés não mudam.
        private void UpdateBackThrusters()
        {
            hoverBlend = Mathf.MoveTowards(hoverBlend, player.IsHovering ? 1f : 0f, Time.deltaTime / 0.15f);
            for (int i = 0; i < backThrusters.Length; i++)
            {
                ParticleSystem system = backThrusters[i];
                system.transform.localScale = backBaseScale[i] * Mathf.Lerp(1f, backScale, hoverBlend);
                ParticleSystem.ShapeModule shape = system.shape;
                shape.angle = Mathf.Lerp(backAngle.x, backAngle.y, hoverBlend);
                if (hoverBlend <= 0f) continue;
                ParticleSystem.EmissionModule emission = system.emission;
                emission.rateOverTime = Mathf.Lerp(emission.rateOverTime.constant, backRate, hoverBlend);
                ParticleSystem.MainModule main = system.main;
                main.startSpeed = Mathf.Lerp(main.startSpeed.constant, backSpeed, hoverBlend);
            }
        }

        private void Update()
        {
            boost = Mathf.MoveTowards(boost, 0f, Time.deltaTime / 0.45f);
            float power = Mathf.Max(boost, player.IsHovering ? 0.85f : 0f);
            foreach (ParticleSystem system in thrusters)
            {
                ParticleSystem.EmissionModule emission = system.emission;
                emission.rateOverTime = Mathf.Lerp(12f, 70f, power);
                ParticleSystem.MainModule main = system.main;
                main.startSpeed = Mathf.Lerp(1.5f, 7f, power);
            }

            UpdateBackThrusters();

            trailTimer -= Time.deltaTime;
            bool showTrail = trailTimer > 0f;
            foreach (TrailRenderer trail in dashTrails) trail.emitting = showTrail;

            RaycastHit ground = default;
            bool dusty = player.IsHovering && !player.IsFlying && Physics.Raycast(player.transform.position + Vector3.up * 0.5f, Vector3.down, out ground, 4.5f, groundMask, QueryTriggerInteraction.Ignore);
            ParticleSystem.EmissionModule dust = hoverDust.emission;
            dust.rateOverTime = dusty ? 15f : 0f;
            if (dusty) hoverDust.transform.position = ground.point + Vector3.up * 0.1f;

            ParticleSystem.EmissionModule lines = speedLines.emission;
            lines.rateOverTime = CameraFeel.Instance.DashAmount * 800f;
            thrusterLoop.volume = Mathf.Lerp(thrusterLoop.volume, power * 0.25f, 1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        // Os riscos acompanham a posição da câmera, mas não a rotação dela.
        private void LateUpdate()
        {
            Transform cam = Camera.main.transform;
            Transform lines = speedLines.transform;
            lines.position = cam.position;

            // Os novos nascem à frente da câmera, para aparecerem na tela em qualquer direção de dash.
            ParticleSystem.ShapeModule shape = speedLines.shape;
            shape.position = lines.InverseTransformDirection(cam.forward) * linesAhead + Vector3.back * 6f;
        }
    }
}
