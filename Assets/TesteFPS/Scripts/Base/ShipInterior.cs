using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TesteFPS
{
    // Interior da nave atrás da base. Cada aba é um lugar: berço BAY-01, oficina WK-02, ala do piloto PL-04, ponte BR-03 e ordens OR-05.
    // Aparecer troca a luz, a névoa e a câmera do menu. Sumir devolve tudo como estava.
    public class ShipInterior : MonoBehaviour
    {
        public enum View { Mecha, Sensores, Nucleo, Asas, Pernas, Arma, Oficina, Bancada, Resultado, Piloto, Ponte, Ordens }

        [System.Serializable]
        public struct Place
        {
            [Tooltip("Onde a câmera para e para onde olha. Mova na cena para mudar o enquadramento.")]
            public Transform camera;
            [Tooltip("Distância do que fica nítido (m). O resto desfoca.")]
            public float focus;
        }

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
        [Tooltip("Uma câmera para cada vista, na ordem do enum View.")]
        [SerializeField] private Place[] places;
        [SerializeField] private float fieldOfView = 38f;
        [Tooltip("Volume da nave: é nele que o foco da câmera anda.")]
        [SerializeField] private Volume volume;
        [SerializeField] private Color ambient = new Color(0.1f, 0.14f, 0.16f);
        [Tooltip("Quanto a câmera leva para ir de uma vista à outra (s).")]
        [SerializeField] private float moveTime = 0.45f;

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

        private Place target;
        private DepthOfField lens;
        private Vector3 cameraHome, mechaHome, speed;
        private Quaternion cameraHomeTurn, mechaHomeTurn;
        private float homeFov;
        private CameraClearFlags homeClear;
        private bool homeFog;
        private AmbientMode homeAmbient;
        private Color homeAmbientLight;
        private float homeReflection;

        private void Awake()
        {
            ship.SetActive(false);
            mecha.gameObject.SetActive(false); // o mecha só aparece dentro da nave
        }

        public void Show(bool show)
        {
            if (show == IsShown) return;
            IsShown = show;
            ship.SetActive(show);
            mecha.gameObject.SetActive(show);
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
            homeAmbientLight = RenderSettings.ambientLight;
            homeReflection = RenderSettings.reflectionIntensity;

            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.reflectionIntensity = 0.25f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.01f, 0.015f, 0.02f);

            // Deitado: os pés no fim do berço e o peito para cima.
            Vector3 up = (cradleTop.position - cradle.position).normalized;
            mecha.SetPositionAndRotation(cradle.position, Quaternion.LookRotation(cradleFront.position - cradle.position, up));
            mechaAnimator.speed = 0f; // desligado
            ShowEngram(null);
            volume.profile.TryGet(out lens); // cópia só desta cena: o arquivo do Volume não muda
            LookAt(View.Mecha);
            view.fieldOfView = fieldOfView;
            view.transform.SetPositionAndRotation(target.camera.position, target.camera.rotation);
            if (lens != null) lens.focusDistance.value = target.focus;
        }

        private void Leave()
        {
            RenderSettings.fog = homeFog;
            RenderSettings.ambientMode = homeAmbient;
            RenderSettings.ambientLight = homeAmbientLight;
            RenderSettings.reflectionIntensity = homeReflection;
            view.clearFlags = homeClear;
            view.fieldOfView = homeFov;
            view.transform.SetPositionAndRotation(cameraHome, cameraHomeTurn);
            mecha.SetPositionAndRotation(mechaHome, mechaHomeTurn);
            mechaAnimator.speed = 1f;
        }

        // A câmera vai andando até o lugar.
        public void LookAt(View place) => target = places[(int)place];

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
            Transform cam = view.transform;
            cam.position = Vector3.SmoothDamp(cam.position, target.camera.position, ref speed, moveTime);
            float step = 1f - Mathf.Exp(-Time.deltaTime * 2.2f / moveTime);
            cam.rotation = Quaternion.Slerp(cam.rotation, target.camera.rotation, step);
            if (lens != null) lens.focusDistance.value = Mathf.Lerp(lens.focusDistance.value, target.focus, step);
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
