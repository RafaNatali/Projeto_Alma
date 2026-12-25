using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Estado do mecha nas bordas da tela, com o mesmo lugar para cada coisa nos dois modos:
    // lugar e abates em cima à esquerda, vida em cima no meio, dash e mísseis embaixo à esquerda, calor da arma embaixo à direita.
    // Em 1ª pessoa fica projetado no vidro (balança com a cabine) e a fileira de baixo está no painel físico.
    [DefaultExecutionOrder(192)]
    public class CockpitHud : MonoBehaviour
    {
        [Header("Componentes")]
        [SerializeField] private HudStyle style;
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;
        [Tooltip("Silhueta branca da arma. Enche conforme o calor.")]
        [SerializeField] private Sprite weaponIcon;
        [Tooltip("Largura da silhueta da arma (pixels em 1080p).")]
        [SerializeField] private float silhouetteWidth = 180f;
        [SerializeField] private Sprite missileIcon;

        [Header("Lugar de cada peça, a partir do centro (pixels em 1080p)")]
        [SerializeField] private Vector2 sectorPlace = new Vector2(-762f, 453f);
        [SerializeField] private Vector2 mapPlace = new Vector2(-800f, 276f);
        [SerializeField] private Vector2 dashPlace = new Vector2(-852f, -440f);
        [SerializeField] private Vector2 missilePlace = new Vector2(-716f, -440f);
        [SerializeField] private Vector2 weaponPlace = new Vector2(742f, -450f);
        [Tooltip("Abaixo desta fração a blindagem fica vermelha.")]
        [SerializeField, Range(0f, 1f)] private float criticalArmor = 0.3f;

        public RectTransform RadarSlot { get; private set; }
        public RectTransform SectorSlot { get; private set; } // placa do lugar; quem escreve nela é o HudRadar

        private const float DashRadius = 56f;
        private RectTransform glass, dash, missile, gun, strip;
        private Image healthImage, weaponFill;
        private Text healthText, shieldText, dashText, heatText;
        private UIArc dashArc, missileArc;
        private Image missileImage;
        private Text missileText;
        private float missilePulse, missileShake; // 1 = acabou de ficar pronto / apertou antes da hora
        private bool wasRecharging;
        private MechaRow row;
        private float shownHealth = 1f;

        private void Awake()
        {
            glass = HudUI.NewRect("Estado do mecha", transform);
            RadarSlot = HudUI.NewRect("Lugar do radar", glass);
            SectorSlot = HudUI.NewPlate("Lugar", glass, style, new Vector2(308f, 94f)).rectTransform;
            BuildArmor();
            BuildDash();
            BuildMissiles();
            BuildWeapon();

            strip = HudUI.NewPlate("Faixa", glass, style, new Vector2(100f, 60f), new Vector2(0f, -474f)).rectTransform;
            row = new MechaRow(strip, style, Vector2.zero, 1.2f);
            strip.sizeDelta = new Vector2(row.Width + 44f, 60f);
        }

        private void Start()
        {
            PlayerEnergy.Instance.OnDenied += row.ShowDenied;
            missiles.OnNotReady += Missiles_NotReady;
            HudBoot.Play(glass, 0.15f);
        }

        private void OnDestroy()
        {
            if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.OnDenied -= row.ShowDenied;
            if (missiles != null) missiles.OnNotReady -= Missiles_NotReady;
        }

        private void Missiles_NotReady() => missileShake = 1f;

        private void BuildArmor()
        {
            RectTransform armor = HudUI.NewPlate("Blindagem", glass, style, new Vector2(500f, 54f), new Vector2(0f, 408f)).rectTransform;
            HudUI.NewText(armor, style.Bold, "VIDA", new Vector2(-230f, 0f), 28, TextAnchor.MiddleLeft, style.Neutral);
            healthImage = HudUI.NewBar("Vida do mecha", armor, style.Track, style.Focus, new Vector2(290f, 20f), new Vector2(-14f, 0f));
            HudUI.Divide(healthImage.transform.parent, 290f, 20f, 4, style.Ink);
            healthText = HudUI.NewText(armor, style.Mono, "", new Vector2(230f, 0f), 30, TextAnchor.MiddleRight, style.Neutral);
            shieldText = HudUI.NewText(armor, style.Mono, "", new Vector2(264f, 0f), 26, TextAnchor.MiddleLeft, style.Attention);
        }

        private void BuildDash()
        {
            dash = HudUI.NewRect("Dash", glass);
            HudUI.NewArc("Fundo", dash, style.Plate, DashRadius * 0.5f, DashRadius, 0f, 360f);
            HudUI.NewArc("Trilho", dash, style.Track, DashRadius, 5f, 90f, -360f);
            dashArc = HudUI.NewArc("Carga", dash, style.Attention, DashRadius, 5f, 90f, -360f);
            dashText = HudUI.NewText(dash, style.Bold, "DASH", Vector2.zero, 28, TextAnchor.MiddleCenter, style.Neutral);
        }

        // Igual ao dash: o anel enche durante a recarga. No meio, os segundos que faltam ou quantos mísseis dá para lançar.
        private void BuildMissiles()
        {
            missile = HudUI.NewRect("Mísseis", glass);
            HudUI.NewArc("Fundo", missile, style.Plate, DashRadius * 0.5f, DashRadius, 0f, 360f);
            HudUI.NewArc("Trilho", missile, style.Track, DashRadius, 5f, 90f, -360f);
            missileArc = HudUI.NewArc("Recarga", missile, style.Attention, DashRadius, 5f, 90f, -360f);
            missileImage = HudUI.NewImage("Ícone dos mísseis", missile, missileIcon, style.Neutral, Vector2.one * 36f, new Vector2(0f, 20f));
            missileImage.preserveAspect = true;
            missileText = HudUI.NewText(missile, style.Mono, "", new Vector2(0f, -17f), 34, TextAnchor.MiddleCenter, style.Neutral);
        }

        private void UpdateMissiles()
        {
            bool recharging = missiles.CooldownLeft > 0f;
            if (wasRecharging && !recharging) missilePulse = 1f;
            wasRecharging = recharging;
            missilePulse = Mathf.MoveTowards(missilePulse, 0f, Time.unscaledDeltaTime / 0.45f);
            missileShake = Mathf.MoveTowards(missileShake, 0f, Time.unscaledDeltaTime / 0.35f);

            int count = missiles.IsLocking ? missiles.Locks.Count : Mathf.Min(missiles.MaxLocks, PlayerEnergy.Instance.AffordableMissiles);
            bool empty = !recharging && !missiles.IsLocking && count == 0; // recarregou, mas falta energia
            missileArc.Set(DashRadius, missiles.Ready);
            missileArc.color = empty || missileShake > 0f ? style.Danger : recharging ? style.Neutral : style.Attention;
            missileImage.color = recharging || empty ? style.Label : style.Neutral;
            missileText.color = empty ? style.DangerText : missiles.IsLocking ? style.Attention : style.Neutral;
            SetText(missileText, recharging ? missiles.CooldownLeft.ToString("0.0").Replace('.', ',') : count.ToString());
            missile.localScale = Vector3.one * (1f + 0.22f * missilePulse);
            missile.anchoredPosition += Vector2.right * (Mathf.Sin(missileShake * 40f) * 7f * missileShake);
        }

        // Silhueta que enche conforme o calor, com o número ao lado.
        private void BuildWeapon()
        {
            // Arma da Oficina: o ícone dela é quadrado, então fica um pouco menor para ocupar o mesmo lugar.
            ItemInstance equipped = GameSession.InTraining ? null : SaveSystem.Current.Weapon;
            Sprite icon = equipped != null ? ItemCatalog.Instance.IconOf(equipped) : weaponIcon;
            float width = equipped != null ? silhouetteWidth * 0.62f : silhouetteWidth;
            Vector2 size = new Vector2(width, width * icon.rect.height / icon.rect.width);
            gun = HudUI.NewPlate("Calor da arma", glass, style, new Vector2(340f, 108f)).rectTransform;
            Vector2 place = new Vector2(-58f, 0f);
            HudUI.NewImage("Silhueta", gun, icon, HudStyle.Fade(style.Label, 0.45f), size, place);
            weaponFill = HudUI.NewImage("Calor", gun, icon, style.Neutral, size, place);
            weaponFill.type = Image.Type.Filled;
            weaponFill.fillMethod = Image.FillMethod.Horizontal;
            HudUI.NewText(gun, style.Bold, weapons.IsMelee ? "ÍMPETO" : "CALOR", new Vector2(148f, 22f), 24, TextAnchor.MiddleRight, style.Label);
            heatText = HudUI.NewText(gun, style.Mono, "", new Vector2(148f, -14f), 34, TextAnchor.MiddleRight, style.Neutral);
        }

        private void LateUpdate()
        {
            // Em telas menos largas que 16:9 os cantos chegam para dentro, senão ficam cortados.
            float side = (Mathf.Min(960f, HudUI.ScreenHeight * 0.5f * Screen.width / Screen.height) - 960f);
            Place(SectorSlot, sectorPlace, side);
            Place(RadarSlot, mapPlace, side);
            Place(dash, dashPlace, side);
            Place(missile, missilePlace, side);
            Place(gun, weaponPlace, side);
            row.Refresh();
            UpdateMissiles();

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
            Color tint = weapons.IsMelee ? heat >= 0.98f ? style.Attention : style.Neutral : weapons.IsOverheated ? style.Danger : style.Heat(heat);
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
