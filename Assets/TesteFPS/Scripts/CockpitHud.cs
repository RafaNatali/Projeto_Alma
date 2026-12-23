using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Interface projetada no vidro do cockpit (1ª pessoa): blindagem em cima, radar à direita, dash e arma nos cantos.
    // Balança um pouco junto com a cabine. Energia, propulsor e mísseis ficam no painel (CockpitPanel).
    [DefaultExecutionOrder(192)]
    public class CockpitHud : MonoBehaviour
    {
        [SerializeField] private CockpitView cockpit;
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private Font font;
        [Tooltip("Silhueta branca da arma. Enche conforme o calor.")]
        [SerializeField] private Sprite weaponIcon;
        [SerializeField] private Color main = new Color(0.55f, 1f, 0.92f, 1f);
        [SerializeField] private Color warning = new Color(1f, 0.75f, 0.2f, 1f);
        [SerializeField] private Color danger = new Color(1f, 0.35f, 0.2f, 1f);
        [SerializeField] private Color dark = new Color(0.01f, 0.05f, 0.06f, 0.88f);

        public RectTransform RadarSlot { get; private set; }

        private RectTransform glass;
        private CanvasGroup group;
        private RectTransform healthFill;
        private Image healthImage, weaponFill;
        private Text healthText, dashText, heatText;
        private UIArc dashArc;
        private float shownHealth = 1f;

        private void Awake()
        {
            glass = HudController.NewRect("Vidro do cockpit", transform);
            group = glass.gameObject.AddComponent<CanvasGroup>();

            RectTransform armor = HudController.NewImage("Blindagem", glass, null, dark, new Vector2(530f, 38f)).rectTransform;
            armor.anchoredPosition = new Vector2(0f, 448f);
            HudController.NewText(armor, font, "BLINDAGEM", new Vector2(-104f, 0f), 22, TextAnchor.MiddleRight, main);
            RectTransform slot = HudController.NewImage("Fundo", armor, null, new Color(main.r, main.g, main.b, 0.16f), new Vector2(280f, 24f)).rectTransform;
            slot.anchoredPosition = new Vector2(48f, 0f);
            healthImage = HudController.NewImage("Valor", slot, null, main, Vector2.zero);
            healthFill = healthImage.rectTransform;
            healthFill.anchorMin = Vector2.zero;
            healthFill.offsetMin = healthFill.offsetMax = Vector2.zero;
            healthText = HudController.NewText(armor, font, "", new Vector2(200f, 0f), 22, TextAnchor.MiddleLeft, main);

            RadarSlot = HudController.NewRect("Radar", glass);
            RadarSlot.anchoredPosition = new Vector2(673f, 364f);

            RectTransform dash = HudController.NewRect("Dash", glass);
            dash.anchoredPosition = new Vector2(-772f, -370f);
            HudController.NewArc("Fundo", dash, dark, 34f, 68f, 0f, 360f);
            HudController.NewArc("Trilho", dash, new Color(main.r, main.g, main.b, 0.2f), 62f, 13f, 90f, -360f);
            dashArc = HudController.NewArc("Carga", dash, main, 62f, 13f, 90f, -360f);
            dashText = HudController.NewText(dash, font, "DASH", Vector2.zero, 26, TextAnchor.MiddleCenter, main);

            Vector2 size = new Vector2(250f, 250f * weaponIcon.rect.height / weaponIcon.rect.width);
            RectTransform gun = HudController.NewRect("Calor da arma", glass);
            gun.anchoredPosition = new Vector2(738f, -369f);
            Image silhouette = HudController.NewImage("Silhueta", gun, weaponIcon, new Color(0f, 0.02f, 0.03f, 0.92f), size);
            Outline edge = silhouette.gameObject.AddComponent<Outline>(); // contorno: separa o ícone da arma 3D que fica atrás
            edge.effectColor = new Color(0.55f, 1f, 0.93f, 0.9f);
            edge.effectDistance = new Vector2(2f, 2f);
            weaponFill = HudController.NewImage("Calor", gun, weaponIcon, Color.white, size);
            weaponFill.type = Image.Type.Filled;
            weaponFill.fillMethod = Image.FillMethod.Horizontal;
            heatText = HudController.NewText(gun, font, "", new Vector2(0f, size.y * 0.5f + 16f), 30, TextAnchor.MiddleCenter, Color.white);
        }

        private void LateUpdate()
        {
            bool visible = ViewModeController.Instance.ShowsCockpit;
            group.alpha = visible ? cockpit.Appear : 0f;
            if (!visible) return;
            glass.anchoredPosition = cockpit.GlassOffset;

            bool blink = Mathf.Repeat(Time.unscaledTime * 5f, 1f) < 0.5f;
            shownHealth = Mathf.Lerp(shownHealth, PlayerHealth.Instance.Normalized, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            healthFill.anchorMax = new Vector2(shownHealth, 1f);
            healthImage.color = healthText.color = shownHealth < 0.3f ? (blink ? danger : warning) : main;
            healthText.text = Mathf.RoundToInt(PlayerHealth.Instance.Normalized * 100f).ToString();

            PlayerEnergy energy = PlayerEnergy.Instance;
            dashArc.Set(62f, Mathf.Min(Player.Instance.DashReady, energy.Normalized / energy.DashFraction));
            dashArc.color = dashText.color = Player.Instance.DashReady >= 1f && energy.CanDash ? main : warning;

            float heat = weapons.Temperature;
            weaponFill.fillAmount = heat;
            weaponFill.color = weapons.IsOverheated ? (blink ? danger : warning) : CockpitPanel.HeatColor(heat, Color.white, warning, danger);
            heatText.color = weaponFill.color;
            heatText.text = Mathf.RoundToInt(heat * 100f) + "%";
        }
    }
}
