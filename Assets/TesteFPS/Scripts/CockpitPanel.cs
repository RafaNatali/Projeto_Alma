using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Painel físico na parte de baixo do cockpit. Mostra os mesmos dados que em 3ª pessoa ficam no HUD.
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
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;
        [SerializeField] private Color main = new Color(0.55f, 1f, 0.92f, 1f);
        [SerializeField] private Color warning = new Color(1f, 0.75f, 0.2f, 1f);
        [SerializeField] private Color danger = new Color(1f, 0.35f, 0.2f, 1f);

        public RectTransform RadarSlot { get; private set; }

        private const float BarWidth = 300f;
        private Bar health, energy, fuel, heat;
        private UIArc dashArc;
        private Text dashText, missileText;
        private float denied;

        private void Awake()
        {
            RectTransform root = (RectTransform)transform;
            RadarSlot = HudController.NewRect("Radar", root);
            RadarSlot.anchoredPosition = new Vector2(-335f, 0f);

            health = NewBar("BLINDAGEM", 72f);
            energy = NewBar("ENERGIA", 24f);
            fuel = NewBar("PROPULSOR", -24f);
            heat = NewBar("CALOR", -72f);
            // Cada divisão da barra de energia vale um dash.
            for (int i = 1; i < 4; i++)
                HudController.NewImage("Divisão", energy.fill.parent, null, new Color(0f, 0.05f, 0.06f, 1f), new Vector2(4f, 22f)).rectTransform.anchoredPosition = new Vector2(BarWidth * (i / 4f - 0.5f), 0f);

            HudController.NewArc("Dash fundo", root, new Color(main.r, main.g, main.b, 0.18f), 40f, 9f, 90f, -360f).rectTransform.anchoredPosition = new Vector2(355f, 48f);
            dashArc = HudController.NewArc("Dash", root, main, 40f, 9f, 90f, -360f);
            dashArc.rectTransform.anchoredPosition = new Vector2(355f, 48f);
            dashText = NewText("DASH", new Vector2(355f, 48f), 17, TextAnchor.MiddleCenter);
            NewText("MÍSSEIS", new Vector2(355f, -30f), 18, TextAnchor.MiddleCenter);
            missileText = NewText("", new Vector2(355f, -64f), 36, TextAnchor.MiddleCenter);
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

            float life = PlayerHealth.Instance.Normalized;
            Set(health, life, life < 0.3f ? (blink ? danger : warning) : main);

            PlayerEnergy reserve = PlayerEnergy.Instance;
            Set(energy, reserve.Normalized, denied > 0f && blink ? danger : reserve.CanDash ? main : warning);
            Set(fuel, Player.Instance.FuelNormalized, main);

            float temperature = weapons.Temperature;
            Set(heat, temperature, weapons.IsOverheated ? (blink ? danger : warning) : HeatColor(temperature, main, warning, danger));
            if (weapons.IsOverheated) heat.value.text = "ERRO";

            bool dashReady = Player.Instance.DashReady >= 1f && reserve.CanDash;
            dashArc.Set(40f, Mathf.Min(Player.Instance.DashReady, reserve.Normalized / reserve.DashFraction));
            dashArc.color = dashText.color = dashReady ? main : warning;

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
            Image back = HudController.NewImage(label, transform, null, new Color(main.r, main.g, main.b, 0.14f), new Vector2(BarWidth, 22f));
            back.rectTransform.anchoredPosition = new Vector2(55f, y);
            Image fill = HudController.NewImage("Valor", back.transform, null, main, Vector2.zero);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            NewText(label, new Vector2(-106f, y), 20, TextAnchor.MiddleRight);
            return new Bar { fill = fill.rectTransform, image = fill, value = NewText("", new Vector2(215f, y), 20, TextAnchor.MiddleLeft) };
        }

        private Text NewText(string content, Vector2 position, int size, TextAnchor anchor) => HudController.NewText(transform, font, content, position, size, anchor, main);
    }
}
