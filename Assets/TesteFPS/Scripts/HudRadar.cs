using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Placa do lugar com os abates, e o mapa. O mapa fica embaixo da placa.
    // Em cima = para onde a câmera olha.
    [DefaultExecutionOrder(200)]
    public class HudRadar : MonoBehaviour
    {
        [SerializeField] private HudStyle style;
        [SerializeField] private CockpitHud cockpitHud;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private Sprite skull;
        [Tooltip("Alcance do radar (m). É a distância máxima em que um inimigo atira.")]
        [SerializeField] private float range = 60f;

        private const float Radius = 100f;
        private RadarDots dots;
        private RectTransform map;
        private Text killsText, killsLabel;
        private Image skullImage;
        private float killPop;
        private int shownKills = -1;

        private void Start()
        {
            map = HudUI.NewRect("Mapa", cockpitHud.RadarSlot);
            HudUI.NewArc("Fundo", map, style.Plate, Radius * 0.5f, Radius, 0f, 360f);
            HudUI.NewArc("Borda", map, HudStyle.Fade(style.Neutral, 0.3f), Radius, 1.5f, 0f, 360f);
            HudUI.NewArc("Meio", map, HudStyle.Fade(style.Neutral, 0.25f), Radius * 0.5f, 1.5f, 0f, 360f);
            HudUI.NewArc("Eu", map, style.Neutral, 2f, 4f, 0f, 360f);

            dots = HudUI.NewRect("Pontos", map).gameObject.AddComponent<RadarDots>();
            dots.raycastTarget = false;

            RectTransform sector = cockpitHud.SectorSlot;
            HudUI.NewCode(sector, style, GameSession.PlaceCode, GameSession.PlaceName, new Vector2(-154f, 19f), 56f);
            HudUI.NewImage("Linha", sector, null, style.Line, new Vector2(308f, 1.5f), new Vector2(0f, -9f));
            skullImage = HudUI.NewImage("Caveira", sector, skull, style.Neutral, Vector2.one * 24f, new Vector2(-118f, -28f));
            killsText = HudUI.NewText(sector, style.Mono, "", new Vector2(-96f, -28f), 24, TextAnchor.MiddleLeft, style.Neutral);
            killsLabel = HudUI.NewText(sector, style.Regular, "abates", new Vector2(-60f, -28f), 20, TextAnchor.MiddleLeft, style.Label);
        }

        private void LateUpdate()
        {
            float yaw = Camera.main.transform.eulerAngles.y;
            Vector3 origin = Player.Instance.transform.position;
            dots.Clear();
            dots.Add(new Vector2(0f, Radius - 14f), 9f, style.Neutral, 3); // para onde a câmera olha
            foreach (Enemy enemy in Enemy.Active)
            {
                Vector3 rel = Quaternion.Euler(0f, -yaw, 0f) * (enemy.Center - origin);
                Vector2 point = new Vector2(rel.x, rel.z) / range;
                bool inside = point.sqrMagnitude < 1f;
                if (enemy.IsBoss) // chefe: sempre visível, mesmo fora do alcance
                {
                    dots.Add((inside ? point : point.normalized) * (Radius - 12f), 10f, style.Danger);
                    AddHeight((inside ? point : point.normalized) * (Radius - 12f), rel.y, style.Danger, 10f);
                    continue;
                }
                if (inside) AddHeight(point * (Radius - 12f), rel.y, HudStyle.Fade(style.Danger, 0.8f));
                // Fora do alcance: só um ponto fraco na borda, para saber o lado sem encher o mapa.
                dots.Add((inside ? point : point.normalized) * (Radius - 12f), inside ? 6f : 4f, HudStyle.Fade(style.Danger, inside ? 1f : 0.45f), 4);
            }
            if (RunController.IsRunning) foreach (RunCrate crate in RunController.Instance.Crates) AddSpot(crate.transform.position, yaw, range, 8f, style.Attention);
            if (ArenaDirector.Instance != null) foreach (ArenaPlace place in ArenaDirector.Instance.Places) 
            {
                // A extração pisca e é bem maior que o resto.
                bool exit = place.Kind == PlaceKind.Extracao;
                AddSpot(place.transform.position, yaw, range, exit ? 20f + Mathf.Sin(Time.time * 6f) * 4f : 11f, exit ? ArenaDirector.ExtractionColor : place.Color, 4);
            }
            // Engrama no chão. A peça lendária de Sensores também mostra as elites, de qualquer distância.
            if (EngramBag.Instance != null) foreach (EngramPickup item in EngramBag.Instance.OnGround) AddSpot(item.transform.position, yaw, range, 9f, RarityStyle.ColorOf(item.Engram.rarity), 4);
            // Incursão: acampamentos (somem quando limpos) e a âncora da Sombra, de qualquer distância.
            if (CampDirector.Instance != null) foreach (Camp camp in CampDirector.Instance.Camps) if (!camp.IsCleared) AddSpot(camp.transform.position, yaw, range, 14f, camp.IsFighting ? style.Danger : style.Attention, 3);
            if (ShadowAlert.Instance != null && ShadowAlert.Instance.Anchor != null) AddSpot(ShadowAlert.Instance.Anchor.transform.position, yaw, range, 13f, ShadowAlert.Instance.Color, 4);
            if (LoadoutPerks.Has(Perk.OlhoDeAuditoria)) foreach (Enemy enemy in Enemy.Active) if (enemy.IsElite) AddSpot(enemy.Center, yaw, range, 9f, style.Attention, 3);
            // Powerup raro ou melhor.
            if (PowerupEffects.Instance != null)
                foreach (Powerup item in PowerupEffects.Instance.OnGround)
                    if (item.Info.rarity >= Rarity.Raro) AddSpot(item.transform.position, yaw, range, 7f, RarityStyle.ColorOf(item.Info.rarity));
            dots.Draw();

            if (shownKills != spawner.Kills)
            {
                if (shownKills >= 0 && spawner.Kills > shownKills) killPop = 1f;
                shownKills = spawner.Kills;
                killsText.text = shownKills.ToString("N0", RunResultPanel.Culture);
                killsLabel.rectTransform.anchoredPosition = new Vector2(-88f + killsText.preferredWidth, -28f);
            }
            killPop = Mathf.MoveTowards(killPop, 0f, Time.unscaledDeltaTime / 0.25f);
            skullImage.rectTransform.localScale = Vector3.one * (1f + killPop * 0.25f);
        }

        // Lugar da arena: se estiver longe, fica na borda, do lado certo.
        private void AddSpot(Vector3 position, float yaw, float range, float size, Color color, int sides = 8)
        {
            Vector2 point = PointOf(position, yaw);
            dots.Add(point, size, color, sides);
            AddHeight(point, position.y - Player.Instance.transform.position.y, color, size);
        }

        // Onde um lugar aparece no radar. Fora do alcance, fica na borda.
        public Vector2 PointOf(Vector3 position, float yaw)
        {
            Vector3 rel = Quaternion.Euler(0f, -yaw, 0f) * (position - Player.Instance.transform.position);
            return Vector2.ClampMagnitude(new Vector2(rel.x, rel.z) / range, 1f) * (Radius - 12f);
        }

        // Gravidade zero: uma pontinha em cima ou embaixo do ponto diz se aquilo está acima ou abaixo do mecha.
        private void AddHeight(Vector2 point, float height, Color color, float size = 6f)
        {
            if (!ZeroGravity.Active || Mathf.Abs(height) < 8f) return;
            float far = Mathf.Lerp(4f, 9f, Mathf.InverseLerp(8f, 45f, Mathf.Abs(height)));
            dots.Add(point + Vector2.up * (Mathf.Sign(height) * (size + far)), 3f, color, 4);
        }
    }
}
