using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Mapa da arena na tela de pause. O jogo está parado, então é desenhado uma vez, ao pausar.
    // O norte fica sempre para cima.
    public class PauseMap : MonoBehaviour
    {
        [Header("Plantas")]
        [Tooltip("Imagem vista de cima. Metade do lado que ela cobre, em metros.")]
        [SerializeField] private Sprite arena;
        [SerializeField] private float arenaHalf = 204f;
        [SerializeField] private Sprite training;
        [SerializeField] private float trainingHalf = 125f;
        [SerializeField] private Sprite orbit;
        [SerializeField] private float orbitHalf = 125f;

        [Header("Ícones")]
        [SerializeField] private Sprite arrow;
        [SerializeField] private Sprite boss, extraction, deposit, collector, terminal, crate, engram;

        private const float Size = 560f;
        private RectTransform content;
        private RadarDots dots;
        private HudStyle style;
        private float half;
        private int legendRow;

        public void Draw(Transform parent, Vector2 position)
        {
            if (content != null)
            {
                content.gameObject.SetActive(false); // some já: o Destroy só apaga no fim do quadro
                Destroy(content.gameObject);
            }
            style = MenuKit.Instance.Style;
            bool run = RunController.Instance != null && RunController.IsRunning;
            half = GameSession.InOrbit ? orbitHalf : run ? arenaHalf : trainingHalf;
            legendRow = 0;
            Sprite plan = GameSession.InOrbit ? orbit : run ? arena : training;

            content = HudUI.NewRect("Mapa", parent, position);
            HudUI.NewPlate("Placa", content, style, new Vector2(760f, 780f), new Vector2(0f, -40f));
            HudUI.NewImage("Planta", content, plan, plan == null ? new Color(0.03f, 0.05f, 0.08f, 0.9f) : Color.white, Vector2.one * Size);
            HudUI.NewText(content, style.Bold, GameSession.InOrbit ? "ÓRBITA O01" : run ? "PÁTIO S01" : "ARENA DE TREINO", new Vector2(-Size * 0.5f, Size * 0.5f + 28f), 30, TextAnchor.MiddleLeft, style.Neutral);
            HudUI.NewText(content, style.Mono, "cada quadro: 50 m", new Vector2(Size * 0.5f, Size * 0.5f + 26f), 18, TextAnchor.MiddleRight, style.Label);
            dots = HudUI.NewRect("Pontos", content).gameObject.AddComponent<RadarDots>();
            dots.raycastTarget = false;

            Player player = Player.Instance;
            Image me = Icon(arrow, player.transform.position, 34f, Color.white);
            me.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Camera.main.transform.eulerAngles.y);
            Legend(arrow, Color.white, "VOCÊ");
            DrawPlaces();
            DrawCamps();
            DrawItems(run);
            DrawEnemies();
            me.rectTransform.SetAsLastSibling(); // nada tampa o jogador
            dots.Draw();
        }

        private void DrawEnemies()
        {
            int commons = 0, elites = 0;
            foreach (Enemy enemy in Enemy.Active)
            {
                if (enemy.IsBoss)
                {
                    Icon(boss, enemy.Center, 40f, style.Danger);
                    Legend(boss, style.Danger, "CHEFE");
                }
                else if (enemy.IsElite)
                {
                    dots.Add(Point(enemy.Center), 8f, style.Attention, 3);
                    elites++;
                }
                else
                {
                    dots.Add(Point(enemy.Center), 4f, style.Danger);
                    commons++;
                }
            }
            if (elites > 0) Legend(null, style.Attention, "ELITE  " + elites, 3);
            if (commons > 0) Legend(null, style.Danger, "INIMIGO  " + commons);
        }

        private void DrawPlaces()
        {
            if (ArenaDirector.Instance == null) return;
            PlaceKind[] kinds = { PlaceKind.Extracao, PlaceKind.Jazida, PlaceKind.Coletor, PlaceKind.Terminal };
            Sprite[] icons = { extraction, deposit, collector, terminal };
            string[] names = { "EXTRAÇÃO", "JAZIDA", "COLETOR", "TERMINAL" };
            for (int i = 0; i < kinds.Length; i++)
            {
                int count = 0;
                bool exit = kinds[i] == PlaceKind.Extracao;
                Color color = Color.white;
                foreach (ArenaPlace place in ArenaDirector.Instance.Places)
                {
                    if (place.Kind != kinds[i]) continue;
                    count++;
                    color = exit ? ArenaDirector.ExtractionColor : place.Color;
                    Icon(icons[i], place.transform.position, exit ? 44f : 30f, color);
                    if (!exit) continue;
                    Vector2 point = Point(place.transform.position);
                    float below = point.y < -Size * 0.4f ? 34f : -34f; // perto da borda de baixo, o nome vai para cima
                    Text name = HudUI.NewText(content, style.Bold, "EXTRAÇÃO", point + Vector2.up * below, 20, TextAnchor.MiddleCenter, color);
                    HudUI.AddEdge(name, 2f);
                }
                if (count > 0) Legend(icons[i], color, names[i]);
            }
        }

        // Incursão: cada acampamento com o perigo e o prêmio, e a âncora da Sombra.
        private void DrawCamps()
        {
            if (CampDirector.Instance == null) return;
            foreach (Camp camp in CampDirector.Instance.Camps)
            {
                Color color = camp.IsCleared ? style.Label : camp.IsFighting ? style.Danger : style.Attention;
                Vector2 point = Point(camp.transform.position);
                dots.Add(point, 15f, color, 3);
                HudUI.AddEdge(HudUI.NewText(content, style.Bold, camp.Title, point + Vector2.down * 26f, 20, TextAnchor.MiddleCenter, color), 2f);
                string detail = camp.IsCleared ? "LIMPO" : camp.DangerText + "   " + camp.PrizeText;
                HudUI.AddEdge(HudUI.NewText(content, style.Regular, detail, point + Vector2.down * 48f, 18, TextAnchor.MiddleCenter, style.Neutral), 2f);
            }
            Legend(null, style.Attention, "ACAMPAMENTO", 3);
            ShadowAlert alert = ShadowAlert.Instance;
            if (alert == null || alert.Anchor == null) return;
            dots.Add(Point(alert.Anchor.transform.position), 14f, alert.Color, 4);
            Legend(null, alert.Color, "ÂNCORA", 4);
        }

        private void DrawItems(bool run)
        {
            if (!run) return;
            int supplies = 0;
            foreach (SupplyContainer item in SupplyContainer.All)
            {
                dots.Add(Point(item.transform.position), 6f, style.Neutral, 4);
                supplies++;
            }
            if (supplies > 0) Legend(null, style.Neutral, "CONTÊINER  " + supplies, 4);
            foreach (RunCrate item in RunController.Instance.Crates) Icon(crate, item.transform.position, 28f, style.Attention);
            if (RunController.Instance.Crates.Count > 0) Legend(crate, style.Attention, GameSession.InIncursion ? "CAIXA" : "CAIXA DE CHEFE");
            foreach (EngramPickup item in EngramBag.Instance.OnGround) Icon(engram, item.transform.position, 28f, RarityStyle.ColorOf(item.Engram.rarity));
            if (EngramBag.Instance.OnGround.Count > 0) Legend(engram, style.Neutral, "ENGRAMA");
        }

        // Metros da arena para pixels do mapa. O que estiver fora fica preso na borda.
        private Vector2 Point(Vector3 world)
        {
            float edge = Size * 0.5f - 8f;
            Vector2 point = new Vector2(world.x, world.z) / half * (Size * 0.5f);
            return new Vector2(Mathf.Clamp(point.x, -edge, edge), Mathf.Clamp(point.y, -edge, edge));
        }

        private Image Icon(Sprite sprite, Vector3 world, float size, Color color)
        {
            Image image = HudUI.NewImage("Ícone", content, sprite, color, Vector2.one * size, Point(world));
            image.preserveAspect = true;
            HudUI.AddEdge(image, 2f);
            return image;
        }

        // Só entra na legenda o que está no mapa agora. Três por linha.
        private void Legend(Sprite sprite, Color color, string label, int sides = 8)
        {
            Vector2 place = new Vector2(-Size * 0.5f + 14f + legendRow % 3 * 190f, -Size * 0.5f - 28f - legendRow / 3 * 34f);
            legendRow++;
            if (sprite == null) dots.Add(place, 8f, color, sides);
            else HudUI.NewImage("Ícone da legenda", content, sprite, color, Vector2.one * 26f, place).preserveAspect = true;
            HudUI.NewText(content, style.Regular, label, place + Vector2.right * 22f, 18, TextAnchor.MiddleLeft, style.Neutral);
        }
    }
}
