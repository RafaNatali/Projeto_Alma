using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Vida em cima da cabeça dos inimigos. O alvo da mira ganha ícone, nome, distância e barra maior.
    // Dos outros, só quem acabou de apanhar mostra uma barra pequena, sem empilhar uma em cima da outra.
    [DefaultExecutionOrder(195)]
    public class EnemyHealthBars : MonoBehaviour
    {
        private class Bar
        {
            public Enemy enemy;
            public Image iconImage;
            public RectTransform root, back, slot, plate, fill, trail, icon;
            public CanvasGroup group;
            public Text nameText, distanceText;
            public float nameWidth;
            public float shown = 1f;
            public float wanted;
        }

        [SerializeField] private AimSystem aim;
        [SerializeField] private HudStyle style;
        [Tooltip("Distância máxima até o centro da mira (pixels em 1080p).")]
        [SerializeField] private float reticleRadius = 420f;
        [Tooltip("Tempo que a barra de um inimigo ferido fica na tela depois do último golpe (s).")]
        [SerializeField] private float afterDamage = 2.5f;
        [Tooltip("Barras de feridos ao mesmo tempo, sem contar a do alvo.")]
        [SerializeField] private int maxHurtBars = 6;
        [SerializeField] private LayerMask worldMask = 1;

        private static readonly Vector2 HurtSize = new Vector2(48f, 5f);
        private const float TargetBarHeight = 6f;
        private const float IconSize = 24f;

        private readonly Dictionary<Enemy, Bar> bars = new Dictionary<Enemy, Bar>(); // só de quem está mostrando
        private readonly Stack<Bar> spare = new Stack<Bar>();                          // guardadas para reaproveitar
        private readonly List<Bar> finished = new List<Bar>();
        private readonly List<Enemy> hurt = new List<Enemy>();
        private readonly List<Rect> placed = new List<Rect>();
        private RectTransform root;
        private Camera cam;

        private void Start()
        {
            cam = Camera.main;
            root = HudUI.NewRect("Vida dos inimigos", transform);
            root.SetSiblingIndex(1); // acima do brilho de dano e abaixo da mira
        }

        private void LateUpdate()
        {
            foreach (Bar bar in bars.Values) bar.wanted = 0f;
            placed.Clear();
            hurt.Clear();

            Enemy target = aim.AutoTarget != null ? aim.AutoTarget : aim.AssistTarget;
            foreach (Enemy enemy in Enemy.Active)
            {
                float life = enemy.HealthNormalized;
                if (bars.TryGetValue(enemy, out Bar bar)) bar.shown = life > bar.shown ? life : Mathf.MoveTowards(bar.shown, life, Time.deltaTime * 0.7f);
                if (enemy != target && life < 1f && Time.time - enemy.LastDamageTime < afterDamage) hurt.Add(enemy);
            }

            if (target != null) Place(target, true);
            // Quem apanhou por último tem prioridade no espaço.
            hurt.Sort((a, b) => b.LastDamageTime.CompareTo(a.LastDamageTime));
            int count = 0;
            for (int i = 0; i < hurt.Count && count < maxHurtBars; i++)
                if (Place(hurt[i], false)) count++;

            float step = Time.unscaledDeltaTime / 0.12f; // aparece e some suave, para não piscar
            foreach (Bar bar in bars.Values)
            {
                bar.group.alpha = Mathf.MoveTowards(bar.group.alpha, bar.wanted, step);
                if (bar.group.alpha <= 0f) finished.Add(bar);
            }
            foreach (Bar bar in finished)
            {
                bars.Remove(bar.enemy);
                bar.root.gameObject.SetActive(false);
                spare.Push(bar);
            }
            finished.Clear();
        }

        private bool Place(Enemy enemy, bool isTarget)
        {
            Vector2 position = aim.ScreenOffset(enemy.HeadPoint) * HudUI.ScreenHeight + Vector2.up * (isTarget ? 42f : 16f);
            if (!isTarget && position.magnitude > reticleRadius) return false;
            Vector2 size = HurtSize;
            if (isTarget)
            {
                ShowDetails(BarOf(enemy), enemy);
                size = bars[enemy].plate.sizeDelta;
            }

            Rect area = new Rect(position - size * 0.5f, size);
            foreach (Rect other in placed)
                if (other.Overlaps(area)) return false;
            if (Physics.Linecast(cam.transform.position, enemy.HeadPoint, worldMask, QueryTriggerInteraction.Ignore)) return false;
            placed.Add(area);
            Bar bar = BarOf(enemy);

            bar.wanted = 1f;
            if (bar.plate.gameObject.activeSelf != isTarget) bar.plate.gameObject.SetActive(isTarget);
            if (!isTarget) SetBar(bar, Vector2.zero, HurtSize);
            bar.fill.anchorMax = new Vector2(enemy.HealthNormalized, 1f);
            bar.trail.anchorMax = new Vector2(bar.shown, 1f);
            bar.root.anchoredPosition = position;
            if (isTarget) bar.root.SetAsLastSibling();
            return true;
        }

        // Placa do alvo: ícone à esquerda, nome e distância em cima, barra embaixo.
        private void ShowDetails(Bar bar, Enemy enemy)
        {
            string distance = Mathf.RoundToInt(Vector3.Distance(Player.Instance.transform.position, enemy.Center)) + " m";
            if (bar.distanceText.text != distance) bar.distanceText.text = distance;
            if (bar.nameWidth <= 0f) bar.nameWidth = bar.nameText.preferredWidth;

            float content = Mathf.Ceil(bar.nameWidth) + 58f; // espaço para "100 m"
            Vector2 size = new Vector2(content + IconSize + 18f, 36f);
            if (bar.plate.sizeDelta != size) bar.plate.sizeDelta = size;
            float left = -size.x * 0.5f + IconSize + 12f;
            bar.icon.anchoredPosition = new Vector2(-size.x * 0.5f + IconSize * 0.5f + 6f, 0f);
            bar.nameText.rectTransform.anchoredPosition = new Vector2(left, 5f);
            bar.distanceText.rectTransform.anchoredPosition = new Vector2(left + content, 5f);
            SetBar(bar, new Vector2(left + content * 0.5f, -11f), new Vector2(content, TargetBarHeight));
        }

        private static void SetBar(Bar bar, Vector2 position, Vector2 size)
        {
            bar.slot.anchoredPosition = bar.back.anchoredPosition = position;
            bar.slot.sizeDelta = size;
            bar.back.sizeDelta = size + Vector2.one * 2f;
        }

        private Bar BarOf(Enemy enemy)
        {
            if (bars.TryGetValue(enemy, out Bar bar)) return bar;
            bar = spare.Count > 0 ? spare.Pop() : NewBar();
            bars[enemy] = bar;
            bar.enemy = enemy;
            bar.shown = Time.time - enemy.LastDamageTime < 0.1f ? enemy.HealthBeforeHit : enemy.HealthNormalized;
            bar.iconImage.sprite = enemy.Icon;
            bar.iconImage.enabled = enemy.Icon != null;
            bar.nameText.text = enemy.DisplayName;
            bar.nameWidth = 0f;
            bar.root.gameObject.SetActive(true);
            return bar;
        }

        private Bar NewBar()
        {
            Bar bar = new Bar { root = HudUI.NewRect("Vida", root) };
            bar.group = bar.root.gameObject.AddComponent<CanvasGroup>();
            bar.group.alpha = 0f;

            bar.plate = HudUI.NewImage("Placa", bar.root, null, style.Plate, Vector2.zero).rectTransform;
            bar.iconImage = HudUI.NewImage("Ícone", bar.plate, null, style.Neutral, Vector2.one * IconSize);
            bar.icon = bar.iconImage.rectTransform;
            bar.nameText = HudUI.NewText(bar.plate, style.Regular, "", Vector2.zero, style.SmallText, TextAnchor.MiddleLeft, style.Neutral);
            bar.distanceText = HudUI.NewText(bar.plate, style.Regular, "", Vector2.zero, style.SmallText, TextAnchor.MiddleRight, style.Neutral);

            bar.back = HudUI.NewImage("Fundo", bar.root, null, HudStyle.Fade(style.Plate, 0.8f), Vector2.zero).rectTransform;
            bar.slot = HudUI.NewRect("Barra", bar.root);
            bar.trail = HudUI.NewFill(bar.slot, style.Neutral).rectTransform; // pedaço que acabou de ser perdido
            bar.fill = HudUI.NewFill(bar.slot, style.EnemyHealth).rectTransform;
            return bar;
        }
    }
}
