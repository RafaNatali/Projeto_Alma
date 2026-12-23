using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace TesteFPS
{
    // Um lugar só para FOV, camera shake e hit stop, para um efeito não brigar com o outro.
    public class CameraFeel : MonoBehaviour
    {
        public static CameraFeel Instance { get; private set; }

        [Header("Componentes")]
        [SerializeField] private CinemachineCamera tpsCamera;
        [SerializeField] private CinemachineCamera fpsCamera;
        [SerializeField] private CinemachineImpulseSource impulse;

        [Header("FOV (graus)")]
        [SerializeField] private float tpsFov = 38f;
        [SerializeField] private float tpsAimFov = 27f;
        [SerializeField] private float fpsFov = 65f;
        [SerializeField] private float fpsAimFov = 42f;
        [Tooltip("Quanto o FOV abre no dash, como fração do FOV base.")]
        [SerializeField] private float dashFovKick = 0.32f;

        [Header("Shake")]
        [Tooltip("Intensidade geral. 0 desliga tudo.")]
        [SerializeField] [Range(0f, 2f)] private float shakeIntensity = 1f;
        [Tooltip("Em primeira pessoa o shake enjoa mais, então é menor.")]
        [SerializeField] [Range(0f, 1f)] private float fpsShakeScale = 0.22f;

        public float AimBlend { get; private set; } // 0 = sem mirar, 1 = mirando
        public float DashAmount => kick / Mathf.Max(0.01f, dashFovKick);

        private float kickTarget;
        private float kick;
        private bool hitStopRunning;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (hitStopRunning) Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        public void SetAiming(bool aiming) => AimBlend = Mathf.MoveTowards(AimBlend, aiming ? 1f : 0f, Time.deltaTime / 0.14f);
        public void DashKick() => kickTarget = dashFovKick;
        public void FovPunch(float amount) => kickTarget = Mathf.Max(kickTarget, amount);

        private void Update()
        {
            // Abre rápido, fecha devagar.
            kickTarget = Mathf.MoveTowards(kickTarget, 0f, Time.deltaTime * dashFovKick / 0.45f);
            kick = Mathf.Lerp(kick, kickTarget, 1f - Mathf.Exp(-(kickTarget > kick ? 22f : 9f) * Time.deltaTime));

            float blend = Mathf.SmoothStep(0f, 1f, AimBlend);
            tpsCamera.Lens.FieldOfView = Mathf.Lerp(tpsFov, tpsAimFov, blend) * (1f + kick);
            fpsCamera.Lens.FieldOfView = Mathf.Lerp(fpsFov, fpsAimFov, blend) * (1f + kick * 0.75f);
        }

        // strength: 0.1 = tiro, 0.5 = dash ou pouso, 1 = explosão perto.
        public void Shake(float strength)
        {
            bool firstPerson = ViewModeController.Instance != null && ViewModeController.Instance.IsFirstPerson;
            float amount = strength * shakeIntensity * (firstPerson ? fpsShakeScale : 1f);
            if (amount <= 0.001f) return;
            Vector2 dir = Random.insideUnitCircle.normalized;
            Transform cam = Camera.main.transform;
            impulse.GenerateImpulseWithVelocity((cam.right * dir.x + cam.up * dir.y) * amount);
        }

        public void ShakeAt(Vector3 position, float strength, float radius)
        {
            float distance = Vector3.Distance(position, Player.Instance.transform.position);
            Shake(strength * Mathf.Clamp01(1f - distance / radius));
        }

        public void HitStop(float seconds)
        {
            if (!hitStopRunning && Time.timeScale > 0f) StartCoroutine(HitStopRoutine(seconds));
        }

        private IEnumerator HitStopRoutine(float seconds)
        {
            hitStopRunning = true;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.25f); // evita congelar em sequência
            hitStopRunning = false;
        }
    }
}
