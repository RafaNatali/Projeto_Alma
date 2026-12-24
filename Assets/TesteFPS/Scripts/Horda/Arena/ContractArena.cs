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

        public void Show()
        {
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
