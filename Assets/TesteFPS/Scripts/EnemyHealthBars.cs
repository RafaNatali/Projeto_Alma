using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Vida em cima da cabeça dos inimigos: ícone, nome e barra. Vale para os dois modos.
    [DefaultExecutionOrder(195)]
    public class EnemyHealthBars : MonoBehaviour
    {
        private class Bar
        {
            public RectTransform root;
            public CanvasGroup group;
            public RectTransform fill, trail;
            public Image icon;
            public Text label;
            public float shown = 1f;
        }

        [SerializeField] private AimSystem aim;
        [SerializeField] private Font font;
        [Tooltip("Até esta distância a barra aparece sempre (m).")]
        [SerializeField] private float alwaysRange = 36f;
        [Tooltip("Mais longe, aparece só para o alvo da mira e para quem apanhou há pouco (s).")]
        [SerializeField] private float afterDamage = 4f;
        [SerializeField] private LayerMask worldMask = 1;
        [SerializeField] private Color health = new Color(0.86f, 0.17f, 0.13f, 1f);
        [Tooltip("Pedaço que acabou de ser perdido.")]
        [SerializeField] private Color lost = new Color(1f, 0.85f, 0.6f, 1f);

        private const float Width = 200f;
        private readonly Dictionary<Enemy, Bar> bars = new Dictionary<Enemy, Bar>();
        private RectTransform root;

        private void Start()
        {
            root = HudController.NewRect("Vida dos inimigos", transform);
            root.SetAsFirstSibling(); // a mira fica por cima
        }

        private void LateUpdate()
        {
            foreach (Bar bar in bars.Values) bar.group.alpha = 0f;

            Camera cam = Camera.main;
            foreach (Enemy enemy in Enemy.Active)
            {
                if (!bars.TryGetValue(enemy, out Bar bar)) bars[enemy] = bar = NewBar(enemy);

                float life = enemy.HealthNormalized;
                bar.shown = life > bar.shown ? life : Mathf.MoveTowards(bar.shown, life, Time.deltaTime * 0.7f);

                float distance = Vector3.Distance(cam.transform.position, enemy.HeadPoint);
                bool important = enemy == aim.AutoTarget || enemy == aim.AssistTarget || Time.time - enemy.LastDamageTime < afterDamage;
                if (distance > alwaysRange && !important) continue;
                Vector2 offset = aim.ScreenOffset(enemy.HeadPoint);
                if (Mathf.Abs(offset.y) > 0.6f || Mathf.Abs(offset.x) > cam.aspect * 0.6f) continue;
                if (Physics.Linecast(cam.transform.position, enemy.HeadPoint, worldMask, QueryTriggerInteraction.Ignore)) continue;

                bar.group.alpha = important ? 1f : Mathf.Clamp01((alwaysRange - distance) / 6f) * 0.85f;
                bar.fill.anchorMax = new Vector2(life, 1f);
                bar.trail.anchorMax = new Vector2(bar.shown, 1f);
                float scale = Mathf.Clamp(24f / distance, 0.6f, 1.15f);
                bar.root.localScale = Vector3.one * scale;
                bar.root.anchoredPosition = offset * HudController.ScreenHeight + Vector2.up * (26f * scale);
            }
        }

        private Bar NewBar(Enemy enemy)
        {
            Bar bar = new Bar { root = HudController.NewRect("Vida " + enemy.DisplayName, root) };
            bar.group = bar.root.gameObject.AddComponent<CanvasGroup>();

            HudController.NewImage("Borda", bar.root, null, new Color(1f, 1f, 1f, 0.55f), Vector2.one * 42f).rectTransform.anchoredPosition = new Vector2(-Width * 0.5f - 27f, 10f);
            HudController.NewImage("Quadro", bar.root, null, new Color(0.08f, 0.1f, 0.12f, 1f), Vector2.one * 38f).rectTransform.anchoredPosition = new Vector2(-Width * 0.5f - 27f, 10f);
            bar.icon = HudController.NewImage("Ícone", bar.root, enemy.Icon, Color.white, Vector2.one * 32f);
            bar.icon.rectTransform.anchoredPosition = new Vector2(-Width * 0.5f - 27f, 10f);

            HudController.NewImage("Fundo", bar.root, null, new Color(0.05f, 0.02f, 0.02f, 0.75f), new Vector2(Width + 2f, 12f)).rectTransform.anchoredPosition = new Vector2(0f, -5f);
            RectTransform slot = HudController.NewRect("Barra", bar.root);
            slot.sizeDelta = new Vector2(Width, 10f);
            slot.anchoredPosition = new Vector2(0f, -5f);
            bar.trail = NewFill(slot, lost);
            bar.fill = NewFill(slot, health);
            bar.label = HudController.NewText(bar.root, font, enemy.DisplayName, new Vector2(-Width * 0.5f, 17f), 22, TextAnchor.MiddleLeft, Color.white);
            return bar;
        }

        private static RectTransform NewFill(Transform parent, Color color)
        {
            RectTransform rect = HudController.NewImage("Valor", parent, null, color, Vector2.zero).rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
