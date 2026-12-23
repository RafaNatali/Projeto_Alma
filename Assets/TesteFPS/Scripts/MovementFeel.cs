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
        [Tooltip("Riscos de velocidade presos à câmera.")]
        [SerializeField] private ParticleSystem speedLines;
        [SerializeField] private AudioSource thrusterLoop;

        private float boost;

        private void OnEnable()
        {
            player.OnDashExecuted += Player_Dash;
            player.OnLanded += Player_Landed;
            player.OnJumped += Player_Jumped;
        }

        private void OnDisable()
        {
            player.OnDashExecuted -= Player_Dash;
            player.OnLanded -= Player_Landed;
            player.OnJumped -= Player_Jumped;
        }

        private void Player_Dash(object sender, EventArgs e)
        {
            TesteAssets assets = TesteAssets.Instance;
            boost = 1f;
            CameraFeel.Instance.DashKick();
            CameraFeel.Instance.Shake(0.45f);
            assets.Play2D(assets.dash, 0.8f);
            Vector3 dir = new Vector3(player.Velocity.x, 0f, player.Velocity.z);
            if (dir.sqrMagnitude > 1f && !ViewModeController.Instance.IsFirstPerson)
                assets.Vfx(assets.dashBurst, player.transform.position + Vector3.up * 1.7f, Quaternion.LookRotation(-dir), 1f, 1f);
        }

        private void Player_Landed(object sender, float fallSpeed)
        {
            if (fallSpeed < 5f) return;
            float force = Mathf.InverseLerp(5f, 25f, fallSpeed);
            TesteAssets assets = TesteAssets.Instance;
            CameraFeel.Instance.Shake(Mathf.Lerp(0.2f, 0.8f, force));
            assets.Play2D(assets.landing, Mathf.Lerp(0.35f, 0.9f, force));
            assets.Vfx(assets.landingSmoke, player.transform.position + Vector3.up * 0.1f, Quaternion.identity, Mathf.Lerp(0.6f, 1.2f, force), 1.5f);
        }

        private void Player_Jumped(object sender, EventArgs e)
        {
            boost = Mathf.Max(boost, 0.7f);
            TesteAssets.Instance.Play2D(TesteAssets.Instance.dash, 0.35f);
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

            ParticleSystem.EmissionModule lines = speedLines.emission;
            lines.rateOverTime = CameraFeel.Instance.DashAmount * 420f;
            thrusterLoop.volume = Mathf.Lerp(thrusterLoop.volume, power * 0.35f, 1f - Mathf.Exp(-12f * Time.deltaTime));
        }
    }
}
