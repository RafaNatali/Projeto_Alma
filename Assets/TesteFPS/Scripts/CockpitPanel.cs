using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Painel físico na parte de baixo do cockpit: energia, propulsor e mísseis. O resto fica no vidro (CockpitHud).
    [DefaultExecutionOrder(190)]
    public class CockpitPanel : MonoBehaviour
    {
        private class Bar
        {
            public RectTransform fill;
            public Image image;
            public Text value;
        }

        [SerializeField] private Font font;
        [SerializeField] private MissileSystem missiles;
        [SerializeField] private Color main = new Color(0.55f, 1f, 0.92f, 1f);
        [SerializeField] private Color warning = new Color(1f, 0.75f, 0.2f, 1f);
        [SerializeField] private Color danger = new Color(1f, 0.35f, 0.2f, 1f);

        private const float BarWidth = 360f;
        private Bar energy, fuel;
        private Text missileText;
        private float denied;

        private void Awake()
        {
            // Só a metade de cima do painel aparece na tela.
            energy = NewBar("ENERGIA", 86f);
            fuel = NewBar("PROPULSOR", 44f);
            // Cada divisão da barra de energia vale um dash.
            for (int i = 1; i < 4; i++)
                HudController.NewImage("Divisão", energy.fill.parent, null, new Color(0f, 0.05f, 0.06f, 1f), new Vector2(5f, 28f)).rectTransform.anchoredPosition = new Vector2(BarWidth * (i / 4f - 0.5f), 0f);

            NewText("MÍSSEIS", new Vector2(395f, 88f), 24, TextAnchor.MiddleCenter);
            missileText = NewText("", new Vector2(395f, 46f), 44, TextAnchor.MiddleCenter);
        }

        private void OnEnable()
        {
            if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.OnDenied += Energy_Denied;
        }

        private void OnDisable()
        {
            if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.OnDenied -= Energy_Denied;
        }

        private void Energy_Denied() => denied = 1f;

        private void LateUpdate()
        {
            denied = Mathf.MoveTowards(denied, 0f, Time.unscaledDeltaTime / 0.5f);
            bool blink = Mathf.Repeat(Time.unscaledTime * 5f, 1f) < 0.5f;

            PlayerEnergy reserve = PlayerEnergy.Instance;
            Set(energy, reserve.Normalized, denied > 0f && blink ? danger : reserve.CanDash ? main : warning);
            Set(fuel, Player.Instance.FuelNormalized, main);

            int count = missiles.IsLocking ? missiles.Locks.Count : Mathf.Min(missiles.MaxLocks, reserve.AffordableMissiles);
            missileText.text = count.ToString();
            missileText.color = missiles.IsLocking ? warning : missiles.Ready >= 1f && count > 0 ? main : danger;
        }

        public static Color HeatColor(float value, Color low, Color middle, Color high)
        {
            return value < 0.6f ? low : value < 0.82f ? middle : high;
        }

        private static void Set(Bar bar, float value, Color color)
        {
            bar.fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
            bar.image.color = color;
            bar.value.text = Mathf.RoundToInt(value * 100f).ToString();
            bar.value.color = color;
        }

        private Bar NewBar(string label, float y)
        {
            Image back = HudController.NewImage(label, transform, null, new Color(main.r, main.g, main.b, 0.14f), new Vector2(BarWidth, 28f));
            back.rectTransform.anchoredPosition = new Vector2(5f, y);
            Image fill = HudController.NewImage("Valor", back.transform, null, main, Vector2.zero);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            NewText(label, new Vector2(-190f, y), 26, TextAnchor.MiddleRight);
            return new Bar { fill = fill.rectTransform, image = fill, value = NewText("", new Vector2(200f, y), 26, TextAnchor.MiddleLeft) };
        }

        private Text NewText(string content, Vector2 position, int size, TextAnchor anchor) => HudController.NewText(transform, font, content, position, size, anchor, main);
    }
}
