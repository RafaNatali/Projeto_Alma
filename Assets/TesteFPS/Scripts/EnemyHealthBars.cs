using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Vida em cima da cabeça dos inimigos, só perto da retícula. O alvo da mira ganha ícone e nome; os outros, só a barra.
    [DefaultExecutionOrder(195)]
    public class EnemyHealthBars : MonoBehaviour
    {
        private class Bar
        {
            public RectTransform root;
            public CanvasGroup group, details;
            public RectTransform fill, trail;
            public float shown = 1f;
        }

        [SerializeField] private AimSystem aim;
        [SerializeField] private Font font;
        [Tooltip("Distância máxima até o centro da mira (pixels em 1080p).")]
        [SerializeField] private float reticleRadius = 420f;
        [Tooltip("Mais longe que isto, a barra aparece só no alvo e em quem apanhou há pouco (m).")]
        [SerializeField] private float maxRange = 36f;
        [Tooltip("Tempo que conta como \"apanhou há pouco\" (s).")]
        [SerializeField] private float afterDamage = 4f;
        [SerializeField] private LayerMask worldMask = 1;
        [SerializeField] private Color health = new Color(0.86f, 0.17f, 0.13f, 1f);
        [Tooltip("Pedaço que acabou de ser perdido.")]
        [SerializeField] private Color lost = new Color(1f, 0.85f, 0.6f, 1f);

        private const float Width = 96f;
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
                if (distance > maxRange && !important) continue;
                Vector2 offset = aim.ScreenOffset(enemy.HeadPoint);
                float fromReticle = offset.magnitude * HudController.ScreenHeight;
                if (fromReticle > reticleRadius) continue;
                if (Physics.Linecast(cam.transform.position, enemy.HeadPoint, worldMask, QueryTriggerInteraction.Ignore)) continue;

                bool target = enemy == aim.AutoTarget || enemy == aim.AssistTarget;
                bar.group.alpha = Mathf.Clamp01((reticleRadius - fromReticle) / 60f) * (important ? 1f : Mathf.Clamp01((maxRange - distance) / 6f));
                bar.details.alpha = target ? 1f : 0f;
                bar.fill.anchorMax = new Vector2(life, 1f);
                bar.trail.anchorMax = new Vector2(bar.shown, 1f);
                bar.root.anchoredPosition = offset * HudController.ScreenHeight + Vector2.up * 22f;
                if (target) bar.root.SetAsLastSibling();
            }
        }

        private Bar NewBar(Enemy enemy)
        {
            Bar bar = new Bar { root = HudController.NewRect("Vida " + enemy.DisplayName, root) };
            bar.group = bar.root.gameObject.AddComponent<CanvasGroup>();

            RectTransform details = HudController.NewRect("Alvo", bar.root);
            bar.details = details.gameObject.AddComponent<CanvasGroup>();
            Vector2 iconPosition = new Vector2(-Width * 0.5f - 15f, 5f);
            HudController.NewImage("Borda", details, null, new Color(1f, 1f, 1f, 0.55f), Vector2.one * 24f).rectTransform.anchoredPosition = iconPosition;
            HudController.NewImage("Quadro", details, null, new Color(0.08f, 0.1f, 0.12f, 1f), Vector2.one * 22f).rectTransform.anchoredPosition = iconPosition;
            HudController.NewImage("Ícone", details, enemy.Icon, Color.white, Vector2.one * 18f).rectTransform.anchoredPosition = iconPosition;
            HudController.NewText(details, font, enemy.DisplayName, new Vector2(-Width * 0.5f, 11f), 14, TextAnchor.MiddleLeft, Color.white);

            HudController.NewImage("Fundo", bar.root, null, new Color(0.05f, 0.02f, 0.02f, 0.75f), new Vector2(Width + 2f, 11f)).rectTransform.anchoredPosition = new Vector2(0f, -2f);
            RectTransform slot = HudController.NewRect("Barra", bar.root);
            slot.sizeDelta = new Vector2(Width, 9f);
            slot.anchoredPosition = new Vector2(0f, -2f);
            bar.trail = NewFill(slot, lost);
            bar.fill = NewFill(slot, health);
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
