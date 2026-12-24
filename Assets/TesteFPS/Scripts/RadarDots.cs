using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Todos os pontos do radar numa malha só. Um objeto por inimigo pesava com centenas deles.
    [RequireComponent(typeof(CanvasRenderer))]
    public class RadarDots : MaskableGraphic
    {
        public struct Dot
        {
            public Vector2 position;
            public float radius;
            public Color color;
            public int sides; // 8 = redondo, 4 = losango
        }

        private readonly List<Dot> dots = new List<Dot>();

        public void Clear() => dots.Clear();
        public void Add(Vector2 position, float radius, Color tint, int sides = 8) => dots.Add(new Dot { position = position, radius = radius, color = tint, sides = sides });
        public void Draw() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (Dot dot in dots)
            {
                int center = vh.currentVertCount;
                vh.AddVert(dot.position, dot.color, Vector2.zero);
                for (int i = 0; i < dot.sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / dot.sides;
                    vh.AddVert(dot.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dot.radius, dot.color, Vector2.zero);
                    vh.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % dot.sides);
                }
            }
        }
    }
}
