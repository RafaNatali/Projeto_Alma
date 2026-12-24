using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Estado do mecha nas bordas da tela, com o mesmo lugar para cada coisa nos dois modos:
    // (só o mapa muda de lado: em cima à direita no cockpit, em cima à esquerda em 3ª pessoa)
    // blindagem em cima, dash embaixo à esquerda, calor da arma embaixo à direita.
    // Em 1ª pessoa fica projetado no vidro (balança com a cabine) e a fileira de baixo está no painel físico.
    [DefaultExecutionOrder(192)]
    public class CockpitHud : MonoBehaviour
    {
        [Header("Componentes")]
        [SerializeField] private HudStyle style;
        [SerializeField] private CockpitView cockpit;
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;
        [Tooltip("Silhueta branca da arma. Enche conforme o calor.")]
        [SerializeField] private Sprite weaponIcon;
        [Tooltip("Largura da silhueta da arma (pixels em 1080p).")]
        [SerializeField] private float weaponWidth = 165f;

        [Header("Distância do centro até os cantos (pixels em 1080p)")]
        [Tooltip("1ª pessoa: por dentro das divisórias do cockpit.")]
        [SerializeField] private Vector2 cornerFps = new Vector2(655f, 338f);
        [SerializeField] private Vector2 cornerTps = new Vector2(850f, 440f);
        [Tooltip("Lugar do mapa em 3ª pessoa. Em 1ª pessoa ele fica no canto de cima à direita.")]
        [SerializeField] private Vector2 mapTps = new Vector2(-800f, 380f);
        [Tooltip("Abaixo desta fração a blindagem fica vermelha.")]
        [SerializeField, Range(0f, 1f)] private float criticalArmor = 0.3f;

        public RectTransform RadarSlot { get; private set; }

        private const float DashRadius = 33f;
        private RectTransform glass, dash, gun, strip;
        private CanvasGroup group;
        private Image healthImage, weaponFill;
        private Text healthText, shieldText, dashText, heatText;
        private UIArc dashArc;
        private MechaRow row;
        private float shownHealth = 1f;

        private void Awake()
        {
            glass = HudUI.NewRect("Estado do mecha", transform);
            group = glass.gameObject.AddComponent<CanvasGroup>();
            RadarSlot = HudUI.NewRect("Lugar do radar", glass);
            BuildArmor();
            BuildDash();
            BuildWeapon();

            strip = HudUI.NewImage("Faixa", glass, null, style.Plate, new Vector2(100f, 34f), new Vector2(0f, -504f)).rectTransform;
            row = new MechaRow(strip, style, Vector2.zero);
            strip.sizeDelta = new Vector2(row.Width + 28f, 34f);
        }

        private void Start() => PlayerEnergy.Instance.OnDenied += row.ShowDenied;

        private void OnDestroy()
        {
            if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.OnDenied -= row.ShowDenied;
        }

        private void BuildArmor()
        {
            RectTransform armor = HudUI.NewImage("Blindagem", glass, null, style.Plate, new Vector2(376f, 32f), new Vector2(0f, 452f)).rectTransform;
            HudUI.NewText(armor, style.Regular, "VIDA", new Vector2(-174f, 0f), style.SmallText, TextAnchor.MiddleLeft, style.Label);
            healthImage = HudUI.NewBar("Vida do mecha", armor, style.Track, style.Neutral, new Vector2(190f, 10f), new Vector2(32f, 0f));
            healthText = HudUI.NewText(armor, style.Bold, "", new Vector2(174f, 0f), style.NumberText, TextAnchor.MiddleRight, style.Neutral);
            shieldText = HudUI.NewText(armor, style.Bold, "", new Vector2(200f, 0f), style.NumberText, TextAnchor.MiddleLeft, style.Attention);
            HudUI.AddEdge(shieldText, 2f);
        }

        private void BuildDash()
        {
            dash = HudUI.NewRect("Dash", glass);
            HudUI.NewArc("Fundo", dash, style.Plate, 20f, 40f, 0f, 360f);
            HudUI.NewArc("Trilho", dash, style.Track, DashRadius, 4f, 90f, -360f);
            dashArc = HudUI.NewArc("Carga", dash, style.Neutral, DashRadius, 4f, 90f, -360f);
            dashText = HudUI.NewText(dash, style.Bold, "DASH", Vector2.zero, style.SmallText, TextAnchor.MiddleCenter, style.Neutral);
        }

        // Silhueta solta, com contorno claro que a separa da arma 3D atrás. Igual em 1ª e 3ª pessoa.
        private void BuildWeapon()
        {
            // Arma da Oficina: o ícone dela é quadrado, então fica um pouco menor para ocupar o mesmo lugar.
            ItemInstance equipped = GameSession.InTraining ? null : SaveSystem.Current.Weapon;
            Sprite icon = equipped != null ? ItemCatalog.Instance.IconOf(equipped) : weaponIcon;
            float width = equipped != null ? weaponWidth * 0.7f : weaponWidth;
            Vector2 size = new Vector2(width, width * icon.rect.height / icon.rect.width);
            gun = HudUI.NewRect("Calor da arma", glass);
            Image silhouette = HudUI.NewImage("Silhueta", gun, icon, HudStyle.Fade(style.Plate, 0.92f), size);
            Outline edge = silhouette.gameObject.AddComponent<Outline>();
            edge.effectColor = HudStyle.Fade(style.Neutral, 0.9f);
            edge.effectDistance = new Vector2(1.5f, 1.5f);
            weaponFill = HudUI.NewImage("Calor", gun, icon, style.Neutral, size);
            weaponFill.type = Image.Type.Filled;
            weaponFill.fillMethod = Image.FillMethod.Horizontal;
            heatText = HudUI.NewText(gun, style.Bold, "", new Vector2(0f, size.y * 0.5f + 14f), style.NumberText, TextAnchor.MiddleCenter, style.Neutral);
            HudUI.AddEdge(heatText, 2f); // sem placa: o número fica sempre branco com borda escura, e a cor de alerta está na silhueta
        }

        private void LateUpdate()
        {
            bool firstPerson = ViewModeController.Instance.ShowsCockpit;
            group.alpha = firstPerson ? cockpit.Appear : 1f;
            glass.anchoredPosition = firstPerson ? cockpit.GlassOffset : Vector2.zero;
            Vector2 corner = firstPerson ? cornerFps : cornerTps;
            Vector2 map = firstPerson ? corner : mapTps;
            // Em telas menos largas que 16:9 os cantos chegam para dentro, senão ficam cortados.
            float side = (Mathf.Min(960f, HudUI.ScreenHeight * 0.5f * Screen.width / Screen.height) - 960f);
            corner.x += side;
            map.x += map.x > 0f ? side : -side;
            RadarSlot.anchoredPosition = map;
            dash.anchoredPosition = -corner;
            gun.anchoredPosition = new Vector2(corner.x, -corner.y);
            if (strip.gameObject.activeSelf == firstPerson) strip.gameObject.SetActive(!firstPerson);
            if (!firstPerson) row.Refresh(missiles);

            shownHealth = Mathf.Lerp(shownHealth, PlayerHealth.Instance.Normalized, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            healthImage.rectTransform.anchorMax = new Vector2(shownHealth, 1f);
            bool critical = PlayerHealth.Instance.Normalized < criticalArmor;
            healthImage.color = critical ? style.Danger : style.Neutral;
            healthText.color = critical ? style.DangerText : style.Neutral;
            SetText(healthText, Mathf.CeilToInt(PlayerHealth.Instance.Current).ToString());
            float shield = PlayerHealth.Instance.Shield;
            SetText(shieldText, shield > 0f ? "+" + Mathf.CeilToInt(shield) : "");

            PlayerEnergy energy = PlayerEnergy.Instance;
            bool ready = Player.Instance.DashReady >= 1f && energy.CanDash;
            dashArc.Set(DashRadius, Mathf.Min(Player.Instance.DashReady, energy.Normalized / energy.DashFraction));
            dashArc.color = ready ? style.Neutral : style.Attention;
            dashText.color = ready ? style.Neutral : style.Label;

            float heat = weapons.Temperature;
            weaponFill.fillAmount = heat;
            weaponFill.color = weapons.IsOverheated ? style.Danger : style.Heat(heat);
            SetText(heatText, Mathf.RoundToInt(heat * 100f) + "%");
        }

        private static void SetText(Text text, string content)
        {
            if (text.text != content) text.text = content;
        }
    }
}
