using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Rodapé com os botões de cada tela. Troca sozinho entre teclado e controle.
    public class MenuHints : MonoBehaviour
    {
        private HudLabel label;
        private string keyboard = "", gamepad = "";
        private bool usingPad;

        // Cada dica: "tecla|botão do controle|o que faz".
        public static MenuHints Create(Transform parent, Vector2 position, params string[] hints)
        {
            RectTransform holder = HudUI.NewRect("Dicas de botões", parent, position);
            MenuHints result = holder.gameObject.AddComponent<MenuHints>();
            result.label = new HudLabel("Placa", holder, MenuKit.Instance.Style, Vector2.zero, 20, false);
            result.Set(hints);
            return result;
        }

        public void Set(params string[] hints)
        {
            keyboard = gamepad = "";
            foreach (string hint in hints)
            {
                string[] parts = hint.Split('|');
                if (parts[0] != "") keyboard += (keyboard == "" ? "" : "      ") + "<b><color=#FFFFFF>" + parts[0] + "</color></b>  " + parts[2];
                if (parts[1] != "") gamepad += (gamepad == "" ? "" : "      ") + "<b><color=#FFFFFF>" + parts[1] + "</color></b>  " + parts[2];
            }
            usingPad = CameraFeel.UsingGamepad();
            Show();
        }

        private void Update()
        {
            if (usingPad == CameraFeel.UsingGamepad()) return;
            usingPad = !usingPad;
            Show();
        }

        private void Show() => label.Set(usingPad ? gamepad : keyboard, MenuKit.Instance.Style.Label);
    }
}
