using System;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Neferium que sai dos inimigos e é sugado pelo mecha.
    // Um laço só move todos os orbes e a placa de vídeo desenha todos de uma vez: não há objeto por orbe.
    public class SoulOrbs : MonoBehaviour
    {
        private struct Orb
        {
            public Vector3 position;
            public float ground;  // altura em que ele para
            public float speed;   // > 0 = já está sendo sugado
            public float age;
            public int value;
        }

        public event Action<int> OnCollected; // valor

        [SerializeField] private Mesh mesh;
        [SerializeField] private Material material;
        [Tooltip("Distância em que o mecha começa a sugar (m).")]
        [SerializeField] private float pullRange = 8f;
        [SerializeField] private float collectRange = 1.5f;
        [Tooltip("Tempo parado antes de poder ser sugado (s).")]
        [SerializeField] private float restTime = 0.25f;
        [SerializeField] private float topSpeed = 35f;
        [Tooltip("Diâmetro do orbe comum e do grande (m).")]
        [SerializeField] private float smallSize = 0.55f;
        [SerializeField] private float bigSize = 1.1f;
        [Tooltip("A partir deste valor o orbe é grande.")]
        [SerializeField] private int bigValue = 6;
        [Tooltip("Máximo de orbes. Depois disso o valor entra no mais próximo.")]
        [SerializeField] private int maxOrbs = 250;
        [SerializeField] private LayerMask worldMask = 65; // Default + Ground

        public int Count => orbs.Count;

        private readonly List<Orb> orbs = new List<Orb>();
        private Matrix4x4[] matrices;
        private bool pullAll;
        private float lastCollect = -9f;
        private int streak;

        private void Awake() => matrices = new Matrix4x4[maxOrbs];
        private void OnEnable() => Enemy.OnAnyDamaged += Enemy_Damaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= Enemy_Damaged;

        private void Enemy_Damaged(EnemyHit hit)
        {
            if (!hit.died || !RunController.IsRunning) return;
            // Na luta final só o chefe dá alma: demorar não rende nada.
            if (RunController.Instance.IsFinalBoss && !hit.enemy.IsBoss) return;
            int added = Add(hit.enemy.Center, hit.enemy.Neferium);
            // Fuzil NFS: a alma já sai puxada.
            if (hit.source == DamageSource.Rifle && PlayerWeapons.PullsSouls && added >= 0)
            {
                Orb orb = orbs[added];
                orb.speed = 4f;
                orbs[added] = orb;
            }
        }

        // Fim do contrato: tudo o que ficou no chão vem para o mecha.
        public void PullAll() => pullAll = true;

        // Tudo o que está no chão agora. O que cair depois fica esperando.
        public void PullNow()
        {
            for (int i = 0; i < orbs.Count; i++)
            {
                Orb orb = orbs[i];
                if (orb.speed <= 0f) orb.speed = 4f;
                orbs[i] = orb;
            }
        }

        public void CollectAll()
        {
            foreach (Orb orb in orbs) OnCollected?.Invoke(orb.value);
            orbs.Clear();
        }

        // Devolve a posição da alma na lista, ou -1 se não valia nada.
        public int Add(Vector3 position, int value)
        {
            if (value <= 0) return -1;
            if (orbs.Count >= maxOrbs)
            {
                int near = 0;
                for (int i = 1; i < orbs.Count; i++)
                    if ((orbs[i].position - position).sqrMagnitude < (orbs[near].position - position).sqrMagnitude) near = i;
                Orb merged = orbs[near];
                merged.value += value;
                orbs[near] = merged;
                return near;
            }
            if (ZeroGravity.Active)
            {
                orbs.Add(new Orb { position = position, ground = position.y, value = value }); // flutua onde o inimigo morreu
                return orbs.Count - 1;
            }
            float ground = Physics.Raycast(position, Vector3.down, out RaycastHit hit, 60f, worldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
            orbs.Add(new Orb { position = position, ground = ground + 1f, value = value });
            return orbs.Count - 1;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (orbs.Count == 0) return;
            Vector3 chest = Player.Instance.transform.position + Vector3.up * 1.8f;
            float range = pullAll ? 999f : pullRange * RunStats.SoulRange * (ZeroGravity.Active ? 1.75f : 1f); // em 3D é mais difícil passar perto

            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                Orb orb = orbs[i];
                orb.age += dt;
                Vector3 toChest = chest - orb.position;
                // Só a distância no chão conta, para sugar também pulando e planando.
                float flat = ZeroGravity.Active ? toChest.magnitude : new Vector2(toChest.x, toChest.z).magnitude;
                bool alive = !PlayerHealth.IsDead;
                if (alive && orb.speed <= 0f && orb.age > restTime && flat < range) orb.speed = 4f;

                Vector3 scale = Vector3.one * (orb.value >= bigValue ? bigSize : smallSize);
                Quaternion rotation = Quaternion.identity;
                if (orb.speed > 0f && alive)
                {
                    orb.speed = Mathf.Min(topSpeed, orb.speed + 70f * dt);
                    float step = orb.speed * dt;
                    if (toChest.magnitude < collectRange + step)
                    {
                        Collect(orb.value);
                        orbs[i] = orbs[orbs.Count - 1];
                        matrices[i] = matrices[orbs.Count - 1]; // o último ocupa o lugar do que saiu
                        orbs.RemoveAt(orbs.Count - 1);
                        continue;
                    }
                    orb.position += toChest.normalized * step;
                    rotation = Quaternion.LookRotation(toChest);
                    scale = Vector3.Scale(scale, new Vector3(0.7f, 0.7f, 1f + orb.speed * 0.06f)); // estica no caminho
                }
                else orb.position.y = Mathf.MoveTowards(orb.position.y, orb.ground + Mathf.Sin(orb.age * 3f) * 0.15f, 14f * dt);

                orbs[i] = orb;
                matrices[i] = Matrix4x4.TRS(orb.position, rotation, scale);
            }
            if (orbs.Count == 0) return;
            RenderParams settings = new RenderParams(material)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 500f),
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off
            };
            Graphics.RenderMeshInstanced(settings, mesh, 0, matrices, orbs.Count);
        }

        private void Collect(int value)
        {
            // Em sequência o som sobe de tom, como uma escada.
            streak = Time.time - lastCollect < 0.4f ? Mathf.Min(streak + 1, 14) : 0;
            if (Time.time - lastCollect > 0.035f || streak == 0) HordeSounds.Instance.soul.Play(default, 0.9f + streak * 0.043f);
            lastCollect = Time.time;
            OnCollected?.Invoke(value);
        }
    }
}
