using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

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
        [SerializeField] private float fpsFov = 78f;
        [SerializeField] private float fpsAimFov = 50f;
        [Tooltip("Quanto o FOV abre no dash, como fração do FOV base.")]
        [SerializeField] private float dashFovKick = 0.32f;

        [Header("Shake")]
        [Tooltip("Intensidade geral, nos dois modos e na cabine. 0 desliga tudo.")]
        [SerializeField] [Range(0f, 2f)] private float shakeIntensity = 1f;
        [Tooltip("Em 1ª pessoa quem treme é a cabine (CockpitView). A paisagem quase não mexe, para não enjoar.")]
        [SerializeField] [Range(0f, 1f)] private float fpsShakeScale = 0.1f;
        [Tooltip("Teto da soma dos tremores: oito mísseis juntos não podem tirar a mira do lugar.")]
        [SerializeField] private float maxShake = 1.2f;
        [Tooltip("Tranco da visão ao levar dano ou explosão perto, em 1ª pessoa (graus).")]
        [SerializeField] private float fpsPunch = 0.4f;

        [Header("Pouso (m)")]
        [SerializeField] private float tpsLandingDip = 0.5f;
        [SerializeField] private float fpsLandingDip = 0.2f;

        [Header("Inclinação ao andar de lado, só em 3ª pessoa (graus)")]
        [SerializeField] private float maxRoll = 1.6f;

        [Header("Vibração do controle")]
        [SerializeField] [Range(0f, 1f)] private float rumbleIntensity = 0.8f;
        [SerializeField] private ThirdPersonCameraController look;

        // Conforto: F2 alterna 100%, 50% e 0% de tremor, FOV e clarões.
        public float EffectScale { get; private set; } = 1f;
        public float ShakeIntensity => shakeIntensity * EffectScale;
        // Ao quadrado: tremores fracos somem logo e os fortes aparecem.
        public float ShakeAmount => Mathf.Pow(Mathf.Clamp01(shakeLoad / maxShake), 2f) * ShakeIntensity;
        public float LandingDip { get; private set; } // quanto a câmera afunda agora (m)

        public float AimBlend { get; private set; } // 0 = sem mirar, 1 = mirando
        public float DashAmount => kick / Mathf.Max(0.01f, dashFovKick);

        private float kickTarget;
        private float kick;
        private bool hitStopRunning;
        private float roll;
        private float shakeLoad;
        private float dipVelocity;
        private float rumbleLow, rumbleHigh, rumbleTime;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (hitStopRunning) Time.timeScale = 1f;
            Gamepad.current?.ResetHaptics();
            if (Instance == this) Instance = null;
        }

        public void SetAiming(bool aiming) => AimBlend = Mathf.MoveTowards(AimBlend, aiming ? 1f : 0f, Time.deltaTime / 0.14f);
        public void DashKick() => kickTarget = dashFovKick;

        private void Update()
        {
            // Abre rápido, fecha devagar.
            kickTarget = Mathf.MoveTowards(kickTarget, 0f, Time.deltaTime * dashFovKick / 0.45f);
            kick = Mathf.Lerp(kick, kickTarget, 1f - Mathf.Exp(-(kickTarget > kick ? 22f : 9f) * Time.deltaTime));

            float blend = Mathf.SmoothStep(0f, 1f, AimBlend);
            tpsCamera.Lens.FieldOfView = Mathf.Lerp(tpsFov, tpsAimFov, blend) * (1f + kick * EffectScale);
            fpsCamera.Lens.FieldOfView = Mathf.Lerp(fpsFov, fpsAimFov, blend) * (1f + kick * 0.75f * EffectScale);

            float side = Vector3.Dot(Player.Instance.Velocity, Camera.main.transform.right) / Player.Instance.MaxSpeed;
            roll = Mathf.Lerp(roll, -Mathf.Clamp(side, -1.5f, 1.5f) * maxRoll * (1f - blend * 0.7f), 1f - Mathf.Exp(-7f * Time.deltaTime));
            fpsCamera.Lens.Dutch = 0f; // em 1ª pessoa só a cabine inclina
            tpsCamera.Lens.Dutch = roll;
            shakeLoad = Mathf.MoveTowards(shakeLoad, 0f, maxShake / 0.35f * Time.deltaTime);
            UpdateLanding(Time.deltaTime);
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame) EffectScale = EffectScale > 0.75f ? 0.5f : EffectScale > 0.25f ? 0f : 1f;
            UpdateRumble();
        }

        private static bool UsingGamepad()
        {
            if (Gamepad.current == null) return false;
            double keys = Keyboard.current != null ? Keyboard.current.lastUpdateTime : 0;
            double mouse = Mouse.current != null ? Mouse.current.lastUpdateTime : 0;
            return Gamepad.current.lastUpdateTime > System.Math.Max(keys, mouse);
        }

        // Mola: afunda rápido no pouso e volta passando um pouco do ponto.
        private void UpdateLanding(float dt)
        {
            dipVelocity += (-170f * LandingDip - 19f * dipVelocity) * dt;
            LandingDip += dipVelocity * dt;
        }

        // force: 0 a 1, conforme a queda.
        public void Land(float force)
        {
            float depth = (IsFirstPerson ? fpsLandingDip : tpsLandingDip) * Mathf.Lerp(0.35f, 1f, force) * EffectScale;
            dipVelocity = depth * 30f; // o pico da mola fica perto de "depth"
            Shake(Mathf.Lerp(0.15f, 0.6f, force), Vector3.down);
            Rumble(Mathf.Lerp(0.2f, 0.7f, force), 0.1f, 0.12f);
        }

        private static bool IsFirstPerson => ViewModeController.Instance != null && ViewModeController.Instance.IsFirstPerson;

        // Motor grave, motor agudo, duração. Vale o mais forte de cada um; não soma.
        public void Rumble(float low, float high, float seconds)
        {
            if (!UsingGamepad()) return;
            if (rumbleTime <= 0f) rumbleLow = rumbleHigh = 0f;
            rumbleLow = Mathf.Max(rumbleLow, low);
            rumbleHigh = Mathf.Max(rumbleHigh, high);
            rumbleTime = Mathf.Max(rumbleTime, seconds);
            Gamepad.current.SetMotorSpeeds(rumbleLow * rumbleIntensity, rumbleHigh * rumbleIntensity);
        }

        private void UpdateRumble()
        {
            if (rumbleTime <= 0f) return;
            rumbleTime -= Time.unscaledDeltaTime;
            if (rumbleTime <= 0f) StopRumble();
        }

        public void StopRumble()
        {
            rumbleTime = rumbleLow = rumbleHigh = 0f;
            Gamepad.current?.ResetHaptics();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) StopRumble();
        }

        // strength: 0.06 = tiro, 0.45 = dash, 0.7 = explosão grande. Sem direção = aleatória.
        public void Shake(float strength, Vector3 direction = default)
        {
            strength = Mathf.Min(strength, maxShake - shakeLoad);
            if (strength <= 0f) return;
            shakeLoad += strength;
            float amount = strength * shakeIntensity * EffectScale * (IsFirstPerson ? fpsShakeScale : 1f);
            if (amount <= 0.001f) return;

            Transform cam = Camera.main.transform;
            if (direction == default)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                direction = cam.right * dir.x + cam.up * dir.y;
            }
            impulse.GenerateImpulseWithVelocity(direction.normalized * amount);
        }

        public void ShakeAt(Vector3 position, float strength, float radius)
        {
            float distance = Vector3.Distance(position, Player.Instance.transform.position);
            Shake(strength * Mathf.Clamp01(1f - distance / radius));
            if (distance < 15f) PunchFrom(position);
        }

        // Em 1ª pessoa a visão leva um tranco curto para longe da origem.
        public void PunchFrom(Vector3 origin)
        {
            if (!IsFirstPerson) return;
            Vector3 local = Camera.main.transform.InverseTransformPoint(origin).normalized;
            float amount = fpsPunch * ShakeIntensity * (1f - AimBlend * 0.5f);
            look.AddRecoil(-local.y * amount, -local.x * amount);
        }

        public void HitStop(float seconds)
        {
            if (!hitStopRunning && Time.timeScale > 0f) StartCoroutine(HitStopRoutine(seconds * (IsFirstPerson ? 0.7f : 1f)));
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
