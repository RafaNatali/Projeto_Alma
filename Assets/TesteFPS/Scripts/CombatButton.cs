using UnityEngine;

namespace TesteFPS
{
    // Botão físico da arena. Um tiro liga o combate, outro devolve os bonecos ao treino.
    // Não é um Enemy, então a mira automática e os mísseis ignoram.
    public class CombatButton : MonoBehaviour, IDamageable
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private Transform cap;      // a parte que afunda
        [SerializeField] private Renderer[] glowing; // o que muda de cor
        [SerializeField] private Color training = new Color(0.15f, 0.9f, 0.35f);
        [SerializeField] private Color combat = new Color(1f, 0.12f, 0.08f);
        [Tooltip("Quanto o botão afunda (m).")]
        [SerializeField] private float pressDepth = 0.35f;
        [Tooltip("Só aceita outro toque depois deste tempo sem levar tiro (s). Evita que uma rajada ligue e desligue.")]
        [SerializeField] private float rearmTime = 0.7f;

        private MaterialPropertyBlock block;
        private Vector3 rest;
        private float lastHit = float.NegativeInfinity;
        private float press;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            rest = cap.localPosition;
        }

        public void TakeDamage(float amount, Vector3 point, DamageSource source)
        {
            bool armed = Time.time - lastHit > rearmTime;
            lastHit = Time.time;
            if (!armed) return;
            press = 1f;
            spawner.SetCombat(!spawner.InCombat);
        }

        private void Update()
        {
            press = Mathf.MoveTowards(press, 0f, Time.deltaTime / 0.35f);
            cap.localPosition = rest + Vector3.back * (pressDepth * Mathf.Sin(press * Mathf.PI * 0.5f));

            Color color = spawner.InCombat ? combat : training;
            float pulse = spawner.InCombat ? 1.6f + Mathf.Sin(Time.time * 8f) * 0.7f : 1.1f;
            block.SetColor(BaseColor, color);
            block.SetColor(EmissionColor, color * (pulse + press * 3f));
            foreach (Renderer r in glowing) r.SetPropertyBlock(block);
        }
    }
}
