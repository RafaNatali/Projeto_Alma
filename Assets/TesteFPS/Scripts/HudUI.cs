using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Peças usadas por toda a interface: cada método cria um elemento já configurado.
    public static class HudUI
    {
        public const float ScreenHeight = 1080f; // resolução de referência do Canvas
        private static readonly Color Shade = new Color(0f, 0.02f, 0.04f, 0.9f);

        public static RectTransform NewRect(string label, Transform parent, Vector2 position = default)
        {
            RectTransform rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            return rect;
        }

        public static Image NewImage(string label, Transform parent, Sprite sprite, Color color, Vector2 size, Vector2 position = default)
        {
            Image image = NewRect(label, parent, position).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        // Barra que enche da esquerda para a direita. Devolve a imagem do valor; quem usa muda o anchorMax.x.
        public static Image NewBar(string label, Transform parent, Color track, Color color, Vector2 size, Vector2 position)
        {
            Image back = NewImage(label, parent, null, track, size, position);
            return NewFill(back.transform, color);
        }

        public static Image NewFill(Transform parent, Color color)
        {
            Image fill = NewImage("Valor", parent, null, color, Vector2.zero);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            return fill;
        }

        // Divide uma barra em partes iguais. Na energia, cada parte vale um dash.
        public static void Divide(Transform bar, float width, float height, int parts, Color color)
        {
            for (int i = 1; i < parts; i++)
                NewImage("Divisão", bar, null, color, new Vector2(3f, height), new Vector2(width * (i / (float)parts - 0.5f), 0f));
        }

        public static UIArc NewArc(string label, Transform parent, Color color, float radius, float thickness, float start, float sweep, float edge = 0f)
        {
            UIArc arc = NewRect(label, parent).gameObject.AddComponent<UIArc>();
            arc.color = color;
            arc.radius = radius;
            arc.thickness = thickness;
            arc.startAngle = start;
            arc.sweep = sweep;
            arc.edge = edge;
            arc.raycastTarget = false;
            return arc;
        }

        public static Text NewText(Transform parent, Font font, string content, Vector2 position, int size, TextAnchor anchor, Color color)
        {
            Text text = NewRect("Texto " + content, parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = content;
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.sizeDelta = new Vector2(400f, 40f);
            if (anchor == TextAnchor.MiddleLeft) text.rectTransform.pivot = new Vector2(0f, 0.5f);
            if (anchor == TextAnchor.MiddleRight) text.rectTransform.pivot = new Vector2(1f, 0.5f);
            text.rectTransform.anchoredPosition = position;
            return text;
        }

        // Contorno escuro para o que fica solto na tela, sem placa atrás.
        public static void AddEdge(Graphic graphic, float width = 1f)
        {
            Outline outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = Shade;
            outline.effectDistance = new Vector2(width, -width);
        }
    }
}
