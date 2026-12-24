using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // O visor "liga" no começo da partida: pisca duas vezes, acende e os textos se decifram.
    public class HudBoot : MonoBehaviour
    {
        private const float Duration = 0.7f; // s

        private CanvasGroup group;
        private float time;

        public static void Play(RectTransform target, float delay)
        {
            HudBoot boot = target.gameObject.AddComponent<HudBoot>();
            boot.group = target.gameObject.AddComponent<CanvasGroup>();
            boot.group.alpha = 0f;
            boot.time = -delay;
            foreach (Text text in target.GetComponentsInChildren<Text>()) TextDecode.Play(text, delay + 0.25f);
        }

        private void Update()
        {
            if (GameSession.IsLoading) return; // espera a tela de carregamento sair
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Mathf.Clamp01(time / Duration);
            bool blink = t < 0.5f && Mathf.Repeat(t * 9f, 1f) > 0.45f; // as piscadas da primeira metade
            group.alpha = t <= 0f ? 0f : blink ? 0.15f : Mathf.Lerp(0.4f, 1f, t);
            if (t < 1f) return;
            Destroy(this);
            Destroy(group);
        }
    }
}
