using UnityEngine;

namespace TesteFPS
{
    // Clarão curto por cima de uma placa ou da tela inteira. Some sozinho e funciona com o jogo pausado.
    public class UIFlash : MonoBehaviour
    {
        private CutPlate plate;
        private Color color;
        private float time, duration;

        // delay: espera antes de acender (s).
        public static void Play(Transform target, Color color, float strength = 0.7f, float duration = 0.35f, float delay = 0f)
        {
            RectTransform rect = HudUI.NewRect("Marca da seleção", target); // com este nome, o destaque dos botões não mexe na cor dele
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            UIFlash flash = rect.gameObject.AddComponent<UIFlash>();
            flash.plate = rect.gameObject.AddComponent<CutPlate>();
            flash.plate.raycastTarget = false;
            flash.color = HudStyle.Fade(color, strength);
            flash.duration = duration;
            flash.time = -delay;
            flash.Update();
        }

        private void Update()
        {
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float left = 1f - Mathf.Clamp01(time / duration);
            plate.color = HudStyle.Fade(color, time < 0f ? 0f : color.a * left * left);
            if (left <= 0f) Destroy(gameObject);
        }
    }
}
