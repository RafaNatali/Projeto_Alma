using System;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Créditos dos assets de fora. As licenças CC BY exigem que eles apareçam no jogo.
    // O texto fica em UI/Textos/Creditos.txt.
    public class CreditsPanel : MonoBehaviour
    {
        private Action onClose;
        private Button back;

        public bool IsOpen => gameObject.activeSelf;

        public static CreditsPanel Create(Transform canvas, string content)
        {
            MenuKit kit = MenuKit.Instance;
            CreditsPanel panel = HudUI.NewRect("Créditos", canvas, Vector2.zero).gameObject.AddComponent<CreditsPanel>();
            RectTransform area = panel.GetComponent<RectTransform>();
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.sizeDelta = Vector2.zero;
            kit.NewShade(area, 0.55f);
            HudUI.NewPlate("Placa", area, kit.Style, new Vector2(1600f, 830f), new Vector2(0f, -10f));
            kit.NewText(area, "CRÉDITOS", new Vector2(0f, 450f), 54, TextAnchor.MiddleCenter, true);
            Text text = kit.NewText(area, content, new Vector2(0f, 390f), 22, TextAnchor.UpperLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.lineSpacing = 1.25f;
            text.rectTransform.pivot = new Vector2(0.5f, 1f);
            text.rectTransform.sizeDelta = new Vector2(1500f, 780f);
            panel.back = kit.NewButton(area, "VOLTAR", new Vector2(0f, -460f), new Vector2(360f, 64f), panel.Close);
            MenuHints.Create(area, new Vector2(560f, -460f), "ESC|B|Voltar");
            panel.gameObject.SetActive(false);
            return panel;
        }

        public void Open(Action whenClosed)
        {
            onClose = whenClosed;
            gameObject.SetActive(true);
            MenuFade.Play((RectTransform)transform);
            MenuKit.Select(back);
        }

        private void Update()
        {
            if (MenuKit.CancelPressed) Close();
        }

        private void Close()
        {
            MenuKit.Instance.PlayBack();
            gameObject.SetActive(false);
            onClose();
        }
    }
}
