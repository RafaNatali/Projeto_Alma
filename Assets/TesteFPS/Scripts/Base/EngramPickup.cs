using UnityEngine;

namespace TesteFPS
{
    // Engrama no chão: pula do inimigo, brilha na cor da raridade e é puxado como uma alma.
    public class EngramPickup : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Renderer body;
        [SerializeField] private float pullRange = 11f;
        [SerializeField] private float collectRange = 2f;
        [SerializeField] private float topSpeed = 28f;
        [Tooltip("Tempo de queda antes de poder ser puxado (s).")]
        [SerializeField] private float restTime = 0.8f;
        [SerializeField] private LayerMask worldMask = 65; // Default + Ground

        public Engram Engram { get; private set; }
        private Vector3 start;
        private float ground, age, speed;

        public void Setup(Engram engram, Material material)
        {
            Engram = engram;
            body.sharedMaterial = material;
            start = transform.position;
            ground = Physics.Raycast(start, Vector3.down, out RaycastHit hit, 80f, worldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
            if (ZeroGravity.Active) ground = start.y - 1.2f; // não cai
            GameObject glow = Instantiate(HordeVfx.Instance.rarityGlow[(int)engram.rarity], transform);
            glow.transform.localPosition = Vector3.zero;
        }

        private void Update()
        {
            age += Time.deltaTime;
            visual.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            if (age < restTime)
            {
                // Salto curto até o chão.
                float t = age / restTime;
                transform.position = new Vector3(start.x, Mathf.Lerp(start.y, ground + 1.2f, t * t) + Mathf.Sin(t * Mathf.PI) * 2.5f, start.z);
                return;
            }
            if (PlayerHealth.IsDead) return;
            Vector3 toChest = Player.Instance.transform.position + Vector3.up * 1.8f - transform.position;
            bool extracting = RunController.IsSafe;
            float range = extracting ? 999f : pullRange * RunStats.SoulRange;
            if (speed <= 0f && (ZeroGravity.Active ? toChest.magnitude : new Vector2(toChest.x, toChest.z).magnitude) > range) return;
            speed = Mathf.Min(extracting ? 90f : topSpeed, speed + 45f * Time.deltaTime);
            float step = speed * Time.deltaTime;
            if (toChest.magnitude < collectRange + step) EngramBag.Instance.Collect(this);
            else transform.position += toChest.normalized * step;
        }
    }
}
