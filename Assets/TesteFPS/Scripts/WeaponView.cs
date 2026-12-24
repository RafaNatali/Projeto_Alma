using UnityEngine;

namespace TesteFPS
{
    // Aparência da arma: brilho do calor, cápsulas, fumaça e luz do clarão. Uma em cada modo de câmera, com o mesmo código.
    [DefaultExecutionOrder(130)]
    public class WeaponView : MonoBehaviour
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private PlayerWeapons weapons;
        [Tooltip("Ligado = arma do cockpit. Desligado = arma do mecha em 3ª pessoa.")]
        [SerializeField] private bool firstPerson;
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private ParticleSystem shells;
        [SerializeField] private ParticleSystem steam;
        [SerializeField] private Light flash;
        [SerializeField] private float flashIntensity = 6f;

        private MaterialPropertyBlock block;

        private bool IsActive => ViewModeController.Instance.ShowsCockpit == firstPerson;

        // A arma foi trocada: o calor passa a brilhar no modelo novo.
        public void SetRenderers(Renderer[] value) => renderers = value;

        private void Awake() => block = new MaterialPropertyBlock();
        private void OnEnable() => weapons.OnFired += Weapons_Fired;
        private void OnDisable() => weapons.OnFired -= Weapons_Fired;

        private void Weapons_Fired()
        {
            if (!IsActive) return;
            shells.Emit(1);
            flash.intensity = flashIntensity;
        }

        private void LateUpdate()
        {
            flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, flashIntensity * Time.deltaTime / 0.07f);
            flash.enabled = flash.intensity > 0.01f;

            // Só começa a brilhar da metade para cima. Superaquecida, pulsa.
            float glow = Mathf.InverseLerp(0.45f, 1f, weapons.Temperature);
            if (weapons.IsOverheated) glow = Mathf.Max(glow, 0.55f) * (0.75f + 0.25f * Mathf.Sin(Time.time * 18f));
            block.SetColor(EmissionColor, new Color(2.4f, 0.42f, 0.06f) * (glow * glow));
            foreach (Renderer r in renderers) r.SetPropertyBlock(block);

            ParticleSystem.EmissionModule emission = steam.emission;
            emission.rateOverTime = IsActive && weapons.IsOverheated ? 28f : 0f;
        }
    }
}
