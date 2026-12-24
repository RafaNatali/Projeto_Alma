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
        [SerializeField] private CinemachineImpulseSource impulse;

        [Header("FOV (graus)")]
        [SerializeField] private float tpsFov = 38f;
        [SerializeField] private float tpsAimFov = 27f;
        [Tooltip("Quanto o FOV abre no dash, como fração do FOV base.")]
        [SerializeField] private float dashFovKick = 0.32f;

        [Header("Shake")]
        [Tooltip("Intensidade geral, da câmera. 0 desliga tudo.")]
        [SerializeField] [Range(0f, 2f)] private float shakeIntensity = 1f;
        [Tooltip("Teto da soma dos tremores: oito mísseis juntos não podem tirar a mira do lugar.")]
        [SerializeField] private float maxShake = 1.2f;

        [Header("Pouso (m)")]
        [SerializeField] private float tpsLandingDip = 0.5f;

        [Header("Inclinação ao andar de lado (graus)")]
        [SerializeField] private float maxRoll = 1.6f;

        [Header("Vibração do controle")]
        [SerializeField] [Range(0f, 1f)] private float rumbleIntensity = 0.8f;

        public float TpsFov => tpsFov;
        // Escolhas do jogador no menu: FOV do dash e clarões, e tremor.
        public float EffectScale => GameSettings.Current.cameraEffects;
        public float ShakeIntensity => shakeIntensity * GameSettings.Current.shake;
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
            if (hitStopRunning) GameClock.SetSlowMotion(1f);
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
            // O FOV escolhido no menu muda o zoom na mesma proporção.
            float tpsScale = 1f + GameSettings.Current.fovTps / tpsFov;
            tpsCamera.Lens.FieldOfView = Mathf.Lerp(tpsFov, tpsAimFov, blend) * tpsScale * (1f + kick * EffectScale);

            float side = Vector3.Dot(Player.Instance.Velocity, Camera.main.transform.right) / Player.Instance.MaxSpeed;
            roll = Mathf.Lerp(roll, -Mathf.Clamp(side, -1.5f, 1.5f) * maxRoll * (1f - blend * 0.7f), 1f - Mathf.Exp(-7f * Time.deltaTime));
            tpsCamera.Lens.Dutch = roll;
            shakeLoad = Mathf.MoveTowards(shakeLoad, 0f, maxShake / 0.35f * Time.deltaTime);
            UpdateLanding(Time.deltaTime);
            UpdateRumble();
        }

        public static bool UsingGamepad()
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
            float depth = tpsLandingDip * Mathf.Lerp(0.35f, 1f, force) * EffectScale;
            dipVelocity = depth * 30f; // o pico da mola fica perto de "depth"
            Shake(Mathf.Lerp(0.15f, 0.6f, force), Vector3.down);
            Rumble(Mathf.Lerp(0.2f, 0.7f, force), 0.1f, 0.12f);
        }

        // Motor grave, motor agudo, duração. Vale o mais forte de cada um; não soma.
        public void Rumble(float low, float high, float seconds)
        {
            if (!UsingGamepad()) return;
            if (rumbleTime <= 0f) rumbleLow = rumbleHigh = 0f;
            rumbleLow = Mathf.Max(rumbleLow, low);
            rumbleHigh = Mathf.Max(rumbleHigh, high);
            rumbleTime = Mathf.Max(rumbleTime, seconds);
            Gamepad.current.SetMotorSpeeds(rumbleLow * rumbleIntensity * GameSettings.Current.vibration, rumbleHigh * rumbleIntensity * GameSettings.Current.vibration);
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
            float amount = strength * ShakeIntensity;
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
        }

        public void HitStop(float seconds)
        {
            if (!hitStopRunning && Time.timeScale > 0f) StartCoroutine(HitStopRoutine(seconds));
        }

        private IEnumerator HitStopRoutine(float seconds)
        {
            hitStopRunning = true;
            GameClock.SetSlowMotion(0.05f);
            yield return new WaitForSecondsRealtime(seconds);
            GameClock.SetSlowMotion(1f); // se o pause ou as cartas estiverem abertos, o tempo continua parado
            yield return new WaitForSecondsRealtime(0.25f); // evita congelar em sequência
            hitStopRunning = false;
        }
    }
}
