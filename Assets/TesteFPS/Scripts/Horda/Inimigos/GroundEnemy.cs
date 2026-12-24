using UnityEngine;

namespace TesteFPS
{
    // Inimigo que anda no chão, leve o bastante para existir às dezenas: um raio para o chão e um para a parede.
    // Rastejador e Blindado usam direto; a Artilharia acrescenta o bombardeio.
    public class GroundEnemy : Enemy
    {
        [Header("Chão")]
        [Tooltip("Altura do centro do corpo (m).")]
        [SerializeField] protected float bodyHeight = 0.7f;
        [Tooltip("Tamanho para lâminas e explosões (m).")]
        [SerializeField] private float radius = 1f;
        [Tooltip("Rapidez com que vira para o jogador. Baixa = dá para flanquear.")]
        [SerializeField] private float turnSpeed = 6f;
        [Tooltip("Parte do dano que passa pela frente. 1 = sem blindagem.")]
        [SerializeField] [Range(0f, 1f)] private float frontDamage = 1f;
        [SerializeField] private LayerMask worldMask = 65; // Default + Ground

        private float groundY, probeTimer;
        private Vector3 wallNormal;
        private float lastBlockSound;

        public override bool IsGrounded => true;
        public override Vector3 Center => transform.position + Vector3.up * bodyHeight;
        public override float Radius => radius * transform.localScale.x;
        protected override Vector3 BlastPoint => Center;
        protected override Vector3 Muzzle => Center;

        protected override void OnSpawned()
        {
            base.OnSpawned();
            groundY = transform.position.y;
            probeTimer = Random.value * 0.15f;
            wallNormal = Vector3.zero;
        }

        protected override void Tick(float dt)
        {
            Vector3 toPlayer = Player.Instance.transform.position + Vector3.up * 1.6f - Center;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float distance = flat.magnitude;
            Vector3 forward = distance > 0.1f ? flat / distance : transform.forward;

            Vector3 wanted = Wanted(forward, distance) + Separation() * (speed * 1.2f);
            Probe(wanted, dt);
            if (wallNormal != Vector3.zero && Vector3.Dot(wanted, wallNormal) < 0f)
                wanted = Vector3.ProjectOnPlane(wanted, wallNormal).normalized * Pace(distance); // desliza pela parede
            Velocity = Vector3.Lerp(Velocity, Vector3.ClampMagnitude(wanted, Pace(distance)), 1f - Mathf.Exp(-5f * dt));

            Vector3 position = transform.position + Velocity * dt;
            position.y = Mathf.MoveTowards(position.y, groundY, 14f * dt);
            transform.position = position;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), 1f - Mathf.Exp(-turnSpeed * dt));
            UpdatePunch(dt);
            UpdateFlash(dt);
            HandleContact(toPlayer, dt);
            Attack(distance, dt);
        }

        protected virtual Vector3 Wanted(Vector3 forward, float distance)
        {
            if (PlayerHealth.IsDead || IsRetreating) return distance < 14f ? forward * -speed : Vector3.zero;
            return distance > keepDistance ? forward * Pace(distance) : Vector3.zero;
        }

        protected virtual void Attack(float distance, float dt) { }

        // Sete vezes por segundo já basta para achar o chão e as paredes.
        private void Probe(Vector3 wanted, float dt)
        {
            probeTimer -= dt;
            if (probeTimer > 0f) return;
            probeTimer = 0.14f;
            Vector3 origin = transform.position + Vector3.up * 2f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit ground, 40f, worldMask, QueryTriggerInteraction.Ignore)) groundY = ground.point.y;
            wallNormal = Vector3.zero;
            if (wanted.sqrMagnitude > 0.1f && Physics.Raycast(transform.position + Vector3.up, wanted.normalized, out RaycastHit wall, radius + 1.6f + Velocity.magnitude * 0.16f, worldMask, QueryTriggerInteraction.Ignore) && wall.normal.y < 0.5f)
                wallNormal = new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;
        }

        protected override float DamageTaken(Vector3 point)
        {
            if (frontDamage >= 1f) return 1f;
            Vector3 side = Player.Instance.transform.position - transform.position;
            side.y = 0f;
            if (Vector3.Dot(side.normalized, transform.forward) < 0.35f) return 1f;
            if (Time.time - lastBlockSound > 0.15f)
            {
                lastBlockSound = Time.time;
                HordeSounds.Instance.armorBlock.Play(point);
            }
            return frontDamage;
        }

        protected override void React(float amount, Vector3 point, bool fromMissile)
        {
            base.React(amount, point, fromMissile);
            Velocity = new Vector3(Velocity.x, 0f, Velocity.z);
        }
    }
}
