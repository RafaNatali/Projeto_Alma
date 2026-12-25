using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TesteFPS
{
    // Câmera em terceira pessoa: distância e ombro ao mirar, afundada no pouso, e o cursor do mouse.
    // Roda depois do ThirdPersonCameraController e antes do Cinemachine Brain (100).
    [DefaultExecutionOrder(10)]
    public class ViewModeController : MonoBehaviour
    {
        public static bool AllowCursorLock = true;

        [Header("Componentes")]
        [SerializeField] private CinemachineThirdPersonFollow tpsFollow;

        [Header("Terceira pessoa")]
        [SerializeField] private float tpsDistance = 15f;
        [SerializeField] private float tpsAimDistance = 9.5f;
        [SerializeField] private float tpsAimShoulder = 2.4f;
        [Tooltip("Atraso da câmera na gravidade zero (s). Curto, senão o mecha sai da tela ao subir e descer.")]
        [SerializeField] private float orbitDamping = 0.12f;

        private static readonly int PlayerDistanceId = Shader.PropertyToID("_PlayerDistance");
        private Vector3 baseShoulder, baseDamping;
        private Transform view;

        private void Awake()
        {
            baseShoulder = tpsFollow.ShoulderOffset;
            baseDamping = tpsFollow.Damping;
        }

        private void Start() => view = Camera.main.transform;

        private void Update()
        {
            if (PauseMenu.IsPaused || GameClock.IsStopped) return; // cartas e tela final usam o cursor
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) SetCursor(true);
        }

        private void LateUpdate()
        {
            float aim = Mathf.SmoothStep(0f, 1f, CameraFeel.Instance.AimBlend);
            tpsFollow.CameraDistance = Mathf.Lerp(tpsDistance, tpsAimDistance, aim);
            tpsFollow.ShoulderOffset = baseShoulder + Vector3.right * (tpsAimShoulder * aim) + Vector3.down * CameraFeel.Instance.LandingDip;

            tpsFollow.Damping = ZeroGravity.Active ? Vector3.Min(baseDamping, Vector3.one * orbitDamping) : baseDamping;

            // O shader da horda usa essa distância para sumir só com quem está entre a câmera e o mecha.
            Shader.SetGlobalFloat(PlayerDistanceId, Vector3.Distance(view.position, tpsFollow.FollowTarget.position));
        }

        public static void SetCursor(bool locked)
        {
            if (locked && !AllowCursorLock) return;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
