using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Domo de linhas no limite da Órbita. Mostra até onde dá para ir, mas só o pedaço perto do mecha.
    // Segue a mesma área do ZeroGravity: se o tamanho da arena mudar no ContractArena, o domo muda junto.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class OrbitLimit : MonoBehaviour
    {
        [Tooltip("Divisões de cada lado do domo. Mais = triângulos menores.")]
        [SerializeField] [Range(2, 16)] private int detail = 11;
        [Tooltip("Distância do mecha em que as linhas estão todas acesas (x) e em que somem (y), em metros.")]
        [SerializeField] private Vector2 showRange = new Vector2(12f, 38f);
        [Tooltip("A esta distância do limite, as linhas começam a ficar laranja (m).")]
        [SerializeField] private float warnDistance = 10f;

        private static readonly int PlayerId = Shader.PropertyToID("_Player"), RangeId = Shader.PropertyToID("_Range"), WarnId = Shader.PropertyToID("_Warn");
        private MeshRenderer view;
        private MaterialPropertyBlock block;
        private Mesh mesh;

        private void Start()
        {
            view = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            mesh = BuildDome(detail);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            transform.SetPositionAndRotation(ZeroGravity.Center, Quaternion.identity);
            transform.localScale = ZeroGravity.Size;
        }

        private void OnDestroy() => Destroy(mesh);

        private void LateUpdate()
        {
            Vector3 player = Player.Instance.transform.position;
            float edge = ZeroGravity.EdgeOf(player);
            // Quanto falta até a borda, na direção do centro para o mecha. Negativo = já passou.
            float left = edge < 0.01f ? float.MaxValue : (player - ZeroGravity.Center).magnitude * (1f / edge - 1f);
            // O domo é achatado, então a borda mais próxima pode estar mais perto do que "left". Metade cobre essa diferença.
            view.enabled = left * 0.5f < showRange.y;
            if (!view.enabled) return;
            block.SetVector(PlayerId, player);
            block.SetVector(RangeId, showRange);
            block.SetFloat(WarnId, 1f - Mathf.Clamp01(left / warnDistance));
            view.SetPropertyBlock(block);
        }

        // Icosaedro (20 triângulos iguais) com cada lado dividido e os pontos levados para a bola de raio 1.
        private static Mesh BuildDome(int split)
        {
            float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] p =
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            List<Vector3> points = new List<Vector3>(), corners = new List<Vector3>();
            for (int f = 0; f < faces.Length; f += 3)
            {
                Vector3 a = p[faces[f]], right = (p[faces[f + 1]] - a) / split, up = (p[faces[f + 2]] - a) / split;
                for (int y = 0; y < split; y++)
                for (int x = 0; x < split - y; x++)
                {
                    Vector3 from = a + right * x + up * y;
                    Add(from, from + right, from + up);
                    if (x < split - y - 1) Add(from + right, from + right + up, from + up);
                }
            }
            int[] order = new int[points.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Mesh dome = new Mesh { name = "Limite da Órbita" };
            dome.SetVertices(points);
            dome.SetUVs(0, corners);
            dome.SetTriangles(order, 0);
            return dome;

            // Cada triângulo tem os próprios vértices: o shader acha as arestas pelos cantos.
            void Add(Vector3 a, Vector3 b, Vector3 c)
            {
                points.Add(a.normalized);
                points.Add(b.normalized);
                points.Add(c.normalized);
                corners.Add(Vector3.right);
                corners.Add(Vector3.up);
                corners.Add(Vector3.forward);
            }
        }
    }
}
