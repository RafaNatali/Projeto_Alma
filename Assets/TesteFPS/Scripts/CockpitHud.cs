using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Estado do mecha nas bordas da tela, com o mesmo lugar para cada coisa nos dois modos:
    // lugar e abates em cima à esquerda, vida em cima no meio, dash embaixo à esquerda, calor da arma embaixo à direita.
    // Só o mapa muda de lado: em cima à direita no cockpit, embaixo da placa do lugar em 3ª pessoa.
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
        [SerializeField] private float silhouetteWidth = 180f;
        [SerializeField] private Sprite missileIcon;

        [Header("Lugar de cada peça, a partir do centro (pixels em 1080p)")]
        [SerializeField] private Vector2 sectorPlace = new Vector2(-762f, 453f);
        [SerializeField] private Vector2 mapPlaceTps = new Vector2(-800f, 276f);
        [SerializeField] private Vector2 dashPlaceTps = new Vector2(-852f, -440f);
        [SerializeField] private Vector2 weaponPlaceTps = new Vector2(742f, -450f);
        [Tooltip("1ª pessoa: por dentro das divisórias do cockpit.")]
        [SerializeField] private Vector2 mapPlaceFps = new Vector2(690f, 312f);
        [SerializeField] private Vector2 dashPlaceFps = new Vector2(-640f, -330f);
        [SerializeField] private Vector2 weaponPlaceFps = new Vector2(540f, -340f);
        [Tooltip("Abaixo desta fração a blindagem fica vermelha.")]
        [SerializeField, Range(0f, 1f)] private float criticalArmor = 0.3f;

        public RectTransform RadarSlot { get; private set; }
        public RectTransform SectorSlot { get; private set; } // placa do lugar; quem escreve nela é o HudRadar

        private const float DashRadius = 56f;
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
            SectorSlot = HudUI.NewPlate("Lugar", glass, style, new Vector2(308f, 94f)).rectTransform;
            BuildArmor();
            BuildDash();
            BuildWeapon();

            strip = HudUI.NewPlate("Faixa", glass, style, new Vector2(100f, 60f), new Vector2(0f, -474f)).rectTransform;
            row = new MechaRow(strip, style, Vector2.zero, 1.2f, missileIcon);
            strip.sizeDelta = new Vector2(row.Width + 44f, 60f);
        }

        private void Start() => PlayerEnergy.Instance.OnDenied += row.ShowDenied;

        private void OnDestroy()
        {
            if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.OnDenied -= row.ShowDenied;
        }

        private void BuildArmor()
        {
            RectTransform armor = HudUI.NewPlate("Blindagem", glass, style, new Vector2(500f, 54f), new Vector2(0f, 408f)).rectTransform;
            HudUI.NewText(armor, style.Bold, "VIDA", new Vector2(-230f, 0f), 28, TextAnchor.MiddleLeft, style.Neutral);
            healthImage = HudUI.NewBar("Vida do mecha", armor, style.Track, style.Focus, new Vector2(290f, 20f), new Vector2(-14f, 0f));
            HudUI.Divide(healthImage.transform.parent, 290f, 20f, 4, style.Ink);
            healthText = HudUI.NewText(armor, style.Mono, "", new Vector2(230f, 0f), 30, TextAnchor.MiddleRight, style.Neutral);
            shieldText = HudUI.NewText(armor, style.Mono, "", new Vector2(264f, 0f), 26, TextAnchor.MiddleLeft, style.Attention);
            HudUI.AddEdge(shieldText, 2f);
        }

        private void BuildDash()
        {
            dash = HudUI.NewRect("Dash", glass);
            HudUI.NewArc("Fundo", dash, style.Plate, DashRadius * 0.5f, DashRadius, 0f, 360f);
            HudUI.NewArc("Trilho", dash, style.Track, DashRadius, 5f, 90f, -360f);
            dashArc = HudUI.NewArc("Carga", dash, style.Attention, DashRadius, 5f, 90f, -360f);
            dashText = HudUI.NewText(dash, style.Bold, "DASH", Vector2.zero, 28, TextAnchor.MiddleCenter, style.Neutral);
        }

        // Silhueta que enche conforme o calor, com o número ao lado. Igual em 1ª e 3ª pessoa.
        private void BuildWeapon()
        {
            // Arma da Oficina: o ícone dela é quadrado, então fica um pouco menor para ocupar o mesmo lugar.
            ItemInstance equipped = GameSession.InTraining ? null : SaveSystem.Current.Weapon;
            Sprite icon = equipped != null ? ItemCatalog.Instance.IconOf(equipped) : weaponIcon;
            float width = equipped != null ? silhouetteWidth * 0.62f : silhouetteWidth;
            Vector2 size = new Vector2(width, width * icon.rect.height / icon.rect.width);
            gun = HudUI.NewPlate("Calor da arma", glass, style, new Vector2(340f, 108f)).rectTransform;
            Vector2 place = new Vector2(-58f, 0f);
            Image silhouette = HudUI.NewImage("Silhueta", gun, icon, style.Ink, size, place);
            Outline edge = silhouette.gameObject.AddComponent<Outline>();
            edge.effectColor = HudStyle.Fade(style.Neutral, 0.9f);
            edge.effectDistance = new Vector2(1.5f, 1.5f);
            weaponFill = HudUI.NewImage("Calor", gun, icon, style.Neutral, size, place);
            weaponFill.type = Image.Type.Filled;
            weaponFill.fillMethod = Image.FillMethod.Horizontal;
            HudUI.NewText(gun, style.Bold, "CALOR", new Vector2(148f, 22f), 24, TextAnchor.MiddleRight, style.Label);
            heatText = HudUI.NewText(gun, style.Mono, "", new Vector2(148f, -14f), 34, TextAnchor.MiddleRight, style.Neutral);
        }

        private void LateUpdate()
        {
            bool firstPerson = ViewModeController.Instance.ShowsCockpit;
            group.alpha = firstPerson ? cockpit.Appear : 1f;
            glass.anchoredPosition = firstPerson ? cockpit.GlassOffset : Vector2.zero;
            // Em telas menos largas que 16:9 os cantos chegam para dentro, senão ficam cortados.
            float side = (Mathf.Min(960f, HudUI.ScreenHeight * 0.5f * Screen.width / Screen.height) - 960f);
            Place(SectorSlot, sectorPlace, side);
            Place(RadarSlot, firstPerson ? mapPlaceFps : mapPlaceTps, side);
            Place(dash, firstPerson ? dashPlaceFps : dashPlaceTps, side);
            Place(gun, firstPerson ? weaponPlaceFps : weaponPlaceTps, side);
            if (strip.gameObject.activeSelf == firstPerson) strip.gameObject.SetActive(!firstPerson);
            if (!firstPerson) row.Refresh(missiles);

            shownHealth = Mathf.Lerp(shownHealth, PlayerHealth.Instance.Normalized, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            healthImage.rectTransform.anchorMax = new Vector2(shownHealth, 1f);
            bool critical = PlayerHealth.Instance.Normalized < criticalArmor;
            healthImage.color = critical ? style.Danger : style.Focus;
            healthText.color = critical ? style.DangerText : style.Neutral;
            SetText(healthText, Mathf.CeilToInt(PlayerHealth.Instance.Current).ToString());
            float shield = PlayerHealth.Instance.Shield;
            SetText(shieldText, shield > 0f ? "+" + Mathf.CeilToInt(shield) : "");

            PlayerEnergy energy = PlayerEnergy.Instance;
            bool ready = Player.Instance.DashReady >= 1f && energy.CanDash;
            dashArc.Set(DashRadius, Mathf.Min(Player.Instance.DashReady, energy.Normalized / energy.DashFraction));
            dashArc.color = ready ? style.Attention : style.Label;
            dashText.color = ready ? style.Neutral : style.Label;

            float heat = weapons.Temperature;
            weaponFill.fillAmount = heat;
            Color tint = weapons.IsOverheated ? style.Danger : style.Heat(heat);
            weaponFill.color = tint;
            heatText.color = tint;
            SetText(heatText, Mathf.RoundToInt(heat * 100f) + "%");
        }

        private static void Place(RectTransform piece, Vector2 place, float side) =>
            piece.anchoredPosition = place + Vector2.right * (place.x > 0f ? side : -side);

        private static void SetText(Text text, string content)
        {
            if (text.text != content) text.text = content;
        }
    }
}
