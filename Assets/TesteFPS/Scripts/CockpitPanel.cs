using UnityEngine;

namespace TesteFPS
{
    // Painel físico na parte de baixo do cockpit: energia, propulsor e mísseis. O resto fica no vidro (CockpitHud).
    [DefaultExecutionOrder(190)]
    public class CockpitPanel : MonoBehaviour
    {
        [SerializeField] private HudStyle style;
        [SerializeField] private MissileSystem missiles;
        [Tooltip("Altura da fileira no painel. Só a parte de cima do painel aparece na tela.")]
        [SerializeField] private float rowHeight = 52f;

        private MechaRow row;

        private void Awake() => row = new MechaRow(transform, style, new Vector2(0f, rowHeight));

        private void Start() => PlayerEnergy.Instance.OnDenied += row.ShowDenied;

        private void OnDestroy()
        {
            if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.OnDenied -= row.ShowDenied;
        }

        private void LateUpdate() => row.Refresh(missiles);
    }
}
