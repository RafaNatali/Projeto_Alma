using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Resposta de acerto no estilo de Destiny: marcador em X, números de dano e caveira no abate.
    // Branco = dano normal, âmbar = cabeça. Míssil é branco e maior: o tamanho já mostra a diferença.
    [DefaultExecutionOrder(205)]
    public class HitFeedback : MonoBehaviour
    {
        private class Number
        {
            public Text text;
            public Enemy enemy;
            public Vector3 world;
            public Vector2 drift;
            public float age = 9f;
        }

        private class Marker
        {
            public RectTransform root;
            public Image[] ticks;
            public Vector3 world;
            public bool centered, kill;
            public Color color;
            public float age = 9f;
        }

        [SerializeField] private AimSystem aim;
        [SerializeField] private HudStyle style;
        [SerializeField] private Sprite skull;
        [Tooltip("Tamanho do número normal (pixels em 1080p).")]
        [SerializeField] private int bodySize = 22;
        [Tooltip("Tamanho do número na cabeça e do míssil (pixels em 1080p).")]
        [SerializeField] private int strongSize = 26;
        [Tooltip("Quanto tempo o número fica na tela (s).")]
        [SerializeField] private float numberTime = 0.6f;
        [Tooltip("Números ao mesmo tempo na tela. Passou disso, o mais velho some.")]
        [SerializeField] private int maxNumbers = 12;
        [Tooltip("Números ao mesmo tempo no mesmo inimigo.")]
        [SerializeField] private int maxPerEnemy = 3;
        [Tooltip("Quanto tempo a caveira fica na tela (s).")]
        [SerializeField] private float skullTime = 0.9f;

        private readonly List<Number> numbers = new List<Number>();
        private readonly Marker[] markers = new Marker[8];
        private int nextMarker, side = 1;
        private Image skullImage;
        private Text skullCount;
        private float skullAge = 9f;
        private int streak;

        private void Start()
        {
            RectTransform root = HudUI.NewRect("Resposta de acerto", transform);
            for (int i = 0; i < markers.Length; i++) markers[i] = NewMarker(root);
            for (int i = 0; i < maxNumbers; i++)
            {
                Number number = new Number { text = HudUI.NewText(root, style.Bold, "", Vector2.zero, bodySize, TextAnchor.MiddleCenter, style.Neutral) };
                HudUI.AddEdge(number.text, 1.5f);
                numbers.Add(number);
            }
            skullImage = HudUI.NewImage("Caveira", root, skull, style.Neutral, Vector2.one * 30f);
            HudUI.AddEdge(skullImage);
            skullCount = HudUI.NewText(skullImage.transform, style.Bold, "", new Vector2(20f, 0f), style.NumberText, TextAnchor.MiddleLeft, style.Neutral);
            HudUI.AddEdge(skullCount, 1.5f);
        }

        private void OnEnable() => Enemy.OnAnyDamaged += Enemy_Damaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= Enemy_Damaged;

        private void Enemy_Damaged(EnemyHit hit)
        {
            bool strong = hit.critical || hit.fromMissile;
            Color color = hit.critical ? style.Attention : style.Neutral;

            Number number = NextNumber(hit.enemy);
            side = -side; // alterna os lados para uma rajada não empilhar. Quase sem subir: em cima fica a placa com o nome
            number.enemy = hit.enemy;
            number.world = hit.point;
            number.drift = new Vector2(side * Random.Range(55f, 95f), Random.Range(-25f, 10f));
            number.age = 0f;
            number.text.fontSize = Mathf.RoundToInt((strong ? strongSize : bodySize) * GameSettings.Current.numberSize);
            number.text.text = Mathf.RoundToInt(hit.amount).ToString();
            number.text.color = color;

            if (hit.automatic && !hit.died) return; // o X confirma só o que o jogador mirou
            Marker marker = markers[nextMarker];
            nextMarker = (nextMarker + 1) % markers.Length;
            // Mirando, o X fica na retícula. Na mira automática e no míssil, em cima de quem apanhou.
            marker.centered = aim.IsAiming && hit.source == DamageSource.Rifle;
            marker.world = hit.enemy.Center;
            marker.kill = hit.died;
            marker.color = color;
            marker.age = 0f;

            if (!hit.died) return;
            streak = skullAge < skullTime ? streak + 1 : 1;
            skullAge = 0f;
        }

        // Aproveita o número mais velho: o do próprio inimigo se ele já tem demais, senão o mais velho de todos.
        private Number NextNumber(Enemy enemy)
        {
            Number oldest = numbers[0], oldestHere = null;
            int here = 0;
            foreach (Number number in numbers)
            {
                if (number.age > oldest.age) oldest = number;
                if (number.age >= numberTime || number.enemy != enemy) continue;
                here++;
                if (oldestHere == null || number.age > oldestHere.age) oldestHere = number;
            }
            return here >= maxPerEnemy ? oldestHere : oldest;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (Number number in numbers) UpdateNumber(number, dt);
            foreach (Marker marker in markers) UpdateMarker(marker, dt);

            // Caveira na diagonal de cima do círculo: perto da mira, mas sem tampar o alvo nem o mecha.
            skullAge += dt;
            float left = 1f - Mathf.Clamp01(skullAge / skullTime);
            float pop = 1f + 0.6f * Mathf.Pow(1f - Mathf.Clamp01(skullAge / 0.14f), 2f);
            skullImage.enabled = left > 0f;
            skullImage.color = HudStyle.Fade(style.Neutral, Mathf.Clamp01(left * 3f));
            skullImage.rectTransform.localScale = Vector3.one * pop;
            skullImage.rectTransform.anchoredPosition = Vector2.one * ((Mathf.Max(aim.RadiusFraction * HudUI.ScreenHeight, 100f) + 28f) * 0.707f);
            skullCount.text = left > 0f && streak > 1 ? "x" + streak : "";
            skullCount.color = skullImage.color;
        }

        private void UpdateNumber(Number number, float dt)
        {
            number.age += dt;
            float t = number.age / numberTime;
            number.text.enabled = t < 1f;
            if (t >= 1f) return;
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            number.text.rectTransform.anchoredPosition = aim.ScreenOffset(number.world) * HudUI.ScreenHeight + number.drift * ease;
            number.text.rectTransform.localScale = Vector3.one * (1f + 0.4f * Mathf.Pow(1f - Mathf.Clamp01(number.age / 0.1f), 2f));
            number.text.color = HudStyle.Fade(number.text.color, Mathf.Clamp01((1f - t) * 3f));
        }

        private void UpdateMarker(Marker marker, float dt)
        {
            marker.age += dt;
            float t = marker.age / (marker.kill ? 0.35f : 0.16f);
            marker.root.gameObject.SetActive(t < 1f);
            if (t >= 1f) return;
            marker.root.anchoredPosition = marker.centered ? Vector2.zero : aim.ScreenOffset(marker.world) * HudUI.ScreenHeight;
            // Abre no acerto e fecha. No abate abre mais e fica mais tempo.
            float gap = Mathf.Lerp(marker.kill ? 32f : 21f, marker.kill ? 20f : 14f, Mathf.Sqrt(t));
            Color color = HudStyle.Fade(marker.color, Mathf.Clamp01((1f - t) * 2.5f));
            for (int i = 0; i < 4; i++)
            {
                float angle = (45f + i * 90f) * Mathf.Deg2Rad;
                marker.ticks[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * gap;
                marker.ticks[i].color = color;
            }
        }

        private static Marker NewMarker(Transform parent)
        {
            Marker marker = new Marker { root = HudUI.NewRect("Acerto", parent), ticks = new Image[4] };
            for (int i = 0; i < 4; i++)
            {
                marker.ticks[i] = HudUI.NewImage("Traço", marker.root, null, Color.white, new Vector2(12f, 3f));
                marker.ticks[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f + i * 90f);
                HudUI.AddEdge(marker.ticks[i]);
            }
            return marker;
        }
    }
}
