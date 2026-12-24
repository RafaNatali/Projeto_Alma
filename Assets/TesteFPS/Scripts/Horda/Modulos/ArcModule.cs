using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Arco elétrico: salta de um inimigo para o próximo. TEMPESTADE: cada crítico abre um arco novo.
    public class ArcModule : WeaponModule
    {
        [Header("Arco")]
        [SerializeField] private float range = 25f;
        [Tooltip("Distância máxima de cada salto (m).")]
        [SerializeField] private float jumpRange = 8f;
        [Tooltip("Desenho do raio, com a textura em faixa.")]
        [SerializeField] private LineRenderer boltPrefab;
        [Tooltip("Tempo do raio na tela (s).")]
        [SerializeField] private float boltTime = 0.16f;
        [Tooltip("Máximo de arcos por ataque na evolução.")]
        [SerializeField] private int stormArcs = 12;

        private class Bolt
        {
            public LineRenderer line;
            public float time;
        }

        private readonly List<Bolt> bolts = new List<Bolt>();
        private readonly List<Enemy> touched = new List<Enemy>();
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly Queue<Enemy> starts = new Queue<Enemy>();

        public override UpgradeKind Kind => UpgradeKind.Arco;
        private static int JumpsAt(int level) => level <= 0 ? 0 : 2 + level;

        protected override bool Attack()
        {
            Enemy first = Nearest(PlayerPoint + Vector3.up * 2f, Reach(range));
            if (first == null) return false;
            touched.Clear();
            starts.Clear();
            starts.Enqueue(first);
            Vector3 origin = PlayerPoint + Vector3.up * 2.6f;
            for (int arcs = 0; starts.Count > 0 && arcs < (Evolved ? stormArcs : 1); arcs++)
            {
                Chain(origin, starts.Dequeue(), arcs == 0 ? JumpsAt(Level) : 2);
                if (starts.Count > 0) origin = starts.Peek().Center;
            }
            HordeSounds.Instance.arc.Play(first.Center);
            return true;
        }

        private void Chain(Vector3 origin, Enemy enemy, int jumps)
        {
            points.Clear();
            points.Add(origin);
            for (int i = 0; i <= jumps && enemy != null; i++)
            {
                Vector3 center = enemy.Center;
                AddJagged(center);
                touched.Add(enemy);
                HordeVfx.Play(HordeVfx.Instance.arcHit, center, 1f, 0.2f);
                bool critical = enemy.TakeDamage(Damage, center, DamageSource.Arco);
                Enemy next = Nearest(center, Reach(jumpRange), touched);
                if (critical && Evolved && next != null) starts.Enqueue(next);
                enemy = next;
            }
            LineRenderer line = TesteAssets.Instance.Get(boltPrefab, Vector3.zero, Quaternion.identity);
            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i]);
            bolts.Add(new Bolt { line = line });
        }

        // Dois pontos tortos no meio do caminho: é o que faz parecer raio.
        private void AddJagged(Vector3 to)
        {
            Vector3 from = points[points.Count - 1];
            float bend = Vector3.Distance(from, to) * 0.12f;
            points.Add(Vector3.Lerp(from, to, 0.33f) + Random.insideUnitSphere * bend);
            points.Add(Vector3.Lerp(from, to, 0.66f) + Random.insideUnitSphere * bend);
            points.Add(to);
        }

        protected override void Tick(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                Bolt bolt = bolts[i];
                bolt.time += dt;
                bolt.line.widthMultiplier = 0.55f * (1f - bolt.time / boltTime);
                if (bolt.time < boltTime) continue;
                TesteAssets.Instance.Release(boltPrefab.gameObject, bolt.line.gameObject);
                bolts.RemoveAt(i);
            }
        }

        protected override void Stop()
        {
            foreach (Bolt bolt in bolts) TesteAssets.Instance.Release(boltPrefab.gameObject, bolt.line.gameObject);
            bolts.Clear();
        }

        public override string Preview(int level, float power, int nextLevel, float nextPower) =>
            base.Preview(level, power, nextLevel, nextPower) + "\n" + RunProgress.Change("Saltos", JumpsAt(level).ToString(), JumpsAt(nextLevel).ToString());
    }
}
