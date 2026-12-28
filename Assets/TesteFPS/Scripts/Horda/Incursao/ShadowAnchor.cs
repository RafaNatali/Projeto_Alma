using UnityEngine;

namespace TesteFPS
{
    // Âncora da Sombra: fica parada no mapa e não ataca. Destruir acaba com o alerta na hora.
    // É um Enemy para a mira, os mísseis e o radar funcionarem com ela.
    public class ShadowAnchor : Enemy
    {
        [SerializeField] private float spinSpeed = 25f; // graus por segundo
        [Tooltip("Altura do centro, para a mira (m).")]
        [SerializeField] private float centerHeight = 2.5f;

        public override Vector3 Center => transform.position + Vector3.up * centerHeight;
        public override Vector3 HeadPoint => Center;
        protected override Vector3 BlastPoint => Center;
        public override float Radius => 2.5f;
        public override bool IsGrounded => true;
        public override bool CanClimb => false;

        protected override void Tick(float dt)
        {
            visual.Rotate(0f, spinSpeed * dt, 0f, Space.World);
            UpdateFlash(dt);
        }

        // Nada a empurra.
        protected override void React(float amount, Vector3 point, bool fromMissile) { }
        public override void Push(Vector3 velocity) { }
    }
}
