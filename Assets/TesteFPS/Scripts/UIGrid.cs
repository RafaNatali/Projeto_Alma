using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Grade fina do fundo dos menus, com quatro linhas mais fortes que cruzam a tela perto das bordas e uma varredura que desce devagar.
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIGrid : MaskableGraphic
    {
        private const float Cell = 120f;      // px
        private const float Margin = 26f;     // distância das linhas fortes até a borda
        private const float FaintAlpha = 0.12f;
        private const float SweepTime = 7f;   // s para a varredura cruzar a tela

        private Image sweep;

        public static UIGrid Create(Transform parent, Color color)
        {
            UIGrid grid = HudUI.NewRect("Grade", parent).gameObject.AddComponent<UIGrid>();
            grid.color = color;
            grid.raycastTarget = false;
            grid.rectTransform.anchorMin = Vector2.zero;
            grid.rectTransform.anchorMax = Vector2.one;
            grid.rectTransform.sizeDelta = Vector2.zero;
            grid.sweep = HudUI.NewImage("Varredura", grid.transform, null, HudStyle.Fade(color, color.a * 0.5f), new Vector2(0f, 3f));
            grid.sweep.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            grid.sweep.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            return grid;
        }

        private void Update()
        {
            float height = rectTransform.rect.height;
            sweep.rectTransform.anchoredPosition = Vector2.up * (height * (0.5f - Mathf.Repeat(Time.unscaledTime / SweepTime, 1f)));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect area = GetPixelAdjustedRect();
            Color faint = HudStyle.Fade(color, color.a * FaintAlpha);
            for (float x = Cell * 0.5f; x < area.width * 0.5f; x += Cell)
            {
                AddLine(vh, area, x, true, faint, 2f);
                AddLine(vh, area, -x, true, faint, 2f);
            }
            for (float y = 0f; y < area.height * 0.5f; y += Cell)
            {
                AddLine(vh, area, y, false, faint, 2f);
                if (y > 0f) AddLine(vh, area, -y, false, faint, 2f);
            }
            Color frame = HudStyle.Fade(color, color.a * 0.4f);
            float side = area.width * 0.5f - Margin;
            float top = area.height * 0.5f - Margin;
            AddLine(vh, area, side, true, frame, 2f);
            AddLine(vh, area, -side, true, frame, 2f);
            AddLine(vh, area, top, false, frame, 2f);
            AddLine(vh, area, -top, false, frame, 2f);
        }

        // place: distância do centro da tela.
        private static void AddLine(VertexHelper vh, Rect area, float place, bool vertical, Color tint, float width)
        {
            float center = place + (vertical ? area.center.x : area.center.y);
            Vector2 min = vertical ? new Vector2(center - width * 0.5f, area.yMin) : new Vector2(area.xMin, center - width * 0.5f);
            Vector2 max = vertical ? new Vector2(center + width * 0.5f, area.yMax) : new Vector2(area.xMax, center + width * 0.5f);
            int first = vh.currentVertCount;
            vh.AddVert(new Vector2(min.x, min.y), tint, Vector2.zero);
            vh.AddVert(new Vector2(min.x, max.y), tint, Vector2.zero);
            vh.AddVert(new Vector2(max.x, max.y), tint, Vector2.zero);
            vh.AddVert(new Vector2(max.x, min.y), tint, Vector2.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
