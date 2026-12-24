using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Placa da interface: retângulo reto, cheio ou só o contorno. É desenhada em malha, então a linha fica nítida em qualquer tamanho.
    public class CutPlate : Image
    {
        // 0 = placa cheia. Maior que 0 = só o contorno, com essa espessura.
        public float LineWidth { get; set; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect area = GetPixelAdjustedRect();
            AddCorners(vh, area);
            if (LineWidth <= 0f)
            {
                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(0, 2, 3);
                return;
            }
            // Contorno: o mesmo retângulo, um pouco menor, por dentro.
            AddCorners(vh, new Rect(area.x + LineWidth, area.y + LineWidth, area.width - LineWidth * 2f, area.height - LineWidth * 2f));
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                vh.AddTriangle(i, next, next + 4);
                vh.AddTriangle(i, next + 4, i + 4);
            }
        }

        private void AddCorners(VertexHelper vh, Rect area)
        {
            vh.AddVert(new Vector2(area.xMin, area.yMin), color, Vector2.zero);
            vh.AddVert(new Vector2(area.xMin, area.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(area.xMax, area.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(area.xMax, area.yMin), color, Vector2.zero);
        }
    }
}
