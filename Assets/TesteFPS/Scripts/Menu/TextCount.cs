using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Número que corre do zero até o valor certo, com um salto no fim. Conta o primeiro número do texto e mantém o resto.
    public class TextCount : MonoBehaviour
    {
        private const float Duration = 0.55f; // s

        private Text text;
        private string final, before, after;
        private int amount;
        private float time;

        public static void Play(Text target, float delay = 0f)
        {
            string content = target.text;
            int start = 0;
            while (start < content.Length && !char.IsDigit(content[start])) start++;
            int end = start;
            while (end < content.Length && (char.IsDigit(content[end]) || content[end] == '.')) end++;
            // Horas ("7:06") e números de um algarismo não contam.
            if (end - start < 2 || (end < content.Length && content[end] == ':')) return;
            if (!int.TryParse(content.Substring(start, end - start).Replace(".", ""), out int value)) return;

            TextCount count = target.gameObject.AddComponent<TextCount>();
            count.text = target;
            count.final = content;
            count.before = content.Substring(0, start);
            count.after = content.Substring(end);
            count.amount = value;
            count.time = -delay;
            count.Update();
        }

        private void Update()
        {
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Mathf.Clamp01(time / Duration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            text.text = t >= 1f ? final : before + Mathf.RoundToInt(amount * eased).ToString("N0", RunResultPanel.Culture) + after;
            // Depois de chegar, o número pula e volta ao tamanho.
            float hop = Mathf.Clamp01((time - Duration) / 0.18f);
            transform.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(hop * Mathf.PI));
            if (hop >= 1f) enabled = false;
        }

        private void OnDisable()
        {
            text.text = final;
            transform.localScale = Vector3.one;
        }
    }
}
