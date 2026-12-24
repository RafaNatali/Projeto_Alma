using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TesteFPS
{
    // Abertura do jogo: logo sobre fundo escuro e "aperte qualquer botão". Só aparece uma vez, quando o jogo abre.
    public class TitleScreen : MonoBehaviour
    {
        private const float FadeTime = 0.35f;

        public static bool Seen { get; set; }

        private CanvasGroup group;
        private RectTransform background;
        private Text prompt;
        private Action whenDone;
        private float time;
        private float closing = -1f; // segundos desde que a pessoa apertou; -1 = ainda esperando

        public static TitleScreen Create(RectTransform canvas, Sprite logo, Texture2D backgroundPicture, Action whenDone)
        {
            MenuKit kit = MenuKit.Instance;
            RectTransform root = HudUI.NewRect("Abertura", canvas);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            TitleScreen screen = root.gameObject.AddComponent<TitleScreen>();
            screen.group = root.gameObject.AddComponent<CanvasGroup>();
            screen.whenDone = whenDone;

            // Sombra pintada entre o logo e a colônia, que continua aparecendo atrás.
            RawImage picture = HudUI.NewRect("Fundo", root).gameObject.AddComponent<RawImage>();
            picture.texture = backgroundPicture;
            picture.color = new Color(1f, 1f, 1f, 0.55f);
            screen.background = picture.rectTransform;
            screen.background.anchorMin = Vector2.zero;
            screen.background.anchorMax = Vector2.one;
            screen.background.sizeDelta = Vector2.zero;

            HudUI.NewImage("Logo", root, logo, Color.white, new Vector2(1010f, 640f), new Vector2(0f, 90f)).preserveAspect = true;
            screen.prompt = kit.NewText(root, "APERTE QUALQUER BOTÃO", new Vector2(0f, -350f), 30, TextAnchor.MiddleCenter);
            return screen;
        }

        private void Update()
        {
            time += Time.unscaledDeltaTime;
            background.localScale = Vector3.one * (1.08f + 0.04f * Mathf.Sin(time * 0.25f)); // o fundo respira devagar
            prompt.color = HudStyle.Fade(prompt.color, 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(time * 1.8f)));

            if (closing < 0f)
            {
                group.alpha = Mathf.Clamp01(time / FadeTime);
                if (time < FadeTime || !AnyButtonPressed()) return;
                closing = 0f;
                Seen = true;
                MenuKit.Instance.PlayConfirm();
                return;
            }
            closing += Time.unscaledDeltaTime;
            group.alpha = 1f - closing / FadeTime;
            if (closing < FadeTime) return;
            whenDone();
            Destroy(gameObject);
        }

        private static bool AnyButtonPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            Gamepad pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }
    }
}
