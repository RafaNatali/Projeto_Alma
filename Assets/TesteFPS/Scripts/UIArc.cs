using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Arco fino em malha: não borra em tamanho nenhum. Serve para o círculo de lock, barras curvas e linhas do cockpit.
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIArc : MaskableGraphic
    {
        public float radius = 100f;
        public float thickness = 2f;
        public float startAngle;           // 0 = direita, 90 = cima
        public float sweep = 360f;
        [Range(0f, 1f)] public float fill = 1f;
        public int ticks;
        public float tickLength = 8f;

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
            int segments = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(sweep * fill) / 4f));
            for (int i = 0; i < segments; i++)
                Quad(vh, Angle(i / (float)segments * fill), Angle((i + 1) / (float)segments * fill), radius - thickness * 0.5f, radius + thickness * 0.5f);

            for (int i = 0; i <= ticks && ticks > 0; i++)
            {
                float a = Angle(i / (float)ticks);
                float half = thickness * 0.6f / Mathf.Max(1f, radius);
                Quad(vh, a - half, a + half, radius - tickLength, radius);
            }
        }

        private float Angle(float t) => (startAngle + sweep * t) * Mathf.Deg2Rad;

        private void Quad(VertexHelper vh, float a, float b, float inner, float outer)
        {
            int start = vh.currentVertCount;
            Vector2 da = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 db = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
            vh.AddVert(da * inner, color, Vector2.zero);
            vh.AddVert(da * outer, color, Vector2.zero);
            vh.AddVert(db * outer, color, Vector2.zero);
            vh.AddVert(db * inner, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
