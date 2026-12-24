using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Fila da subida: quando o jogador vai para um lugar alto, os inimigos sobem aos poucos, um de cada vez, e só uma parte deles.
    // O resto continua embaixo, cercando e atirando. Quando o jogador desce, a fila esvazia.
    public static class ClimbQueue
    {
        private const float HighGround = 4f;    // altura do jogador que conta como lugar alto (m)
        private const float SettleTime = 0.8f;  // um pulo não chama ninguém: precisa ficar no alto por este tempo (s)
        private const float EachTakes = 0.7f;   // intervalo entre um inimigo e o próximo (s)
        private const float Share = 0.3f;       // parte dos vivos que pode estar no alto
        private const int AtLeast = 3;
        private const float Reach = 70f;        // só sobe quem está a até esta distância (m)

        private static readonly HashSet<Enemy> climbers = new HashSet<Enemy>();
        private static float highTime, lowTime, nextTurn;
        private static int frame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            climbers.Clear();
            highTime = lowTime = nextTurn = 0f;
            frame = -1;
        }

        // Altura do chão para quem não está na fila.
        public static float LowGround => Mathf.Min(Player.Instance.transform.position.y, 2.5f);

        public static bool Has(Enemy enemy)
        {
            Refresh();
            return climbers.Contains(enemy);
        }

        public static void Forget(Enemy enemy) => climbers.Remove(enemy);

        // Faz a conta uma vez por quadro, no primeiro inimigo que perguntar.
        private static void Refresh()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            bool high = Player.Instance.transform.position.y > HighGround;
            highTime = high ? highTime + Time.deltaTime : 0f;
            lowTime = high ? 0f : lowTime + Time.deltaTime;
            if (lowTime > 1f) climbers.Clear();
            if (highTime < SettleTime || Time.time < nextTurn) return;

            nextTurn = Time.time + EachTakes;
            int limit = Mathf.Max(AtLeast, Mathf.RoundToInt(Enemy.Active.Count * Share));
            if (climbers.Count >= limit) return;
            Enemy next = Nearest();
            if (next != null) climbers.Add(next);
        }

        private static Enemy Nearest()
        {
            Enemy best = null;
            float bestDistance = Reach * Reach;
            foreach (Enemy enemy in Enemy.Active)
            {
                if (!enemy.CanClimb || climbers.Contains(enemy)) continue;
                Vector3 offset = enemy.transform.position - Player.Instance.transform.position;
                offset.y = 0f;
                if (offset.sqrMagnitude >= bestDistance) continue;
                bestDistance = offset.sqrMagnitude;
                best = enemy;
            }
            return best;
        }
    }
}
