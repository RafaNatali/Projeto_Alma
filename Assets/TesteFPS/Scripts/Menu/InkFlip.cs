using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Item escolhido: a placa fica clara e o que está em cima dela fica escuro.
    // Muda só o desenho, e não a cor guardada no texto ou no ícone. Desligou, volta tudo como estava.
    public class InkFlip : BaseMeshEffect
    {
        public Color Ink { get; set; }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            UIVertex vertex = default;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                vertex.color = new Color(Ink.r, Ink.g, Ink.b, vertex.color.a / 255f);
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
