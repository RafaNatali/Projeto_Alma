using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Arco fino em malha, com borda suave: não borra nem serrilha em tamanho nenhum.
    // Serve para o círculo de lock, as barras curvas e o radar.
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIArc : MaskableGraphic
    {
        private const float EdgeWidth = 1.75f; // px
        private const float DivisionGap = 5f;  // px entre as partes

        public float radius = 100f;
        public float thickness = 2f;
        public float startAngle;           // 0 = direita, 90 = cima
        public float sweep = 360f;
        [Range(0f, 1f)] public float fill = 1f;
        [Tooltip("Partes iguais, separadas por um vão.")]
        [Min(1)] public int divisions = 1;
        [Tooltip("Contorno escuro, para a linha aparecer também em fundo claro.")]
        [Range(0f, 1f)] public float edge;

        public void Set(float newRadius, float newFill)
        {
            if (Mathf.Approximately(radius, newRadius) && Mathf.Abs(fill - newFill) < 0.002f) return;
            radius = newRadius;
            fill = newFill;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float gap = divisions > 1 ? DivisionGap / Mathf.Max(1f, radius * Mathf.Abs(sweep) * Mathf.Deg2Rad) : 0f;
            for (int i = 0; i < divisions; i++)
            {
                float from = i / (float)divisions + (i > 0 ? gap * 0.5f : 0f);
                float to = Mathf.Min(fill, (i + 1f) / divisions - (i < divisions - 1 ? gap * 0.5f : 0f));
                if (to <= from) break;
                if (edge > 0f) Band(vh, from, to, thickness * 0.5f + EdgeWidth, EdgeWidth, new Color(0f, 0.02f, 0.04f, edge * color.a));
                Band(vh, from, to, thickness * 0.5f + 0.5f, 1f, color);
            }
        }

        // Faixa do arco com a borda de dentro e a de fora sumindo em "feather" pixels.
        private void Band(VertexHelper vh, float from, float to, float half, float feather, Color tint)
        {
            Color clear = new Color(tint.r, tint.g, tint.b, 0f);
            float inner = Mathf.Max(0f, radius - half);
            float outer = radius + half;
            float innerFull = Mathf.Min(inner + feather, radius);
            float outerFull = Mathf.Max(outer - feather, radius);
            bool disc = inner <= 0f; // círculo cheio: não tem borda de dentro

            int segments = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(sweep * (to - from)) / 4f));
            int start = vh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float angle = (startAngle + sweep * Mathf.Lerp(from, to, i / (float)segments)) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(direction * inner, disc ? tint : clear, Vector2.zero);
                vh.AddVert(direction * innerFull, tint, Vector2.zero);
                vh.AddVert(direction * outerFull, tint, Vector2.zero);
                vh.AddVert(direction * outer, clear, Vector2.zero);
                if (i == segments) break;
                for (int k = 0; k < 3; k++)
                {
                    int a = start + i * 4 + k;
                    vh.AddTriangle(a, a + 1, a + 5);
                    vh.AddTriangle(a, a + 5, a + 4);
                }
            }
        }
    }
}
