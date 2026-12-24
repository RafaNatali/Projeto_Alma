using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Placa da interface com duas quinas chanfradas (em cima à direita e embaixo à esquerda), cheia ou só o contorno.
    // É desenhada em malha, então o corte e a linha ficam nítidos em qualquer tamanho.
    public class CutPlate : Image
    {
        private const int Corners = 6;

        // 0 = placa cheia. Maior que 0 = só o contorno, com essa espessura.
        public float LineWidth { get; set; }

        // O corte cresce com a altura da placa: 14 px num botão, uns 40 px num painel grande.
        public static float CutOf(Vector2 size) => Mathf.Min(size.y * 0.26f, 20f + size.y * 0.025f, size.x * 0.3f);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect area = GetPixelAdjustedRect();
            float cut = CutOf(area.size);
            AddCorners(vh, area, cut);
            if (LineWidth <= 0f)
            {
                for (int i = 1; i < Corners - 1; i++) vh.AddTriangle(0, i, i + 1);
                return;
            }
            // Contorno: a mesma forma, um pouco menor, por dentro. 0,586 mantém a linha com a mesma espessura no corte.
            Rect inside = new Rect(area.x + LineWidth, area.y + LineWidth, area.width - LineWidth * 2f, area.height - LineWidth * 2f);
            AddCorners(vh, inside, Mathf.Max(0f, cut - LineWidth * 0.586f));
            for (int i = 0; i < Corners; i++)
            {
                int next = (i + 1) % Corners;
                vh.AddTriangle(i, next, next + Corners);
                vh.AddTriangle(i, next + Corners, i + Corners);
            }
        }

        // No sentido do relógio, começando embaixo à esquerda.
        private void AddCorners(VertexHelper vh, Rect area, float cut)
        {
            AddCorner(vh, area.xMin + cut, area.yMin);
            AddCorner(vh, area.xMin, area.yMin + cut);
            AddCorner(vh, area.xMin, area.yMax);
            AddCorner(vh, area.xMax - cut, area.yMax);
            AddCorner(vh, area.xMax, area.yMax - cut);
            AddCorner(vh, area.xMax, area.yMin);
        }

        private void AddCorner(VertexHelper vh, float x, float y) => vh.AddVert(new Vector2(x, y), color, Vector2.zero);
    }
}
