using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Placa da interface: retângulo com dois cantos cortados (em cima à direita e embaixo à esquerda).
    // É desenhada em malha, então fica nítida em qualquer tamanho.
    public class CutPlate : Image
    {
        private const float MaxCut = 22f; // px

        // 0 = placa cheia. Maior que 0 = só o contorno, com essa espessura.
        public float LineWidth { get; set; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect area = GetPixelAdjustedRect();
            float cut = Mathf.Min(MaxCut, Mathf.Min(area.width, area.height) * 0.28f);
            AddCorners(vh, area, cut);
            if (LineWidth <= 0f)
            {
                for (int i = 1; i < 5; i++) vh.AddTriangle(0, i, i + 1);
                return;
            }
            // Contorno: a mesma forma, um pouco menor, por dentro.
            Rect inside = new Rect(area.x + LineWidth, area.y + LineWidth, area.width - LineWidth * 2f, area.height - LineWidth * 2f);
            AddCorners(vh, inside, Mathf.Max(0f, cut - LineWidth * 0.586f));
            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                vh.AddTriangle(i, next, next + 6);
                vh.AddTriangle(i, next + 6, i + 6);
            }
        }

        private void AddCorners(VertexHelper vh, Rect area, float cut)
        {
            vh.AddVert(new Vector2(area.xMin, area.yMin + cut), color, Vector2.zero);
            vh.AddVert(new Vector2(area.xMin, area.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(area.xMax - cut, area.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(area.xMax, area.yMax - cut), color, Vector2.zero);
            vh.AddVert(new Vector2(area.xMax, area.yMin), color, Vector2.zero);
            vh.AddVert(new Vector2(area.xMin + cut, area.yMin), color, Vector2.zero);
        }
    }
}
