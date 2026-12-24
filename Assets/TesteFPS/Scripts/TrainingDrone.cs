using UnityEngine;

namespace TesteFPS
{
    // Alvo voador do treino: paira em volta do próprio lugar. Com o combate ligado, persegue como um drone comum.
    public class TrainingDrone : Enemy
    {
        [Header("Alvo voador")]
        [Tooltip("Quanto ele passeia em volta do lugar (m).")]
        [SerializeField] private float roam = 2.5f;
        [Tooltip("Altura acima do ponto da cena (m).")]
        [SerializeField] private float height = 5f;

        private Vector3 home;
        private float offset;

        protected override void OnSpawned()
        {
            home = transform.position + Vector3.up * height;
            transform.position = home;
            offset = Random.value * 10f;
        }

        protected override void Tick(float dt)
        {
            if (TesteAssets.Instance.InCombat)
            {
                base.Tick(dt);
                return;
            }
            float time = Time.time * 0.6f + offset;
            Vector3 target = home + new Vector3(Mathf.Sin(time) * roam, Mathf.Sin(time * 1.7f) * 0.5f, Mathf.Cos(time * 0.8f) * roam * 0.5f);
            Vector3 before = transform.position;
            transform.position = Vector3.Lerp(before, target, 1f - Mathf.Exp(-2.5f * dt));
            Velocity = (transform.position - before) / dt;
            UpdatePunch(dt);
            visual.localRotation *= Quaternion.Euler(Velocity.z * 2f, 0f, -Velocity.x * 2f);
            UpdateFlash(dt);
        }
    }
}
