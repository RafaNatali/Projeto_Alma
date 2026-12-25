using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Quadros por segundo no canto da tela, na partida e nos menus. Liga em Configurações > Gráficos.
    public class FpsMeter : MonoBehaviour
    {
        private const float Interval = 0.5f; // de quanto em quanto tempo o número muda (s)

        private HudLabel label;
        private float time;
        private int frames;
        private bool visible;

        public static void Create(MenuKit kit)
        {
            RectTransform canvas = kit.NewCanvas("Medidor de FPS", 210); // acima dos menus
            canvas.GetComponent<GraphicRaycaster>().enabled = false; // não rouba cliques
            FpsMeter meter = canvas.gameObject.AddComponent<FpsMeter>();
            meter.label = new HudLabel("FPS", canvas, kit.Style, new Vector2(866f, 383f), 22, true);
            meter.label.Set("", Color.white);
        }

        private void Update()
        {
            if (!GameSettings.Current.showFps)
            {
                if (visible) label.Set("", Color.white);
                visible = false;
                time = frames = 0;
                return;
            }
            // Tempo real: o número continua certo no pause e nas cartas.
            time += Time.unscaledDeltaTime;
            frames++;
            if (time < Interval) return;
            label.Set(Mathf.RoundToInt(frames / time) + " FPS", MenuKit.Instance.Style.Neutral);
            visible = true;
            time = frames = 0;
        }
    }
}
