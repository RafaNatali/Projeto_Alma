using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Mapa e contagem de abates. Em 3ª pessoa fica grande, em cima à esquerda. No cockpit fica menor, em cima à direita.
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
        [Tooltip("Tamanho do mapa no cockpit, em relação ao da 3ª pessoa.")]
        [SerializeField, Range(0.4f, 1f)] private float cockpitScale = 0.7f;

        private const float Radius = 100f;
        private RadarDots dots;
        private RectTransform map, kills;
        private Text killsText;
        private Image skullImage;
        private float killPop;
        private int shownKills = -1;

        private void Start()
        {
            map = HudUI.NewRect("Mapa", cockpitHud.RadarSlot);
            HudUI.NewArc("Fundo", map, HudStyle.Fade(style.Plate, 0.55f), Radius * 0.5f, Radius, 0f, 360f);
            HudUI.NewArc("Borda", map, HudStyle.Fade(style.Neutral, 0.9f), Radius, 2.5f, 0f, 360f);
            HudUI.NewArc("Meio", map, HudStyle.Fade(style.Neutral, 0.25f), Radius * 0.5f, 1.5f, 0f, 360f);
            HudUI.NewArc("Frente", map, style.Neutral, Radius + 8f, 5f, 60f, 60f);
            HudUI.NewArc("Eu", map, style.Neutral, 2f, 4f, 0f, 360f);

            dots = HudUI.NewRect("Pontos", map).gameObject.AddComponent<RadarDots>();
            dots.raycastTarget = false;

            kills = HudUI.NewImage("Abates", cockpitHud.RadarSlot, null, style.Plate, new Vector2(84f, 30f)).rectTransform;
            skullImage = HudUI.NewImage("Caveira", kills, skull, style.Label, Vector2.one * 20f, new Vector2(-22f, 0f));
            killsText = HudUI.NewText(kills, style.Bold, "", new Vector2(-4f, 0f), style.NumberText, TextAnchor.MiddleLeft, style.Neutral);
        }

        private void LateUpdate()
        {
            // Só o mapa muda de tamanho: a contagem de abates continua legível nos dois modos.
            float scale = ViewModeController.Instance.ShowsCockpit ? cockpitScale : 1f;
            map.localScale = Vector3.one * scale;
            kills.anchoredPosition = new Vector2(0f, -Radius * scale - 26f);

            float yaw = Camera.main.transform.eulerAngles.y;
            Vector3 origin = Player.Instance.transform.position;
            dots.Clear();
            foreach (Enemy enemy in Enemy.Active)
            {
                Vector3 rel = Quaternion.Euler(0f, -yaw, 0f) * (enemy.Center - origin);
                Vector2 point = new Vector2(rel.x, rel.z) / range;
                bool inside = point.sqrMagnitude < 1f;
                if (enemy.IsBoss) // chefe: sempre visível, mesmo fora do alcance
                {
                    dots.Add((inside ? point : point.normalized) * (Radius - 12f), 10f, style.Danger);
                    continue;
                }
                // Fora do alcance: só um ponto fraco na borda, para saber o lado sem encher o mapa.
                dots.Add((inside ? point : point.normalized) * (Radius - 12f), inside ? 5f : 3.5f, HudStyle.Fade(style.Danger, inside ? 1f : 0.45f));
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
                killsText.text = shownKills.ToString();
            }
            killPop = Mathf.MoveTowards(killPop, 0f, Time.unscaledDeltaTime / 0.25f);
            skullImage.rectTransform.localScale = Vector3.one * (1f + killPop * 0.25f);
        }

        // Lugar da arena: se estiver longe, fica na borda, do lado certo.
        private void AddSpot(Vector3 position, float yaw, float range, float size, Color color, int sides = 8)
        {
            Vector3 rel = Quaternion.Euler(0f, -yaw, 0f) * (position - Player.Instance.transform.position);
            dots.Add(Vector2.ClampMagnitude(new Vector2(rel.x, rel.z) / range, 1f) * (Radius - 12f), size, color, sides);
        }
    }
}
