using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TesteFPS
{
    // Modelos que vieram só com cor lisa ganham coordenadas de textura na importação, como se a textura fosse projetada
    // pelos seis lados de uma caixa. Assim a tinta gasta aparece neles sem abrir o Blender.
    public class BoxUV : AssetPostprocessor
    {
        private const float Tile = 4f; // tamanho da textura (m)
        private static readonly string[] Models = { "Modelos/Nave/", "rocket_topA", "rocket_finsA", "Modelos/Powerup" };

        private void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.StartsWith("Assets/TesteFPS/") || !System.Array.Exists(Models, m => assetPath.Contains(m))) return;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                Material[] materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
                Matrix4x4 toModel = filter.transform.localToWorldMatrix;
                Vector3[] vertices = mesh.vertices, normals = mesh.normals;
                List<Vector2> uv = new List<Vector2>();
                mesh.GetUVs(0, uv);
                while (uv.Count < vertices.Length) uv.Add(Vector2.zero);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    // Quem já tem textura própria (placas pintadas no chão, telas) fica como está.
                    if (s < materials.Length && materials[s] != null && materials[s].mainTexture != null && materials[s].mainTexture.name != "Pintura_Cor") continue;
                    foreach (int i in mesh.GetIndices(s))
                    {
                        Vector3 p = toModel.MultiplyPoint3x4(vertices[i]) / Tile;
                        Vector3 n = toModel.MultiplyVector(normals[i]);
                        float x = Mathf.Abs(n.x), y = Mathf.Abs(n.y), z = Mathf.Abs(n.z);
                        uv[i] = y >= x && y >= z ? new Vector2(p.x, p.z) : x >= z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
                    }
                }
                mesh.SetUVs(0, uv);
                mesh.RecalculateTangents();
            }
        }
    }
}
