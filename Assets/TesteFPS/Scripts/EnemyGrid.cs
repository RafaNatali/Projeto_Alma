using System;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Divide o chão em quadrados e guarda quem está em cada um.
    // Assim cada inimigo só olha os vizinhos: com 300 inimigos, olhar todos custava 60 ms por frame.
    public static class EnemyGrid
    {
        private const float CellSize = 4f; // m. É também o alcance do empurrão entre inimigos
        private const int Side = 64;       // quadrados por lado. Depois de 256 m a grade se repete, sem problema

        private static readonly int[] first = new int[Side * Side]; // primeiro inimigo de cada quadrado, -1 = vazio
        private static int[] next = new int[512];                   // o próximo inimigo no mesmo quadrado
        private static Vector3[] positions = new Vector3[512];
        private static int builtFrame = -1;

        // Empurrão para longe dos vizinhos. Quanto mais perto, mais forte.
        public static Vector3 Separation(Vector3 position)
        {
            if (builtFrame != Time.frameCount) Rebuild();
            Vector3 push = Vector3.zero;
            bool flying = ZeroGravity.Active; // sem gravidade, a altura também separa
            int cx = Mathf.FloorToInt(position.x / CellSize), cz = Mathf.FloorToInt(position.z / CellSize);
            for (int x = cx - 1; x <= cx + 1; x++)
            for (int z = cz - 1; z <= cz + 1; z++)
            {
                for (int i = first[Index(x, z)]; i >= 0; i = next[i])
                {
                    float dx = position.x - positions[i].x, dz = position.z - positions[i].z;
                    float dy = flying ? position.y - positions[i].y : 0f;
                    float sqr = dx * dx + dy * dy + dz * dz;
                    if (sqr > CellSize * CellSize || sqr < 0.001f) continue; // longe, ou é ele mesmo
                    float distance = Mathf.Sqrt(sqr);
                    float strength = (1f - distance / CellSize) / distance;
                    push.x += dx * strength;
                    push.y += dy * strength;
                    push.z += dz * strength;
                }
            }
            return push;
        }

        // Uma vez por frame, no primeiro inimigo que perguntar.
        private static void Rebuild()
        {
            builtFrame = Time.frameCount;
            Array.Fill(first, -1);
            List<Enemy> enemies = Enemy.Active;
            if (positions.Length < enemies.Count)
            {
                positions = new Vector3[enemies.Count * 2];
                next = new int[enemies.Count * 2];
            }
            for (int i = 0; i < enemies.Count; i++)
            {
                Vector3 p = enemies[i].transform.position;
                int cell = Index(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));
                positions[i] = p;
                next[i] = first[cell];
                first[cell] = i;
            }
        }

        private static int Index(int x, int z) => (x & (Side - 1)) * Side + (z & (Side - 1));
    }
}
