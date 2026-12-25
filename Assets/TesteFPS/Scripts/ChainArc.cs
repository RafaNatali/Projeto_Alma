using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Raio que salta de um inimigo para o próximo. Usado por armas e powerups; o módulo Arco tem o dele.
    public static class ChainArc
    {
        private const float BoltTime = 0.16f; // s na tela
        private static readonly List<Enemy> touched = new List<Enemy>();

        // origin: de onde sai. from: inimigo que já levou o golpe e fica de fora (pode ser null).
        public static int Strike(Vector3 origin, Enemy from, int jumps, float damage, DamageSource source, float range)
        {
            touched.Clear();
            if (from != null) touched.Add(from);
            List<Vector3> points = new List<Vector3> { origin };
            int hits = 0;
            for (int i = 0; i < jumps; i++)
            {
                Enemy next = Nearest(points[points.Count - 1], range);
                if (next == null) break;
                Vector3 last = points[points.Count - 1], center = next.Center;
                points.Add(Vector3.Lerp(last, center, 0.5f) + Random.insideUnitSphere * (Vector3.Distance(last, center) * 0.14f));
                points.Add(center);
                touched.Add(next);
                HordeVfx.Play(HordeVfx.Instance.arcHit, center, 1f, 0.2f);
                next.TakeDamage(damage, center, source);
                hits++;
            }
            if (hits > 0) TesteAssets.Instance.StartCoroutine(Draw(points));
            return hits;
        }

        private static Enemy Nearest(Vector3 point, float range)
        {
            Enemy best = null;
            float bestDistance = range * range;
            foreach (Enemy enemy in Enemy.Active)
            {
                float distance = (enemy.Center - point).sqrMagnitude;
                if (distance >= bestDistance || touched.Contains(enemy)) continue;
                bestDistance = distance;
                best = enemy;
            }
            return best;
        }

        private static IEnumerator Draw(List<Vector3> points)
        {
            TesteAssets assets = TesteAssets.Instance;
            LineRenderer line = assets.Get(assets.arcBolt, Vector3.zero, Quaternion.identity);
            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i]);
            for (float time = 0f; time < BoltTime; time += Time.deltaTime)
            {
                line.widthMultiplier = 0.45f * (1f - time / BoltTime);
                yield return null;
            }
            assets.Release(assets.arcBolt.gameObject, line.gameObject);
        }
    }
}
