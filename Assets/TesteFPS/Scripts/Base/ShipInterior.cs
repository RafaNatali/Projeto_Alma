using UnityEngine;

namespace TesteFPS
{
    // Interior da nave atrás da aba OFICINA, visto de cima: o mecha deitado no berço BAY-01 e a oficina WK-02.
    // Aparecer troca a luz, a névoa e a câmera do menu. Sumir devolve tudo como estava.
    public class ShipInterior : MonoBehaviour
    {
        public enum View { Geral, Bancada, Mecha }

        [Header("Cena do menu")]
        [SerializeField] private Camera view;
        [Tooltip("Pai do mecha: é ele que deita no berço.")]
        [SerializeField] private Transform mecha;
        [SerializeField] private Animator mechaAnimator;
        [Tooltip("O que some enquanto a nave aparece: o sol, o pátio e o chão.")]
        [SerializeField] private GameObject[] outside;

        [Header("Nave")]
        [SerializeField] private GameObject ship;
        [Tooltip("Pés do mecha no berço, topo do berço e um ponto à frente do peito.")]
        [SerializeField] private Transform cradle, cradleTop, cradleFront;
        [SerializeField] private Transform bench;
        [Tooltip("De onde a câmera olha e o ponto que ela olha na vista geral.")]
        [SerializeField] private Transform eye, center;
        [SerializeField] private Color ambient = new Color(0.1f, 0.14f, 0.16f);
        [Tooltip("Quanto a câmera leva para ir de uma vista à outra (s).")]
        [SerializeField] private float moveTime = 0.35f;

        [Header("Vida")]
        [Tooltip("Luzes da solda. Piscam.")]
        [SerializeField] private Light[] welding;
        [SerializeField] private float weldingIntensity = 6f;
        [Tooltip("Engrama na bancada, com a cor da raridade.")]
        [SerializeField] private Transform engram;
        [SerializeField] private Renderer engramBody;
        [SerializeField] private Material[] engramMaterials;
        [SerializeField] private Light engramLight;

        public bool IsShown { get; private set; }

        private Vector3 cameraHome, mechaHome, target, speed;
        private Quaternion cameraHomeTurn, mechaHomeTurn;
        private float homeFov;
        private CameraClearFlags homeClear;
        private bool homeFog;
        private UnityEngine.Rendering.AmbientMode homeAmbient;
        private float homeReflection;

        private void Awake() => ship.SetActive(false);

        public void Show(bool show)
        {
            if (show == IsShown) return;
            IsShown = show;
            ship.SetActive(show);
            foreach (GameObject item in outside) item.SetActive(!show);
            if (show) Enter();
            else Leave();
        }

        private void Enter()
        {
            cameraHome = view.transform.position;
            cameraHomeTurn = view.transform.rotation;
            homeFov = view.fieldOfView;
            homeClear = view.clearFlags;
            mechaHome = mecha.position;
            mechaHomeTurn = mecha.rotation;
            homeFog = RenderSettings.fog;
            homeAmbient = RenderSettings.ambientMode;
            homeReflection = RenderSettings.reflectionIntensity;

            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.reflectionIntensity = 0.25f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.01f, 0.015f, 0.02f);
            view.transform.rotation = Quaternion.LookRotation(center.position - eye.position);

            // Deitado: os pés no fim do berço e o peito para cima.
            Vector3 up = (cradleTop.position - cradle.position).normalized;
            mecha.SetPositionAndRotation(cradle.position, Quaternion.LookRotation(cradleFront.position - cradle.position, up));
            mechaAnimator.speed = 0f; // desligado
            ShowEngram(null);
            LookAt(View.Geral);
            view.transform.position = target;
        }

        private void Leave()
        {
            RenderSettings.fog = homeFog;
            RenderSettings.ambientMode = homeAmbient;
            RenderSettings.reflectionIntensity = homeReflection;
            view.clearFlags = homeClear;
            view.fieldOfView = homeFov;
            view.transform.SetPositionAndRotation(cameraHome, cameraHomeTurn);
            mecha.SetPositionAndRotation(mechaHome, mechaHomeTurn);
            mechaAnimator.speed = 1f;
        }

        // Em todas as vistas a câmera olha para o mesmo lado: só anda e chega perto.
        public void LookAt(View place)
        {
            if (place == View.Bancada) Frame(bench.position, 7.5f, 1.35f, 0f);
            else if (place == View.Mecha) Frame(Vector3.Lerp(cradle.position, cradleTop.position, 0.55f), 10f, 1.8f, 0f);
            else Frame(center.position, (center.position - eye.position).magnitude, 0f, 1.6f);
        }

        // left e down: quanto a cena vai para a direita e para cima, para não ficar atrás dos painéis (m).
        private void Frame(Vector3 point, float distance, float left, float down)
        {
            Transform cam = view.transform;
            target = point - cam.forward * distance - cam.right * left - cam.up * down;
        }

        // null = bancada vazia.
        public void ShowEngram(Rarity? rarity)
        {
            engram.gameObject.SetActive(rarity.HasValue);
            engramLight.enabled = rarity.HasValue;
            if (!rarity.HasValue) return;
            engramBody.sharedMaterial = engramMaterials[(int)rarity.Value];
            engramLight.color = RarityStyle.ColorOf(rarity.Value);
        }

        private void Update()
        {
            if (!IsShown) return;
            view.fieldOfView = 38f;
            view.transform.position = Vector3.SmoothDamp(view.transform.position, target, ref speed, moveTime);
            engram.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
            // Solda: rajadas de luz com pausas.
            for (int i = 0; i < welding.Length; i++)
            {
                bool on = Mathf.PerlinNoise(Time.time * 0.8f, i * 7f) > 0.42f;
                welding[i].intensity = on ? weldingIntensity * Random.Range(0.35f, 1f) : 0f;
            }
        }
    }
}
