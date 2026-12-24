using UnityEngine;

namespace TesteFPS
{
    // Gerador preso ao chefe. É um alvo próprio: mísseis travam nele, e enquanto existe o chefe leva menos dano.
    public class BossPart : Enemy
    {
        [SerializeField] private float radius = 1.4f;
        private Transform owner;
        private Vector3 offset;

        public override float Radius => radius;

        public void Attach(Transform boss, Vector3 localOffset)
        {
            owner = boss;
            offset = localOffset;
            Follow();
        }

        protected override void Tick(float dt)
        {
            Follow();
            UpdatePunch(dt);
            UpdateFlash(dt);
        }

        private void Follow()
        {
            if (owner == null) return;
            transform.SetPositionAndRotation(owner.position + owner.rotation * offset, owner.rotation);
        }

        protected override void React(float amount, Vector3 point, bool fromMissile)
        {
            base.React(amount, point, fromMissile);
            Velocity = Vector3.zero;
        }

        // O chefe caiu: a peça vai junto.
        public void Break()
        {
            if (IsAlive) TakeDamage(999999f, transform.position, DamageSource.Protocolo);
        }
    }
}
