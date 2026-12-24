using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Texto com placa escura atrás. A placa acompanha o tamanho do texto e some junto com ele.
    public class HudLabel
    {
        public readonly RectTransform rect;
        private readonly Text text;
        private readonly Image plate, line;
        private readonly HudStyle style;

        public HudLabel(string label, Transform parent, HudStyle style, Vector2 position, int size, bool bold)
        {
            this.style = style;
            plate = HudUI.NewPlate(label, parent, style, new Vector2(100f, size + 20f), position);
            line = HudUI.AddLine(plate.transform, style.Neutral);
            rect = plate.rectTransform;
            text = HudUI.NewText(rect, bold ? style.Bold : style.Regular, "", Vector2.zero, size, TextAnchor.MiddleCenter, style.Neutral);
        }

        public void Set(string content, Color color, float alpha = 1f, bool alarm = false)
        {
            bool visible = content.Length > 0 && alpha > 0.01f;
            if (rect.gameObject.activeSelf != visible) rect.gameObject.SetActive(visible);
            if (!visible) return;
            if (text.text != content)
            {
                text.text = content;
                rect.sizeDelta = new Vector2(text.preferredWidth + 40f, rect.sizeDelta.y);
            }
            text.color = HudStyle.Fade(color, color.a * alpha);
            Color back = alarm ? style.AlarmPlate : style.Plate;
            plate.color = HudStyle.Fade(back, back.a * alpha);
            line.enabled = alarm; // só o alarme tem contorno
            line.color = HudStyle.Fade(style.Neutral, alpha);
        }
    }
}
