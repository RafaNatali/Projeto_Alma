using UnityEngine;

namespace TesteFPS
{
    // O pátio S01: aparece só nos contratos, no lugar do campo de treino, com luz, céu e névoa próprios.
    public class ContractArena : MonoBehaviour
    {
        [Tooltip("Cenário do treino, que some no contrato.")]
        [SerializeField] private GameObject[] training;
        [Tooltip("Raiz do pátio. Fica desligada na cena, para o treino não carregar o peso dela.")]
        [SerializeField] private GameObject courtyard;

        [Header("Luz")]
        [SerializeField] private Material sky;
        [SerializeField] private Light sun;
        [SerializeField] private Color sunColor = new Color(0.86f, 0.97f, 1f);
        [SerializeField] private float sunIntensity = 2.6f;
        [Tooltip("Quanto o céu clareia as sombras (1 = normal).")]
        [SerializeField] private float ambient = 1f;
        [SerializeField] private Color fogColor = new Color(0.16f, 0.36f, 0.4f);
        [Tooltip("Névoa por metro. 0,004 esconde uns 30% a 90 m.")]
        [SerializeField] private float fogDensity = 0.004f;

        [Header("Órbita O01 (gravidade zero)")]
        [Tooltip("Raiz da arena sem gravidade. Também fica desligada na cena.")]
        [SerializeField] private GameObject orbit;
        [SerializeField] private Material orbitSky;
        [Tooltip("De onde vem o sol da órbita (graus).")]
        [SerializeField] private Vector3 orbitSunAngles = new Vector3(34f, -38f, 0f);
        [SerializeField] private Color orbitSunColor = Color.white;
        [SerializeField] private float orbitSunIntensity = 3.8f;
        [Tooltip("Luz das sombras. No vácuo o céu é preto, então ela não vem dele.")]
        [SerializeField] private Color orbitAmbient = new Color(0.34f, 0.39f, 0.48f);
        [Tooltip("Teste: objetos longe escurecem aos poucos até o preto. Desligado, tudo aparece com a mesma luz.")]
        [SerializeField] private bool orbitFade = true;
        [Tooltip("De que distância começa a escurecer (x) e onde já está preto (y), em metros.")]
        [SerializeField] private Vector2 orbitFadeRange = new Vector2(40f, 600f);
        [Tooltip("Centro da área de combate e distância até a borda em cada eixo (m).")]
        [SerializeField] private Vector3 orbitCenter = new Vector3(0f, 60f, 0f);
        [SerializeField] private Vector3 orbitSize = new Vector3(105f, 58f, 105f);

        // Desliga a gravidade zero quando a cena acaba: ela nunca passa para o próximo mapa.
        private void OnDestroy() => ZeroGravity.Leave();

        private void ShowOrbit()
        {
            foreach (GameObject item in training) item.SetActive(false);
            orbit.SetActive(true);
            ZeroGravity.Enter(orbitCenter, orbitSize);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = orbitAmbient;
            RenderSettings.skybox = orbitSky;
            // Não há névoa: com a cor preta, a mesma conta só tira a luz do que está longe. O céu e as estrelas não mudam.
            RenderSettings.fog = orbitFade;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.black;
            RenderSettings.fogStartDistance = orbitFadeRange.x;
            RenderSettings.fogEndDistance = orbitFadeRange.y;
            sun.transform.rotation = Quaternion.Euler(orbitSunAngles);
            sun.color = orbitSunColor;
            sun.intensity = orbitSunIntensity;
            DynamicGI.UpdateEnvironment();

            // O CharacterController segura a posição: desliga para mudar de lugar.
            CharacterController body = FindFirstObjectByType<Player>().GetComponent<CharacterController>();
            body.enabled = false;
            body.transform.position = orbitCenter;
            body.enabled = true;
            Physics.SyncTransforms();
        }

        public void Show()
        {
            if (GameSession.InOrbit)
            {
                ShowOrbit();
                return;
            }
            ZeroGravity.Leave();
            foreach (GameObject item in training) item.SetActive(false);
            courtyard.SetActive(true);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.skybox = sky;
            RenderSettings.ambientIntensity = ambient;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            sun.color = sunColor;
            sun.intensity = sunIntensity;
            DynamicGI.UpdateEnvironment(); // a luz ambiente passa a vir do céu novo
        }
    }
}
