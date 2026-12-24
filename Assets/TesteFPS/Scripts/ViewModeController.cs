using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace TesteFPS
{
    // Troca entre terceira e primeira pessoa. Roda depois do ThirdPersonCameraController e antes do Cinemachine Brain (100).
    [DefaultExecutionOrder(10)]
    public class ViewModeController : MonoBehaviour
    {
        public static ViewModeController Instance { get; private set; }
        public static bool AllowCursorLock = true;

        public event EventHandler OnModeChanged;

        [Header("Componentes")]
        [SerializeField] private GameInput gameInput;
        [SerializeField] private ThirdPersonCameraController look;
        [SerializeField] private CinemachineCamera tpsCamera;
        [SerializeField] private CinemachineCamera fpsCamera;
        [SerializeField] private CinemachineThirdPersonFollow tpsFollow;
        [SerializeField] private Transform eyeAnchor;
        [SerializeField] private Transform body;
        [SerializeField] private CockpitView cockpit;

        [Header("Primeira pessoa")]
        [Tooltip("Altura dos olhos acima dos pés do mecha (m).")]
        [SerializeField] private float eyeHeight = 2.75f;
        [Tooltip("Instante da transição em que o corpo some e o cockpit aparece (s).")]
        [SerializeField] private float swapDelay = 0.2f;

        [Header("Terceira pessoa")]
        [SerializeField] private float tpsDistance = 15f;
        [SerializeField] private float tpsAimDistance = 9.5f;
        [SerializeField] private float tpsAimShoulder = 2.4f;

        public bool IsFirstPerson { get; private set; }
        public bool ShowsCockpit { get; private set; }

        private readonly List<Renderer> bodyRenderers = new List<Renderer>();
        private Vector3 baseShoulder;
        private float swapTimer = -1f;

        private void Awake()
        {
            Instance = this;
            baseShoulder = tpsFollow.ShoulderOffset;
            body.GetComponentsInChildren(true, bodyRenderers);
        }

        private void OnEnable() => gameInput.OnSwitchViewAction += SwitchView_Action;
        private void OnDisable() => gameInput.OnSwitchViewAction -= SwitchView_Action;

        private void Start() => SetMode(GameSettings.Current.startFirstPerson, true);

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void SwitchView_Action(object sender, EventArgs e) => SetMode(!IsFirstPerson, false);

        public void SetMode(bool firstPerson, bool instant)
        {
            IsFirstPerson = firstPerson;
            tpsCamera.Priority = firstPerson ? 0 : 10;
            fpsCamera.Priority = firstPerson ? 10 : 0;
            // Entrando: espera a câmera chegar perto. Saindo: mostra o corpo logo, para a câmera recuar dele.
            swapTimer = instant ? 0f : firstPerson ? swapDelay : 0.05f;
            if (!instant) TesteAssets.Instance.Play2D(TesteAssets.Instance.switchView, 0.8f);
            OnModeChanged?.Invoke(this, EventArgs.Empty);
        }

        private void Update()
        {
            if (swapTimer >= 0f)
            {
                swapTimer -= Time.deltaTime;
                if (swapTimer < 0f) ApplyVisuals();
            }

            HandleCursor();
        }

        private void LateUpdate()
        {
            eyeAnchor.SetPositionAndRotation(Player.Instance.transform.position + Vector3.up * (eyeHeight - CameraFeel.Instance.LandingDip), look.Pivot.rotation);

            float aim = Mathf.SmoothStep(0f, 1f, CameraFeel.Instance.AimBlend);
            tpsFollow.CameraDistance = Mathf.Lerp(tpsDistance, tpsAimDistance, aim);
            tpsFollow.ShoulderOffset = baseShoulder + Vector3.right * (tpsAimShoulder * aim) + Vector3.down * CameraFeel.Instance.LandingDip;
        }

        private void ApplyVisuals()
        {
            ShowsCockpit = IsFirstPerson;
            body.GetComponentsInChildren(true, bodyRenderers); // as peças e a arma podem ter mudado
            foreach (Renderer r in bodyRenderers)
            {
                if (r is ParticleSystemRenderer) r.enabled = !IsFirstPerson;
                else r.shadowCastingMode = IsFirstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
            cockpit.SetVisible(IsFirstPerson);
        }

        private static void HandleCursor()
        {
            if (PauseMenu.IsPaused || GameClock.IsStopped) return; // cartas e tela final usam o cursor
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) SetCursor(true);
        }

        public static void SetCursor(bool locked)
        {
            if (locked && !AllowCursorLock) return;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
