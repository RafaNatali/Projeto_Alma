using UnityEngine;

namespace TesteFPS
{
    // Entrada curta de uma tela ou carta: aparece, sobe alguns pixels e os títulos se decifram. Funciona com o jogo pausado.
    public class MenuFade : MonoBehaviour
    {
        private const float Duration = 0.16f; // s

        private CanvasGroup group;
        private RectTransform rect;
        private Vector2 place;
        private float time, rise;

        // delay: espera antes de aparecer, para as peças entrarem uma depois da outra (s).
        public static void Play(RectTransform target, float delay = 0f, float rise = 18f)
        {
            MenuFade fade = target.GetComponent<MenuFade>();
            if (fade == null)
            {
                fade = target.gameObject.AddComponent<MenuFade>();
                fade.group = target.GetComponent<CanvasGroup>();
                if (fade.group == null) fade.group = target.gameObject.AddComponent<CanvasGroup>();
                fade.rect = target;
            }
            else if (fade.enabled) target.anchoredPosition = fade.place; // ainda estava entrando: volta ao lugar certo
            fade.place = target.anchoredPosition;
            fade.rise = rise;
            fade.time = -delay;
            fade.enabled = true;
            fade.Apply();
            HudStyle style = MenuKit.Instance.Style;
            foreach (UnityEngine.UI.Text text in target.GetComponentsInChildren<UnityEngine.UI.Text>())
                if (text.GetComponent<TextCount>() == null && ((text.font == style.Bold && text.fontSize >= 28) || text.font == style.Mono)) TextDecode.Play(text, delay);
        }

        private void OnDisable()
        {
            if (rect == null || time >= Duration) return;
            time = Duration;
            Apply();
        }

        private void Update()
        {
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // um quadro lento não pula a animação
            Apply();
            if (time >= Duration) enabled = false;
        }

        private void Apply()
        {
            float t = Mathf.SmoothStep(0f, 1f, time / Duration);
            group.alpha = t;
            rect.anchoredPosition = place + Vector2.down * (rise * (1f - t));
        }
    }
}
