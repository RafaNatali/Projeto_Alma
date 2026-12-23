using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Resposta de acerto no estilo de Destiny: marcador em X, números de dano e caveira no abate.
    // Branco = corpo, amarelo = cabeça, laranja = míssil.
    [DefaultExecutionOrder(205)]
    public class HitFeedback : MonoBehaviour
    {
        private class Number
        {
            public Text text;
            public Vector3 world;
            public Vector2 drift;
            public float age = 9f;
            public float size;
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
        [SerializeField] private Font font;
        [SerializeField] private Sprite skull;
        [SerializeField] private Color body = Color.white;
        [SerializeField] private Color critical = new Color(1f, 0.83f, 0.2f);
        [SerializeField] private Color missile = new Color(1f, 0.6f, 0.25f);
        [SerializeField] private Color kill = new Color(1f, 0.3f, 0.2f);
        [Tooltip("Quanto tempo o número fica na tela (s).")]
        [SerializeField] private float numberTime = 0.75f;
        [Tooltip("Quanto tempo a caveira fica na tela (s).")]
        [SerializeField] private float skullTime = 0.9f;

        private readonly List<Number> numbers = new List<Number>();
        private readonly Marker[] markers = new Marker[8];
        private int nextNumber, nextMarker, side = 1;
        private Image skullImage;
        private Text skullCount;
        private float skullAge = 9f;
        private int streak;

        private void Start()
        {
            RectTransform root = HudController.NewRect("Resposta de acerto", transform);
            for (int i = 0; i < markers.Length; i++) markers[i] = NewMarker(root);
            for (int i = 0; i < 28; i++) numbers.Add(new Number { text = HudController.NewText(root, font, "", Vector2.zero, 30, TextAnchor.MiddleCenter, body) });
            skullImage = HudController.NewImage("Caveira", root, skull, kill, Vector2.one * 58f);
            skullCount = HudController.NewText(skullImage.transform, font, "", new Vector2(34f, -4f), 24, TextAnchor.MiddleLeft, kill);
        }

        private void OnEnable() => Enemy.OnAnyDamaged += Enemy_Damaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= Enemy_Damaged;

        private void Enemy_Damaged(EnemyHit hit)
        {
            Color color = hit.critical ? critical : hit.fromMissile ? missile : body;

            Number number = numbers[nextNumber];
            nextNumber = (nextNumber + 1) % numbers.Count;
            side = -side; // alterna os lados para uma rajada não empilhar
            number.world = hit.point;
            number.drift = new Vector2(side * Random.Range(45f, 95f), Random.Range(35f, 80f));
            number.age = 0f;
            number.size = hit.critical || hit.fromMissile ? 1.3f : 1f;
            number.text.text = Mathf.RoundToInt(hit.amount).ToString();
            number.text.color = color;

            Marker marker = markers[nextMarker];
            nextMarker = (nextMarker + 1) % markers.Length;
            // Mirando, o X fica na retícula. Na mira automática e no míssil, em cima de quem apanhou.
            marker.centered = aim.IsAiming && !hit.fromMissile;
            marker.world = hit.enemy.Center;
            marker.kill = hit.died;
            marker.color = hit.died ? kill : color;
            marker.age = 0f;

            if (!hit.died) return;
            streak = skullAge < skullTime ? streak + 1 : 1;
            skullAge = 0f;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (Number number in numbers) UpdateNumber(number, dt);
            foreach (Marker marker in markers) UpdateMarker(marker, dt);

            // Caveira logo abaixo da mira: não precisa procurar para saber que matou.
            skullAge += dt;
            float left = 1f - Mathf.Clamp01(skullAge / skullTime);
            float pop = 1f + 0.9f * Mathf.Pow(1f - Mathf.Clamp01(skullAge / 0.14f), 2f);
            skullImage.enabled = left > 0f;
            skullImage.color = new Color(kill.r, kill.g, kill.b, Mathf.Clamp01(left * 3f));
            skullImage.rectTransform.localScale = Vector3.one * pop;
            skullImage.rectTransform.anchoredPosition = new Vector2(0f, -112f);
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
            number.text.rectTransform.anchoredPosition = aim.ScreenOffset(number.world) * HudController.ScreenHeight + number.drift * ease;
            number.text.rectTransform.localScale = Vector3.one * (number.size * (1f + 0.6f * Mathf.Pow(1f - Mathf.Clamp01(number.age / 0.1f), 2f)));
            Color color = number.text.color;
            color.a = Mathf.Clamp01((1f - t) * 3f);
            number.text.color = color;
        }

        private void UpdateMarker(Marker marker, float dt)
        {
            marker.age += dt;
            float t = marker.age / (marker.kill ? 0.4f : 0.16f);
            marker.root.gameObject.SetActive(t < 1f);
            if (t >= 1f) return;
            marker.root.anchoredPosition = marker.centered ? Vector2.zero : aim.ScreenOffset(marker.world) * HudController.ScreenHeight;
            // Abre no acerto e fecha. No abate abre mais e fica mais tempo.
            float gap = Mathf.Lerp(marker.kill ? 40f : 28f, marker.kill ? 24f : 19f, Mathf.Sqrt(t));
            Color color = marker.color;
            color.a = Mathf.Clamp01((1f - t) * 2.5f);
            for (int i = 0; i < 4; i++)
            {
                float angle = (45f + i * 90f) * Mathf.Deg2Rad;
                marker.ticks[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * gap;
                marker.ticks[i].color = color;
            }
        }

        private static Marker NewMarker(Transform parent)
        {
            Marker marker = new Marker { root = HudController.NewRect("Acerto", parent), ticks = new Image[4] };
            for (int i = 0; i < 4; i++)
            {
                marker.ticks[i] = HudController.NewImage("Traço", marker.root, null, Color.white, new Vector2(18f, 4f));
                marker.ticks[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f + i * 90f);
            }
            return marker;
        }
    }
}
