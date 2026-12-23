using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Radar e contagem de abates, no mesmo canto nos dois modos. Em cima = para onde a câmera olha.
    [DefaultExecutionOrder(200)]
    public class HudRadar : MonoBehaviour
    {
        [SerializeField] private HudStyle style;
        [SerializeField] private CockpitHud cockpitHud;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private Sprite skull;
        [Tooltip("Alcance do radar (m). É a distância máxima em que um inimigo atira.")]
        [SerializeField] private float range = 60f;

        private const float Radius = 64f;
        private readonly List<UIArc> blips = new List<UIArc>();
        private RectTransform root;
        private Text killsText;
        private Image skullImage;
        private float killPop;
        private int shownKills = -1;

        private void Start()
        {
            root = HudUI.NewRect("Radar", cockpitHud.RadarSlot);
            HudUI.NewArc("Fundo", root, style.Plate, Radius * 0.5f, Radius, 0f, 360f);
            HudUI.NewArc("Borda", root, HudStyle.Fade(style.Neutral, 0.5f), Radius, 1.5f, 0f, 360f);
            HudUI.NewArc("Meio", root, HudStyle.Fade(style.Neutral, 0.18f), Radius * 0.5f, 1f, 0f, 360f);
            HudUI.NewArc("Frente", root, style.Neutral, Radius, 3f, 78f, 24f);
            HudUI.NewArc("Eu", root, style.Neutral, 1.5f, 3f, 0f, 360f);

            RectTransform kills = HudUI.NewImage("Abates", root, null, style.Plate, new Vector2(84f, 30f), new Vector2(0f, -Radius - 24f)).rectTransform;
            skullImage = HudUI.NewImage("Caveira", kills, skull, style.Label, Vector2.one * 20f, new Vector2(-22f, 0f));
            killsText = HudUI.NewText(kills, style.Bold, "", new Vector2(-4f, 0f), style.NumberText, TextAnchor.MiddleLeft, style.Neutral);
        }

        private void LateUpdate()
        {
            float yaw = Camera.main.transform.eulerAngles.y;
            Vector3 origin = Player.Instance.transform.position;
            int used = 0;
            foreach (Enemy enemy in Enemy.Active)
            {
                Vector3 rel = Quaternion.Euler(0f, -yaw, 0f) * (enemy.Center - origin);
                Vector2 point = new Vector2(rel.x, rel.z) / range;
                bool inside = point.sqrMagnitude < 1f;
                if (used == blips.Count) blips.Add(HudUI.NewArc("Inimigo", root, style.Danger, 1.25f, 2.5f, 0f, 360f));
                UIArc blip = blips[used++];
                blip.enabled = true;
                // Fora do alcance: só um ponto fraco na borda, para saber o lado sem encher o radar.
                blip.rectTransform.anchoredPosition = (inside ? point : point.normalized) * (Radius - 5f);
                blip.rectTransform.localScale = Vector3.one * (inside ? 1f : 0.75f);
                blip.color = HudStyle.Fade(style.Danger, inside ? 1f : 0.45f);
            }
            for (int i = used; i < blips.Count; i++) blips[i].enabled = false;

            if (shownKills != spawner.Kills)
            {
                if (shownKills >= 0 && spawner.Kills > shownKills) killPop = 1f;
                shownKills = spawner.Kills;
                killsText.text = shownKills.ToString();
            }
            killPop = Mathf.MoveTowards(killPop, 0f, Time.unscaledDeltaTime / 0.25f);
            skullImage.rectTransform.localScale = Vector3.one * (1f + killPop * 0.25f);
        }
    }
}
