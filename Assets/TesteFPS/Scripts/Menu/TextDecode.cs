using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Texto que "decifra": as letras trocam rápido e vão parando da esquerda para a direita.
    public class TextDecode : MonoBehaviour
    {
        private const float Duration = 0.38f; // s
        private const float StepTime = 0.035f; // tempo entre uma troca e outra
        private const string Letters = "AEHKMNRSTVXZ0123456789/#";
        private const string Digits = "0123456789";

        private Text text;
        private string final, shown;
        private float time, nextStep;

        public static void Play(Text target, float delay = 0f)
        {
            if (target.text.Length < 2 || target.text.Contains("<")) return; // texto com cor no meio não pode ser embaralhado
            TextDecode decode = target.GetComponent<TextDecode>();
            if (decode == null) decode = target.gameObject.AddComponent<TextDecode>();
            else if (decode.enabled && decode.text != null && decode.text.text == decode.shown) decode.text.text = decode.final;
            decode.text = target;
            decode.final = decode.shown = target.text;
            decode.time = -delay;
            decode.nextStep = 0f;
            decode.enabled = true;
        }

        private void OnDisable()
        {
            if (text != null && text.text == shown) text.text = final;
        }

        private void Update()
        {
            if (text.text != shown) // alguém escreveu outra coisa no meio: vale o texto novo
            {
                shown = null;
                enabled = false;
                return;
            }
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (time < nextStep) return;
            nextStep = time + StepTime;
            int solved = Mathf.FloorToInt(final.Length * time / Duration);
            if (solved >= final.Length)
            {
                enabled = false; // o OnDisable põe o texto certo
                return;
            }
            char[] letters = final.ToCharArray();
            for (int i = solved; i < letters.Length; i++)
            {
                if (!char.IsLetterOrDigit(letters[i])) continue;
                string source = char.IsDigit(letters[i]) ? Digits : Letters;
                letters[i] = source[Random.Range(0, source.Length)];
            }
            shown = new string(letters);
            text.text = shown;
        }
    }
}
